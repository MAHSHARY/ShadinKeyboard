using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace ShadinKeyboard
{
    public class ReleaseInfo
    {
        public string TagName { get; set; }
        public string VersionString { get; set; }
        public string Title { get; set; }
        public string ReleaseNotes { get; set; }
        public string HtmlUrl { get; set; }
        public string DownloadUrl { get; set; }
        public string AssetName { get; set; }
        public bool IsMsi { get; set; }
        public bool IsUpdateAvailable { get; set; }
        public string ErrorMessage { get; set; }
    }

    public static class GitHubUpdater
    {
        public const string CurrentVersion = "1.3.5";

        // Default GitHub repository ("owner/repo"). Can also be changed from the Updater UI.
        public const string DefaultGitHubRepo = "MAHSHARY/ShadinKeyboard";

        private static string ConfigFilePath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ShadinKeyboard");
                return Path.Combine(dir, "github_repo.txt");
            }
        }

        public static string GetConfiguredRepo()
        {
            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    string saved = File.ReadAllText(ConfigFilePath, Encoding.UTF8).Trim();
                    string normalized = NormalizeRepoSlug(saved);
                    if (!string.IsNullOrEmpty(normalized)) return normalized;
                }
            }
            catch { }
            return DefaultGitHubRepo;
        }

        public static string SaveConfiguredRepo(string input)
        {
            string normalized = NormalizeRepoSlug(input);
            if (string.IsNullOrEmpty(normalized))
                throw new ArgumentException("সঠিক GitHub রিপোজিটরি নাম দিন (যেমন: username/ShadinKeyboard)।");

            string dir = Path.GetDirectoryName(ConfigFilePath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(ConfigFilePath, normalized, Encoding.UTF8);
            return normalized;
        }

        public static string NormalizeRepoSlug(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            string s = raw.Trim().TrimEnd('/');
            if (s.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase))
                s = s.Substring("https://github.com/".Length);
            else if (s.StartsWith("http://github.com/", StringComparison.OrdinalIgnoreCase))
                s = s.Substring("http://github.com/".Length);
            else if (s.StartsWith("github.com/", StringComparison.OrdinalIgnoreCase))
                s = s.Substring("github.com/".Length);

            if (s.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
                s = s.Substring(0, s.Length - 4);

            string[] parts = s.Split('/');
            if (parts.Length >= 2 && !string.IsNullOrWhiteSpace(parts[0]) && !string.IsNullOrWhiteSpace(parts[1]))
            {
                return parts[0].Trim() + "/" + parts[1].Trim();
            }
            return string.Empty;
        }

        public static void EnableTls12()
        {
            try
            {
                // 12288 = Tls13, 3072 = Tls12, 768 = Tls11
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)12288 | (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
                return;
            }
            catch { }
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
            }
            catch { }
        }

        public static ReleaseInfo CheckForUpdate()
        {
            string repo = GetConfiguredRepo();
            EnableTls12();

            // 1. Try GitHub REST API first
            ReleaseInfo apiInfo = CheckViaGitHubApi(repo);
            if (apiInfo != null && string.IsNullOrEmpty(apiInfo.ErrorMessage))
            {
                return apiInfo;
            }

            // 2. Fallback to GitHub Web Releases (no 60 req/hr API IP rate limit!)
            ReleaseInfo webInfo = CheckViaGitHubWeb(repo);
            if (webInfo != null && string.IsNullOrEmpty(webInfo.ErrorMessage))
            {
                return webInfo;
            }

            return (apiInfo != null && !string.IsNullOrEmpty(apiInfo.ErrorMessage)) ? apiInfo : webInfo;
        }

        private static ReleaseInfo CheckViaGitHubApi(string repo)
        {
            ReleaseInfo info = new ReleaseInfo();
            string apiUrl = "https://api.github.com/repos/" + repo + "/releases/latest";
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(apiUrl);
                req.Method = "GET";
                req.UserAgent = "ShadinKeyboard-Updater/" + CurrentVersion;
                req.Accept = "application/vnd.github.v3+json";
                req.Timeout = 10000;
                req.ReadWriteTimeout = 10000;

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream stream = resp.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string json = reader.ReadToEnd();
                    return ParseGitHubReleaseJson(json);
                }
            }
            catch (WebException wex)
            {
                HttpWebResponse errResp = wex.Response as HttpWebResponse;
                if (errResp != null && errResp.StatusCode == HttpStatusCode.NotFound)
                {
                    info.ErrorMessage = "GitHub-এ কোনো রিলিজ পাওয়া যায়নি (404)।";
                }
                else
                {
                    info.ErrorMessage = "API সংযোগ ত্রুটি: " + wex.Message;
                }
                return info;
            }
            catch (Exception ex)
            {
                info.ErrorMessage = "আপডেট চেক করতে সমস্যা হয়েছে: " + ex.Message;
                return info;
            }
        }

        public static ReleaseInfo CheckViaGitHubWeb(string repo)
        {
            ReleaseInfo info = new ReleaseInfo();
            try
            {
                string latestUrl = "https://github.com/" + repo + "/releases/latest";
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(latestUrl);
                req.Method = "GET";
                req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) ShadinKeyboard/" + CurrentVersion;
                req.AllowAutoRedirect = true;
                req.Timeout = 12000;
                req.ReadWriteTimeout = 12000;

                string finalUrl;
                string tagPageHtml;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream stream = resp.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    finalUrl = resp.ResponseUri != null ? resp.ResponseUri.AbsoluteUri : string.Empty;
                    tagPageHtml = reader.ReadToEnd();
                }

                int tagIdx = finalUrl.IndexOf("/releases/tag/", StringComparison.OrdinalIgnoreCase);
                if (tagIdx < 0)
                {
                    info.ErrorMessage = "কোনো রিলিজ ভার্সন পাওয়া যায়নি।";
                    return info;
                }

                string tag = finalUrl.Substring(tagIdx + "/releases/tag/".Length).Split('?', '#')[0].Trim();
                info.TagName = tag;
                info.Title = "Shadin Keyboard " + tag;
                info.HtmlUrl = finalUrl;
                info.VersionString = NormalizeVersionString(tag);

                // Extract Release Notes from markdown-body if present
                Match bodyMatch = Regex.Match(tagPageHtml, "<div[^>]*class=\"[^\"]*markdown-body[^\"]*\"[^>]*>([\\s\\S]*?)</div>", RegexOptions.IgnoreCase);
                if (bodyMatch.Success)
                {
                    string rawHtml = Regex.Replace(bodyMatch.Groups[1].Value, "<br\\s*/?>|</p>|</li>", "\r\n", RegexOptions.IgnoreCase);
                    string plain = Regex.Replace(rawHtml, "<[^>]+>", " ");
                    plain = plain.Replace("&amp;", "&").Replace("&lt;", "<").Replace("&gt;", ">").Replace("&quot;", "\"").Replace("&#39;", "'").Replace("&nbsp;", " ");
                    plain = Regex.Replace(plain, "[ \\t]+", " ").Trim();
                    info.ReleaseNotes = plain;
                }
                if (string.IsNullOrWhiteSpace(info.ReleaseNotes))
                {
                    info.ReleaseNotes = "নতুন ভার্সন " + tag + " ডাউনলোড ও ইনস্টলের জন্য প্রস্তুত।";
                }

                // Fetch expanded_assets fragment for exact .msi / .exe asset links
                string assetsUrl = "https://github.com/" + repo + "/releases/expanded_assets/" + Uri.EscapeDataString(tag);
                HttpWebRequest aReq = (HttpWebRequest)WebRequest.Create(assetsUrl);
                aReq.Method = "GET";
                aReq.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) ShadinKeyboard/" + CurrentVersion;
                aReq.Timeout = 12000;

                string assetsHtml;
                using (HttpWebResponse aResp = (HttpWebResponse)aReq.GetResponse())
                using (Stream aStream = aResp.GetResponseStream())
                using (StreamReader aReader = new StreamReader(aStream, Encoding.UTF8))
                {
                    assetsHtml = aReader.ReadToEnd();
                }

                string escapedRepo = Regex.Escape(repo);
                MatchCollection hrefs = Regex.Matches(assetsHtml, "href=\"(/" + escapedRepo + "/releases/download/[^\"]+)\"", RegexOptions.IgnoreCase);
                string exeUrl = null;
                string exeName = null;

                foreach (Match m in hrefs)
                {
                    string relPath = m.Groups[1].Value;
                    string fullUrl = "https://github.com" + relPath;
                    string fileName = Path.GetFileName(relPath.Split('?')[0]);
                    if (fileName.EndsWith(".msi", StringComparison.OrdinalIgnoreCase))
                    {
                        info.DownloadUrl = fullUrl;
                        info.AssetName = fileName;
                        info.IsMsi = true;
                        break;
                    }
                    if (exeUrl == null && fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        exeUrl = fullUrl;
                        exeName = fileName;
                    }
                }

                if (string.IsNullOrEmpty(info.DownloadUrl) && !string.IsNullOrEmpty(exeUrl))
                {
                    info.DownloadUrl = exeUrl;
                    info.AssetName = exeName;
                    info.IsMsi = false;
                }

                info.IsUpdateAvailable = IsNewerVersion(CurrentVersion, info.VersionString);
                return info;
            }
            catch (Exception ex)
            {
                info.ErrorMessage = "ওয়েব রিলিজ চেক ত্রুটি: " + ex.Message;
                return info;
            }
        }

        public static ReleaseInfo ParseGitHubReleaseJson(string json)
        {
            ReleaseInfo info = new ReleaseInfo();
            if (string.IsNullOrEmpty(json))
            {
                info.ErrorMessage = "খালি রেসপন্স পাওয়া গেছে।";
                return info;
            }

            info.TagName = ExtractJsonStringField(json, "tag_name");
            info.Title = ExtractJsonStringField(json, "name");
            info.HtmlUrl = ExtractJsonStringField(json, "html_url");
            info.ReleaseNotes = ExtractJsonStringField(json, "body");
            info.VersionString = NormalizeVersionString(info.TagName);

            // Extract assets (prefer .msi installer over standalone .exe)
            MatchCollection urlMatches = Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            string exeUrl = null;
            string exeName = null;

            foreach (Match m in urlMatches)
            {
                string url = UnescapeJsonString(m.Groups[1].Value);
                string fileName = Path.GetFileName(url.Split('?')[0]);
                if (fileName.EndsWith(".msi", StringComparison.OrdinalIgnoreCase))
                {
                    info.DownloadUrl = url;
                    info.AssetName = fileName;
                    info.IsMsi = true;
                    break;
                }
                if (exeUrl == null && fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    exeUrl = url;
                    exeName = fileName;
                }
            }

            if (string.IsNullOrEmpty(info.DownloadUrl) && !string.IsNullOrEmpty(exeUrl))
            {
                info.DownloadUrl = exeUrl;
                info.AssetName = exeName;
                info.IsMsi = false;
            }

            info.IsUpdateAvailable = IsNewerVersion(CurrentVersion, info.VersionString);
            return info;
        }

        public static bool IsNewerVersion(string currentVer, string remoteVer)
        {
            Version c;
            Version r;
            if (!TryParseVersion(currentVer, out c) || !TryParseVersion(remoteVer, out r))
                return false;
            return r > c;
        }

        private static bool TryParseVersion(string verStr, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(verStr)) return false;
            string clean = NormalizeVersionString(verStr);
            if (!clean.Contains(".")) clean += ".0";
            return Version.TryParse(clean, out version);
        }

        private static string NormalizeVersionString(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) return string.Empty;
            string s = tag.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                s = s.Substring(1);
            int dashIdx = s.IndexOf('-');
            if (dashIdx > 0) s = s.Substring(0, dashIdx);
            return s.Trim();
        }

        private static string ExtractJsonStringField(string json, string fieldName)
        {
            string pattern = "\"" + Regex.Escape(fieldName) + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"";
            Match m = Regex.Match(json, pattern);
            if (m.Success)
            {
                return UnescapeJsonString(m.Groups[1].Value);
            }
            return string.Empty;
        }

        private static string UnescapeJsonString(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch == '\\' && i + 1 < s.Length)
                {
                    char next = s[i + 1];
                    if (next == 'n') { sb.Append("\r\n"); i++; continue; }
                    if (next == 'r') { i++; continue; }
                    if (next == 't') { sb.Append('\t'); i++; continue; }
                    if (next == '"' || next == '\\' || next == '/') { sb.Append(next); i++; continue; }
                    if (next == 'u' && i + 5 < s.Length)
                    {
                        int code;
                        if (int.TryParse(s.Substring(i + 2, 4), System.Globalization.NumberStyles.HexNumber, null, out code))
                        {
                            sb.Append((char)code);
                            i += 5;
                            continue;
                        }
                    }
                }
                sb.Append(ch);
            }
            return sb.ToString();
        }

        public static string DownloadAsset(string url, string fileName, Action<int> onProgress)
        {
            EnableTls12();
            string safeName = string.IsNullOrEmpty(fileName) ? "ShadinKeyboard_Update.msi" : fileName;
            string destPath = Path.Combine(Path.GetTempPath(), "ShadinKeyboard_" + safeName);

            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.UserAgent = "ShadinKeyboard-Updater/" + CurrentVersion;
            req.AllowAutoRedirect = true;
            req.Timeout = 30000;

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream input = resp.GetResponseStream())
            {
                FileStream output = null;
                try
                {
                    output = new FileStream(destPath, FileMode.Create, FileAccess.Write);
                }
                catch (IOException)
                {
                    // Existing temp file may be held open by an earlier installer/AV scan; use a unique path.
                    destPath = Path.Combine(Path.GetTempPath(), "ShadinKeyboard_" + Guid.NewGuid().ToString("N").Substring(0, 6) + "_" + safeName);
                    output = new FileStream(destPath, FileMode.Create, FileAccess.Write);
                }
                using (output)
                {
                    long total = resp.ContentLength;
                    byte[] buf = new byte[16384];
                    long downloaded = 0;
                    int read;
                    while ((read = input.Read(buf, 0, buf.Length)) > 0)
                    {
                        output.Write(buf, 0, read);
                        downloaded += read;
                        if (total > 0 && onProgress != null)
                        {
                            int pct = (int)((downloaded * 100L) / total);
                            if (pct > 100) pct = 100;
                            onProgress(pct);
                        }
                    }
                }
            }

            return destPath;
        }

        public static void LaunchInstallerAndExit(string downloadedPath, bool isMsi, Action exitApp)
        {
            if (isMsi)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "msiexec.exe",
                    Arguments = "/i \"" + downloadedPath + "\"",
                    UseShellExecute = true
                });
            }
            else
            {
                string currentExe = System.Windows.Forms.Application.ExecutablePath;
                string helperBat = Path.Combine(Path.GetTempPath(), "shadin_apply_update.cmd");
                string script =
                    "@echo off\r\n" +
                    "timeout /t 2 /nobreak >nul\r\n" +
                    "copy /y \"" + downloadedPath + "\" \"" + currentExe + "\" >nul\r\n" +
                    "if errorlevel 1 (\r\n" +
                    "  start \"\" \"" + downloadedPath + "\"\r\n" +
                    ") else (\r\n" +
                    "  start \"\" \"" + currentExe + "\"\r\n" +
                    ")\r\n" +
                    "del \"%~f0\"\r\n";
                File.WriteAllText(helperBat, script, Encoding.Default);

                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c \"" + helperBat + "\"",
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true,
                    UseShellExecute = true
                });
            }

            if (exitApp != null) exitApp();
        }
    }
}

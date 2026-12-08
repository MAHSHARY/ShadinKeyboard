using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace ShadinKeyboard
{
    public class UpdaterForm : Form
    {
        private readonly Action exitAppCallback;
        private TextBox txtRepo;
        private Label lblStatus;
        private TextBox txtNotes;
        private ProgressBar progressBar;
        private Button btnCheck;
        private Button btnUpdate;
        private Button btnOpenGitHub;

        private ReleaseInfo latestRelease;
        private bool isBusy = false;

        public UpdaterForm(Action onExitForUpdate, ReleaseInfo preloadedRelease = null)
        {
            exitAppCallback = onExitForUpdate;
            latestRelease = preloadedRelease;
            InitializeComponent();

            if (latestRelease != null)
            {
                ApplyReleaseResult(latestRelease);
            }
            else
            {
                StartCheckAsync();
            }
        }

        private void InitializeComponent()
        {
            this.Text = "স্বাধীন কীবোর্ড — সফটওয়্যার আপডেটার (GitHub Updater)";
            this.Size = new Size(540, 430);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(20, 24, 34);
            this.ForeColor = Color.White;
            this.TopMost = true;

            try
            {
                this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
                if (!File.Exists(icoPath))
                    icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "app.ico");
                if (File.Exists(icoPath))
                {
                    try { this.Icon = new Icon(icoPath); } catch { }
                }
            }

            // Header
            var lblHeader = new Label
            {
                Text = "স্বাধীন কীবোর্ড আপডেটার (GitHub Releases)",
                Font = BengaliFontHelper.GetFont(13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(148, 226, 213),
                Location = new Point(18, 14),
                AutoSize = true
            };

            var lblCurVer = new Label
            {
                Text = "বর্তমান ভার্সন:  Version " + GitHubUpdater.CurrentVersion,
                Font = BengaliFontHelper.GetFont(10f, FontStyle.Regular),
                ForeColor = Color.FromArgb(255, 215, 0),
                Location = new Point(18, 44),
                AutoSize = true
            };

            // Repo configuration row
            var lblRepo = new Label
            {
                Text = "GitHub Repo:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(185, 200, 225),
                Location = new Point(18, 76),
                AutoSize = true
            };

            txtRepo = new TextBox
            {
                Text = GitHubUpdater.GetConfiguredRepo(),
                Location = new Point(112, 73),
                Width = 305,
                BackColor = Color.FromArgb(34, 40, 56),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f)
            };

            var btnSaveRepo = new Button
            {
                Text = "সেভ",
                Location = new Point(424, 72),
                Size = new Size(80, 25),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(48, 62, 88),
                ForeColor = Color.White,
                Font = BengaliFontHelper.GetFont(9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSaveRepo.FlatAppearance.BorderSize = 0;
            btnSaveRepo.Click += (s, e) =>
            {
                try
                {
                    string saved = GitHubUpdater.SaveConfiguredRepo(txtRepo.Text);
                    txtRepo.Text = saved;
                    StartCheckAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "স্বাধীন কীবোর্ড", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            // Status label
            lblStatus = new Label
            {
                Text = "GitHub থেকে আপডেট খোঁজা হচ্ছে...",
                Font = BengaliFontHelper.GetFont(10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 232, 250),
                Location = new Point(18, 110),
                Size = new Size(486, 40)
            };

            // Release Notes box
            txtNotes = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new Point(18, 154),
                Size = new Size(486, 155),
                BackColor = Color.FromArgb(28, 34, 48),
                ForeColor = Color.FromArgb(215, 225, 240),
                BorderStyle = BorderStyle.FixedSingle,
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Regular),
                Text = "রিলিজ নোট এখানে প্রদর্শিত হবে..."
            };

            // Progress bar
            progressBar = new ProgressBar
            {
                Location = new Point(18, 320),
                Size = new Size(486, 18),
                Minimum = 0,
                Maximum = 100,
                Value = 0
            };

            // Action Buttons
            btnCheck = new Button
            {
                Text = "আবার চেক করুন",
                Location = new Point(18, 348),
                Size = new Size(135, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(46, 62, 90),
                ForeColor = Color.White,
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCheck.FlatAppearance.BorderSize = 0;
            btnCheck.Click += (s, e) => StartCheckAsync();

            btnOpenGitHub = new Button
            {
                Text = "GitHub পেজ",
                Location = new Point(161, 348),
                Size = new Size(115, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(52, 58, 76),
                ForeColor = Color.White,
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnOpenGitHub.FlatAppearance.BorderSize = 0;
            btnOpenGitHub.Click += (s, e) =>
            {
                string url = (latestRelease != null && !string.IsNullOrEmpty(latestRelease.HtmlUrl))
                    ? latestRelease.HtmlUrl
                    : "https://github.com/" + GitHubUpdater.GetConfiguredRepo() + "/releases";
                try { Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true }); } catch { }
            };

            btnUpdate = new Button
            {
                Text = "ডাউনলোড ও আপডেট করুন",
                Location = new Point(284, 348),
                Size = new Size(220, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 155, 110),
                ForeColor = Color.White,
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Bold),
                Enabled = false,
                Cursor = Cursors.Hand
            };
            btnUpdate.FlatAppearance.BorderSize = 0;
            btnUpdate.Click += (s, e) => StartDownloadAndInstall();

            this.Controls.Add(lblHeader);
            this.Controls.Add(lblCurVer);
            this.Controls.Add(lblRepo);
            this.Controls.Add(txtRepo);
            this.Controls.Add(btnSaveRepo);
            this.Controls.Add(lblStatus);
            this.Controls.Add(txtNotes);
            this.Controls.Add(progressBar);
            this.Controls.Add(btnCheck);
            this.Controls.Add(btnOpenGitHub);
            this.Controls.Add(btnUpdate);
        }

        private void StartCheckAsync()
        {
            if (isBusy) return;
            isBusy = true;
            btnCheck.Enabled = false;
            btnUpdate.Enabled = false;
            progressBar.Value = 0;
            lblStatus.ForeColor = Color.FromArgb(200, 220, 245);
            lblStatus.Text = "GitHub (" + GitHubUpdater.GetConfiguredRepo() + ") থেকে আপডেট চেক করা হচ্ছে...";

            ThreadPool.QueueUserWorkItem(_ =>
            {
                ReleaseInfo info = GitHubUpdater.CheckForUpdate();
                SafeInvoke(() =>
                {
                    isBusy = false;
                    btnCheck.Enabled = true;
                    ApplyReleaseResult(info);
                });
            });
        }

        private void ApplyReleaseResult(ReleaseInfo info)
        {
            latestRelease = info;
            if (info == null) return;

            if (!string.IsNullOrEmpty(info.ErrorMessage))
            {
                lblStatus.ForeColor = Color.FromArgb(255, 160, 160);
                lblStatus.Text = info.ErrorMessage;
                txtNotes.Text = "টিপস: আপনার GitHub রিপোজিটরিতে একটি Release (যেমন v1.2.0) পাবলিশ করুন এবং তার সাথে ShadinKeyboard_Setup.msi আপলোড করুন।";
                btnUpdate.Enabled = false;
                return;
            }

            if (info.IsUpdateAvailable)
            {
                lblStatus.ForeColor = Color.FromArgb(140, 240, 175);
                lblStatus.Text = "নতুন আপডেট পাওয়া গেছে!  নতুন ভার্সন: " + info.TagName + "  (" + (string.IsNullOrEmpty(info.AssetName) ? "GitHub Release" : info.AssetName) + ")";
                txtNotes.Text = string.IsNullOrEmpty(info.ReleaseNotes) ? "নতুন সংস্করণে উন্নতি ও বাগ ফিক্স যুক্ত করা হয়েছে।" : info.ReleaseNotes;
                btnUpdate.Enabled = !string.IsNullOrEmpty(info.DownloadUrl);
                if (string.IsNullOrEmpty(info.DownloadUrl))
                {
                    lblStatus.Text += " — (GitHub পেজ থেকে ডাউনলোড করুন)";
                }
            }
            else
            {
                lblStatus.ForeColor = Color.FromArgb(148, 226, 213);
                lblStatus.Text = "আপনি সর্বশেষ ভার্সন (" + GitHubUpdater.CurrentVersion + ") ব্যবহার করছেন!  (সর্বশেষ রিলিজ: " + info.TagName + ")";
                txtNotes.Text = string.IsNullOrEmpty(info.ReleaseNotes) ? "আপনার সফটওয়্যারটি আপ-টু-ডেট রয়েছে।" : info.ReleaseNotes;
                btnUpdate.Enabled = false;
            }
        }

        private void StartDownloadAndInstall()
        {
            if (isBusy || latestRelease == null || string.IsNullOrEmpty(latestRelease.DownloadUrl)) return;
            isBusy = true;
            btnCheck.Enabled = false;
            btnUpdate.Enabled = false;
            lblStatus.ForeColor = Color.FromArgb(255, 215, 0);
            lblStatus.Text = "আপডেট ডাউনলোড হচ্ছে: " + latestRelease.AssetName + "...";

            string url = latestRelease.DownloadUrl;
            string name = latestRelease.AssetName;
            bool isMsi = latestRelease.IsMsi;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    string filePath = GitHubUpdater.DownloadAsset(url, name, pct =>
                    {
                        SafeInvoke(() =>
                        {
                            progressBar.Value = pct;
                            lblStatus.Text = "ডাউনলোড হচ্ছে: " + pct + "% (" + name + ")";
                        });
                    });

                    SafeInvoke(() =>
                    {
                        progressBar.Value = 100;
                        lblStatus.ForeColor = Color.FromArgb(140, 240, 175);
                        lblStatus.Text = "ডাউনলোড সম্পন্ন! ইনস্টলার চালু করা হচ্ছে...";
                        GitHubUpdater.LaunchInstallerAndExit(filePath, isMsi, exitAppCallback);
                    });
                }
                catch (Exception ex)
                {
                    SafeInvoke(() =>
                    {
                        isBusy = false;
                        btnCheck.Enabled = true;
                        btnUpdate.Enabled = true;
                        lblStatus.ForeColor = Color.FromArgb(255, 160, 160);
                        lblStatus.Text = "ডাউনলোড ব্যর্থ হয়েছে: " + ex.Message;
                    });
                }
            });
        }

        private void SafeInvoke(Action action)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;
            try
            {
                if (this.InvokeRequired) this.BeginInvoke(action);
                else action();
            }
            catch { }
        }
    }
}

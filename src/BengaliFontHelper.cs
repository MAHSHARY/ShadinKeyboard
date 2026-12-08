using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;

namespace ShadinKeyboard
{
    public static class BengaliFontHelper
    {
        private static readonly PrivateFontCollection pfc = new PrivateFontCollection();
        private static FontFamily hindSiliguriFamily = null;

        static BengaliFontHelper()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string[] candidateFiles = new string[]
                {
                    Path.Combine(baseDir, "assets", "HindSiliguri-Bold.ttf"),
                    Path.Combine(baseDir, "HindSiliguri-Bold.ttf"),
                    Path.Combine(baseDir, "assets", "HindSiliguri-Regular.ttf"),
                    Path.Combine(baseDir, "HindSiliguri-Regular.ttf")
                };

                foreach (string file in candidateFiles)
                {
                    if (File.Exists(file))
                    {
                        try { pfc.AddFontFile(file); } catch { }
                    }
                }

                foreach (FontFamily fam in pfc.Families)
                {
                    if (fam.Name.IndexOf("Hind", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        fam.Name.IndexOf("Siliguri", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        hindSiliguriFamily = fam;
                        break;
                    }
                }
            }
            catch { }
        }

        public static Font GetFont(float size, FontStyle style)
        {
            if (hindSiliguriFamily != null)
            {
                try
                {
                    return new Font(hindSiliguriFamily, size, style);
                }
                catch { }
            }

            string[] names = new string[] { "Hind Siliguri", "Kalpurush", "Nirmala UI", "Vrinda", "Segoe UI", "Arial" };
            foreach (string name in names)
            {
                try
                {
                    using (Font test = new Font(name, size, style))
                    {
                        if (test.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                        {
                            return new Font(name, size, style);
                        }
                    }
                }
                catch { }
            }
            return new Font(FontFamily.GenericSansSerif, size, style);
        }
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace ShadinKeyboard
{
    public class UpdaterForm : Form
    {
        private readonly Action exitAppCallback;
        private Label lblStatus;
        private TextBox txtNotes;
        private ProgressBar progressBar;
        private Button btnCheck;
        private Button btnAction;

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
            this.Text = "সফটওয়্যার আপডেট — স্বাধীন কীবোর্ড";
            this.Size = new Size(430, 320);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(18, 22, 32);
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

            // Mini Brand Badge
            var pnlBadge = new Panel
            {
                Location = new Point(20, 16),
                Size = new Size(46, 46),
                BackColor = Color.Transparent
            };
            pnlBadge.Paint += OnPaintBadge;

            var lblTitle = new Label
            {
                Text = "সফটওয়্যার আপডেট",
                Font = BengaliFontHelper.GetFont(13f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Location = new Point(76, 12),
                Size = new Size(325, 28),
                AutoSize = false
            };

            var lblCurVer = new Label
            {
                Text = "বর্তমান ভার্সন: " + GitHubUpdater.CurrentVersion,
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(148, 226, 213),
                BackColor = Color.Transparent,
                Location = new Point(76, 43),
                Size = new Size(325, 24),
                AutoSize = false
            };

            lblStatus = new Label
            {
                Text = "নতুন আপডেট খোঁজা হচ্ছে...",
                Font = BengaliFontHelper.GetFont(10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 232, 250),
                Location = new Point(20, 78),
                Size = new Size(376, 36)
            };

            txtNotes = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new Point(20, 118),
                Size = new Size(376, 96),
                BackColor = Color.FromArgb(26, 32, 46),
                ForeColor = Color.FromArgb(205, 215, 235),
                BorderStyle = BorderStyle.FixedSingle,
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Regular),
                Text = "অপেক্ষা করুন..."
            };

            progressBar = new ProgressBar
            {
                Location = new Point(20, 222),
                Size = new Size(376, 10),
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Visible = false
            };

            btnCheck = new Button
            {
                Text = "পুনরায় চেক",
                Location = new Point(20, 240),
                Size = new Size(124, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(40, 50, 72),
                ForeColor = Color.White,
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCheck.FlatAppearance.BorderSize = 0;
            btnCheck.Click += (s, e) => StartCheckAsync();

            btnAction = new Button
            {
                Text = "বন্ধ করুন",
                Location = new Point(242, 240),
                Size = new Size(154, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(52, 62, 84),
                ForeColor = Color.White,
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnAction.FlatAppearance.BorderSize = 0;
            btnAction.Click += OnActionClick;

            this.Controls.Add(pnlBadge);
            this.Controls.Add(lblTitle);
            this.Controls.Add(lblCurVer);
            this.Controls.Add(lblStatus);
            this.Controls.Add(txtNotes);
            this.Controls.Add(progressBar);
            this.Controls.Add(btnCheck);
            this.Controls.Add(btnAction);
            this.Shown += (s, e) => { txtNotes.SelectionLength = 0; btnAction.Focus(); };
        }

        private void OnPaintBadge(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            RectangleF r = new RectangleF(1, 1, 41, 41);
            using (GraphicsPath p = new GraphicsPath())
            {
                float d = 20f;
                p.AddArc(r.X, r.Y, d, d, 180, 90);
                p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                p.CloseFigure();

                using (LinearGradientBrush b = new LinearGradientBrush(r,
                    Color.FromArgb(13, 71, 161),
                    Color.FromArgb(0, 175, 145),
                    45f))
                using (Pen gold = new Pen(Color.FromArgb(255, 215, 0), 1.6f))
                {
                    g.FillPath(b, p);
                    g.DrawPath(gold, p);
                }
            }

            using (Font f = BengaliFontHelper.GetFont(17f, FontStyle.Bold))
            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoClip
            })
            {
                g.DrawString("স্বা", f, Brushes.White, r, sf);
            }
        }

        private void StartCheckAsync()
        {
            if (isBusy) return;
            isBusy = true;
            btnCheck.Enabled = false;
            progressBar.Visible = false;
            progressBar.Value = 0;
            btnAction.Text = "বন্ধ করুন";
            btnAction.BackColor = Color.FromArgb(52, 62, 84);
            lblStatus.ForeColor = Color.FromArgb(200, 220, 245);
            lblStatus.Text = "নতুন আপডেট খোঁজা হচ্ছে...";
            txtNotes.Text = "সার্ভারের সাথে সংযোগ করা হচ্ছে...";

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
                lblStatus.ForeColor = Color.FromArgb(255, 165, 165);
                lblStatus.Text = "ইন্টারনেট সংযোগ বা সার্ভার পাওয়া যায়নি।";
                txtNotes.Text = info.ErrorMessage;
                btnAction.Text = "বন্ধ করুন";
                btnAction.BackColor = Color.FromArgb(52, 62, 84);
                return;
            }

            if (info.IsUpdateAvailable)
            {
                lblStatus.ForeColor = Color.FromArgb(140, 240, 175);
                lblStatus.Text = "নতুন ভার্সন পাওয়া গেছে: " + info.TagName;
                txtNotes.Text = FormatNotes(info.ReleaseNotes, "নতুন সংস্করণে উন্নতি ও বাগ ফিক্স যুক্ত করা হয়েছে।");
                btnAction.Text = "এখনই আপডেট করুন";
                btnAction.BackColor = Color.FromArgb(0, 160, 115);
            }
            else
            {
                lblStatus.ForeColor = Color.FromArgb(148, 226, 213);
                lblStatus.Text = "আপনি সর্বশেষ ভার্সন (" + GitHubUpdater.CurrentVersion + ") ব্যবহার করছেন।";
                txtNotes.Text = FormatNotes(info.ReleaseNotes, "কোনো নতুন আপডেট নেই। আপনার সফটওয়্যারটি আপ-টু-ডেট রয়েছে।");
                btnAction.Text = "বন্ধ করুন";
                btnAction.BackColor = Color.FromArgb(52, 62, 84);
            }
            txtNotes.SelectionLength = 0;
        }

        private static string FormatNotes(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            string clean = raw.Replace("**", "").Trim();
            if (clean.StartsWith("Full Changelog:", StringComparison.OrdinalIgnoreCase))
            {
                return fallback + "\r\n\r\n" + clean;
            }
            return clean;
        }

        private void OnActionClick(object sender, EventArgs e)
        {
            if (latestRelease != null && latestRelease.IsUpdateAvailable && !string.IsNullOrEmpty(latestRelease.DownloadUrl))
            {
                StartDownloadAndInstall();
            }
            else
            {
                this.Close();
            }
        }

        private void StartDownloadAndInstall()
        {
            if (isBusy || latestRelease == null || string.IsNullOrEmpty(latestRelease.DownloadUrl)) return;
            isBusy = true;
            btnCheck.Enabled = false;
            btnAction.Enabled = false;
            progressBar.Visible = true;
            progressBar.Value = 0;
            lblStatus.ForeColor = Color.FromArgb(255, 215, 0);
            lblStatus.Text = "আপডেট ডাউনলোড হচ্ছে...";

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
                            lblStatus.Text = "ডাউনলোড হচ্ছে: " + pct + "%";
                        });
                    });

                    SafeInvoke(() =>
                    {
                        progressBar.Value = 100;
                        lblStatus.ForeColor = Color.FromArgb(140, 240, 175);
                        lblStatus.Text = "ইনস্টলার চালু হচ্ছে...";
                        GitHubUpdater.LaunchInstallerAndExit(filePath, isMsi, exitAppCallback);
                    });
                }
                catch (Exception ex)
                {
                    SafeInvoke(() =>
                    {
                        isBusy = false;
                        btnCheck.Enabled = true;
                        btnAction.Enabled = true;
                        progressBar.Visible = false;
                        lblStatus.ForeColor = Color.FromArgb(255, 165, 165);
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

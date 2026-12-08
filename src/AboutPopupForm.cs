using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShadinKeyboard
{
    public class AboutPopupForm : Form
    {
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        private Timer splashTimer;
        private Action splashClosedCallback;
        private bool callbackInvoked = false;

        public AboutPopupForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(320, 300);
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.DoubleBuffered = true;
            this.BackColor = Color.FromArgb(20, 24, 34);

            try
            {
                this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            this.Cursor = Cursors.Hand;
            this.Click += (s, e) => Dismiss();
            this.MouseDown += OnMouseDown;
            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
                {
                    Dismiss();
                }
            };
            this.FormClosed += (s, e) => CleanUpAndInvokeCallback();

            // Small Close '✕' in upper right corner
            var btnX = new Label
            {
                Text = "✕",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 200, 220),
                BackColor = Color.Transparent,
                Size = new Size(24, 24),
                Location = new Point(this.Width - 28, 6),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };
            btnX.MouseEnter += (s, e) => btnX.ForeColor = Color.Red;
            btnX.MouseLeave += (s, e) => btnX.ForeColor = Color.FromArgb(180, 200, 220);
            btnX.Click += (s, e) => Dismiss();
            this.Controls.Add(btnX);
        }

        /// <summary>
        /// Displays this popup as a centered splash screen (Bijoy-style startup/activation)
        /// with an auto-dismiss timer and an on-closed callback to show the floating bar.
        /// </summary>
        public void ShowAsSplash(int durationMs = 1800, Action onClosed = null)
        {
            this.StartPosition = FormStartPosition.CenterScreen;
            this.splashClosedCallback = onClosed;
            this.callbackInvoked = false;

            if (durationMs > 0)
            {
                splashTimer = new Timer();
                splashTimer.Interval = durationMs;
                splashTimer.Tick += (s, e) =>
                {
                    splashTimer.Stop();
                    splashTimer.Dispose();
                    splashTimer = null;
                    Dismiss();
                };
                splashTimer.Start();
            }

            this.Show();
            this.BringToFront();
            this.Activate();
        }

        private void Dismiss()
        {
            if (splashTimer != null)
            {
                try
                {
                    splashTimer.Stop();
                    splashTimer.Dispose();
                }
                catch { }
                splashTimer = null;
            }
            this.Close();
        }

        private void CleanUpAndInvokeCallback()
        {
            if (!callbackInvoked)
            {
                callbackInvoked = true;
                if (splashClosedCallback != null)
                {
                    try
                    {
                        splashClosedCallback.Invoke();
                    }
                    catch { }
                    splashClosedCallback = null;
                }
            }
        }

        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            int w = this.Width;
            int h = this.Height;

            // 1. Sleek Modern Dark Gradient Background
            Rectangle rect = new Rectangle(0, 0, w, h);
            using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                new Point(0, 0), new Point(w, h),
                Color.FromArgb(24, 28, 40),     // Dark Slate Navy
                Color.FromArgb(14, 16, 24)))     // Dark Onyx
            {
                g.FillRectangle(bgBrush, rect);
            }

            // Subtle glowing radial aura behind the logo
            int auraDiameter = 170;
            int auraX = (w - auraDiameter) / 2;
            int auraY = 12;
            using (GraphicsPath auraPath = new GraphicsPath())
            {
                auraPath.AddEllipse(auraX, auraY, auraDiameter, auraDiameter);
                using (PathGradientBrush auraBrush = new PathGradientBrush(auraPath))
                {
                    auraBrush.CenterColor = Color.FromArgb(50, 0, 150, 136); // Teal glow
                    auraBrush.SurroundColors = new Color[] { Color.Transparent };
                    g.FillPath(auraBrush, auraPath);
                }
            }

            // ========================================================
            // 2. LARGE SHADIN KEYBOARD MAIN LOGO (Centerpiece)
            // ========================================================
            int logoSize = 96;
            int logoX = (w - logoSize) / 2;
            int logoY = 24;
            RectangleF logoRect = new RectangleF(logoX, logoY, logoSize, logoSize);

            // Drop shadow behind logo
            RectangleF shadowRect = new RectangleF(logoX + 2, logoY + 4, logoSize, logoSize);
            using (GraphicsPath shadowPath = GetRoundedRect(shadowRect, 22f))
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
            {
                g.FillPath(shadowBrush, shadowPath);
            }

            // Gradient Badge: Royal Navy to Vibrant Teal Cyan
            using (LinearGradientBrush badgeBrush = new LinearGradientBrush(logoRect,
                Color.FromArgb(13, 71, 161),   // Royal Deep Blue
                Color.FromArgb(0, 175, 145),   // Vibrant Teal Green
                45f))
            {
                using (GraphicsPath badgePath = GetRoundedRect(logoRect, 22f))
                {
                    g.FillPath(badgeBrush, badgePath);

                    // Dual glowing borders: gold and white
                    using (Pen goldPen = new Pen(Color.FromArgb(255, 215, 0), 2.5f))
                    {
                        g.DrawPath(goldPen, badgePath);
                    }
                    using (Pen innerPen = new Pen(Color.FromArgb(90, 255, 255, 255), 1.2f))
                    {
                        RectangleF innerR = new RectangleF(logoX + 2, logoY + 2, logoSize - 4, logoSize - 4);
                        using (GraphicsPath innerP = GetRoundedRect(innerR, 20f))
                        {
                            g.DrawPath(innerPen, innerP);
                        }
                    }
                }
            }

            // Keyboard spacebar accent bar at bottom of logo
            float barW = logoSize * 0.52f;
            float barH = logoSize * 0.08f;
            float barX = logoX + (logoSize - barW) / 2f;
            float barY = logoY + (logoSize * 0.77f);
            RectangleF keyBar = new RectangleF(barX, barY, barW, barH);
            using (GraphicsPath barPath = GetRoundedRect(keyBar, barH * 0.45f))
            using (SolidBrush barBrush = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
            {
                g.FillPath(barBrush, barPath);
            }

            // Key dots
            float dotR = logoSize * 0.028f;
            using (SolidBrush dotBrush = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
            {
                g.FillEllipse(dotBrush, barX - (logoSize * 0.09f), barY + (barH * 0.15f), dotR * 2, dotR * 2);
                g.FillEllipse(dotBrush, barX + barW + (logoSize * 0.04f), barY + (barH * 0.15f), dotR * 2, dotR * 2);
            }

            // Main Bengali Typography: "স্বা" inside the logo
            using (Font logoFont = BengaliFontHelper.GetFont(40f, FontStyle.Bold))
            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoClip
            })
            {
                RectangleF textR = new RectangleF(logoX, logoY - 2, logoSize, logoSize * 0.82f);
                RectangleF shadowT = new RectangleF(logoX + 1, logoY - 1, logoSize, logoSize * 0.82f);
                using (SolidBrush sBrush = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
                {
                    g.DrawString("স্বা", logoFont, sBrush, shadowT, sf);
                }
                using (SolidBrush textBrush = new SolidBrush(Color.White))
                {
                    g.DrawString("স্বা", logoFont, textBrush, textR, sf);
                }
            }

            // ========================================================
            // 3. ONLY THE REQUESTED TEXT (Clean, Minimal, Bold):
            //    - "স্বাধীন কীবোর্ড" (Shadin Keyboard) - Hind Siliguri, NoClip
            //    - "Version 1.1.0"
            //    - "2026"
            // ========================================================
            using (StringFormat sfCenter = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoClip
            })
            {
                // 1. "স্বাধীন কীবোর্ড" (Dirgoekar 'ী' & reph 'র্' unclipped with generous height)
                using (Font titleFont = BengaliFontHelper.GetFont(21f, FontStyle.Bold))
                {
                    RectangleF shadowTitle = new RectangleF(1, 129, w, 54);
                    RectangleF mainTitle = new RectangleF(0, 128, w, 54);

                    using (SolidBrush shadowB = new SolidBrush(Color.FromArgb(160, 0, 0, 0)))
                    {
                        g.DrawString("স্বাধীন কীবোর্ড", titleFont, shadowB, shadowTitle, sfCenter);
                    }
                    using (SolidBrush titleB = new SolidBrush(Color.FromArgb(255, 255, 255)))
                    {
                        g.DrawString("স্বাধীন কীবোর্ড", titleFont, titleB, mainTitle, sfCenter);
                    }
                }

                // 2. "Version 1.1.0"
                using (Font verFont = new Font("Segoe UI", 11f, FontStyle.Bold))
                using (SolidBrush verBrush = new SolidBrush(Color.FromArgb(255, 215, 0))) // Golden Amber
                {
                    g.DrawString("Version 1.1.0", verFont, verBrush, new RectangleF(0, 184, w, 22), sfCenter);
                }

                // 3. "2026"
                using (Font yearFont = new Font("Segoe UI", 10.5f, FontStyle.Regular))
                using (SolidBrush yearBrush = new SolidBrush(Color.FromArgb(180, 205, 230))) // Soft Slate Blue
                {
                    g.DrawString("2026", yearFont, yearBrush, new RectangleF(0, 208, w, 20), sfCenter);
                }

                // 4. "Developed By Sheikh Mahshary Shihab"
                using (Font devFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                using (SolidBrush devBrush = new SolidBrush(Color.FromArgb(148, 226, 213))) // Soft Mint Aqua
                {
                    g.DrawString("Developed By Sheikh Mahshary Shihab", devFont, devBrush, new RectangleF(0, 234, w, 22), sfCenter);
                }
            }

            // Bottom Green Accent Line
            using (Pen greenLine = new Pen(Color.FromArgb(0, 175, 120), 3f))
            {
                g.DrawLine(greenLine, 35, 268, w - 35, 268);
            }

            // Outer border
            using (Pen borderPen = new Pen(Color.FromArgb(60, 80, 110), 1.5f))
            {
                g.DrawRectangle(borderPen, 0, 0, w - 1, h - 1);
            }
        }

        private static GraphicsPath GetRoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}

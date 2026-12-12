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
        private Timer animTimer;
        private Action splashClosedCallback;
        private bool callbackInvoked = false;
        private bool isClosing = false;
        private bool dwmRounded = false;
        private bool suppressActivationOnShow = false;

        public AboutPopupForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(324, 304);
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.DoubleBuffered = true;
            this.BackColor = Color.FromArgb(20, 24, 34);
            this.Opacity = 0.0;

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
            this.Shown += (s, e) => StartOpenAnimation();
            this.FormClosed += (s, e) => CleanUpAndInvokeCallback();

            // Small Close '✕' in upper right corner
            var btnX = new Label
            {
                Text = "✕",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 200, 220),
                BackColor = Color.Transparent,
                Size = new Size(24, 24),
                Location = new Point(this.Width - 30, 8),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };
            btnX.MouseEnter += (s, e) => btnX.ForeColor = Color.FromArgb(255, 100, 100);
            btnX.MouseLeave += (s, e) => btnX.ForeColor = Color.FromArgb(180, 200, 220);
            btnX.Click += (s, e) => Dismiss();
            this.Controls.Add(btnX);
        }

        protected override bool ShowWithoutActivation
        {
            get { return suppressActivationOnShow; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeInterop.WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        public void ShowWithAnimation()
        {
            this.suppressActivationOnShow = false;
            this.isClosing = false;
            this.Opacity = 0.0;
            this.Show();
            this.BringToFront();
            this.Focus();
        }

        /// <summary>
        /// Displays this popup as a centered splash screen (Bijoy-style startup/activation)
        /// with smooth fade animation, auto-dismiss timer, and reveal callback.
        /// </summary>
        public void ShowAsSplash(int durationMs = 1800, Action onClosed = null, bool activateOnShow = true)
        {
            this.StartPosition = FormStartPosition.CenterScreen;
            this.splashClosedCallback = onClosed;
            this.callbackInvoked = false;
            this.isClosing = false;
            this.suppressActivationOnShow = !activateOnShow;
            this.Opacity = 0.0;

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
            if (activateOnShow)
            {
                this.BringToFront();
                this.Activate();
            }
            else if (this.IsHandleCreated)
            {
                NativeInterop.EnsureTopMostNoActivate(this.Handle);
            }
            this.suppressActivationOnShow = false;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            dwmRounded = NativeInterop.ApplyCrispRoundedWindow(this.Handle, Color.FromArgb(80, 145, 165));
            if (!dwmRounded)
            {
                using (GraphicsPath rgnPath = GetRoundedRect(new RectangleF(0, 0, this.Width, this.Height), 12f))
                {
                    this.Region = new Region(rgnPath);
                }
            }
        }

        private void StartOpenAnimation()
        {
            if (isClosing || this.IsDisposed) return;
            StopAnimTimer();

            this.Opacity = 0.0;
            animTimer = new Timer();
            animTimer.Interval = 15;
            animTimer.Tick += (s, e) =>
            {
                if (this.IsDisposed || isClosing)
                {
                    StopAnimTimer();
                    return;
                }
                double next = this.Opacity + 0.09;
                if (next >= 1.0)
                {
                    this.Opacity = 1.0;
                    StopAnimTimer();
                }
                else
                {
                    this.Opacity = next;
                }
            };
            animTimer.Start();
        }

        public void Dismiss()
        {
            if (isClosing || this.IsDisposed) return;
            isClosing = true;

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

            StopAnimTimer();

            // If form handle isn't created yet, close immediately
            if (!this.IsHandleCreated)
            {
                this.Close();
                return;
            }

            int closeTick = 0;
            const int totalCloseTicks = 8; // ~120ms smooth fade-out
            double startOpacity = this.Opacity;

            animTimer = new Timer();
            animTimer.Interval = 15;
            animTimer.Tick += (s, e) =>
            {
                if (this.IsDisposed)
                {
                    StopAnimTimer();
                    return;
                }
                closeTick++;
                double t = Math.Min(1.0, (double)closeTick / totalCloseTicks);
                this.Opacity = Math.Max(0.0, startOpacity * (1.0 - t));
                if (closeTick >= totalCloseTicks)
                {
                    StopAnimTimer();
                    this.Close();
                }
            };
            animTimer.Start();
        }

        private void StopAnimTimer()
        {
            if (animTimer != null)
            {
                try
                {
                    animTimer.Stop();
                    animTimer.Dispose();
                }
                catch { }
                animTimer = null;
            }
        }

        private void CleanUpAndInvokeCallback()
        {
            StopAnimTimer();
            if (splashTimer != null)
            {
                try { splashTimer.Stop(); splashTimer.Dispose(); } catch { }
                splashTimer = null;
            }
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
                Color.FromArgb(24, 28, 42),
                Color.FromArgb(12, 15, 24)))
            {
                g.FillRectangle(bgBrush, rect);
            }

            // Subtle glowing radial aura behind the logo
            int auraDiameter = 175;
            int auraX = (w - auraDiameter) / 2;
            int auraY = 12;
            using (GraphicsPath auraPath = new GraphicsPath())
            {
                auraPath.AddEllipse(auraX, auraY, auraDiameter, auraDiameter);
                using (PathGradientBrush auraBrush = new PathGradientBrush(auraPath))
                {
                    auraBrush.CenterColor = Color.FromArgb(55, 0, 165, 145);
                    auraBrush.SurroundColors = new Color[] { Color.Transparent };
                    g.FillPath(auraBrush, auraPath);
                }
            }

            // 2. LARGE SHADIN KEYBOARD MAIN LOGO
            int logoSize = 96;
            int logoX = (w - logoSize) / 2;
            int logoY = 24;
            RectangleF logoRect = new RectangleF(logoX, logoY, logoSize, logoSize);

            RectangleF shadowRect = new RectangleF(logoX + 2, logoY + 4, logoSize, logoSize);
            using (GraphicsPath shadowPath = GetRoundedRect(shadowRect, 22f))
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(95, 0, 0, 0)))
            {
                g.FillPath(shadowBrush, shadowPath);
            }

            using (LinearGradientBrush badgeBrush = new LinearGradientBrush(logoRect,
                Color.FromArgb(13, 71, 161),
                Color.FromArgb(0, 175, 145),
                45f))
            {
                using (GraphicsPath badgePath = GetRoundedRect(logoRect, 22f))
                {
                    g.FillPath(badgeBrush, badgePath);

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

            float dotR = logoSize * 0.028f;
            using (SolidBrush dotBrush = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
            {
                g.FillEllipse(dotBrush, barX - (logoSize * 0.09f), barY + (barH * 0.15f), dotR * 2, dotR * 2);
                g.FillEllipse(dotBrush, barX + barW + (logoSize * 0.04f), barY + (barH * 0.15f), dotR * 2, dotR * 2);
            }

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

            using (StringFormat sfCenter = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoClip
            })
            {
                using (Font titleFont = BengaliFontHelper.GetFont(21f, FontStyle.Bold))
                {
                    RectangleF shadowTitle = new RectangleF(1, 130, w, 54);
                    RectangleF mainTitle = new RectangleF(0, 129, w, 54);

                    using (SolidBrush shadowB = new SolidBrush(Color.FromArgb(160, 0, 0, 0)))
                    {
                        g.DrawString("স্বাধীন কীবোর্ড", titleFont, shadowB, shadowTitle, sfCenter);
                    }
                    using (SolidBrush titleB = new SolidBrush(Color.White))
                    {
                        g.DrawString("স্বাধীন কীবোর্ড", titleFont, titleB, mainTitle, sfCenter);
                    }
                }

                using (Font verFont = new Font("Segoe UI", 11f, FontStyle.Bold))
                using (SolidBrush verBrush = new SolidBrush(Color.FromArgb(255, 215, 0)))
                {
                    g.DrawString("Version 1.3.5", verFont, verBrush, new RectangleF(0, 185, w, 22), sfCenter);
                }

                using (Font yearFont = new Font("Segoe UI", 10.5f, FontStyle.Regular))
                using (SolidBrush yearBrush = new SolidBrush(Color.FromArgb(180, 205, 230)))
                {
                    g.DrawString("2026", yearFont, yearBrush, new RectangleF(0, 209, w, 20), sfCenter);
                }

                using (Font devFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                using (SolidBrush devBrush = new SolidBrush(Color.FromArgb(148, 226, 213)))
                {
                    g.DrawString("Developed By Sheikh Mahshary Shihab", devFont, devBrush, new RectangleF(0, 235, w, 22), sfCenter);
                }
            }

            // Bottom Green Accent Line
            using (Pen greenLine = new Pen(Color.FromArgb(0, 175, 120), 3f))
            {
                g.DrawLine(greenLine, 35, 270, w - 35, 270);
            }

            if (!dwmRounded)
            {
                using (GraphicsPath borderPath = GetRoundedRect(new RectangleF(1f, 1f, w - 2.5f, h - 2.5f), 11f))
                using (Pen borderPen = new Pen(Color.FromArgb(80, 140, 160), 1.5f))
                {
                    g.DrawPath(borderPen, borderPath);
                }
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

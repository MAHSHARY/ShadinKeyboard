using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace ShadinKeyboard
{
    /// <summary>
    /// Focus-safe, click-through animated toast pill shown briefly when switching keyboard modes.
    /// Never steals keyboard focus from the active typing window.
    /// </summary>
    public class ModeToastForm : Form
    {
        private string displayTitle = string.Empty;
        private string displaySub = string.Empty;
        private Color accentColor = Color.FromArgb(0, 175, 145);

        private Timer animTimer;
        private int holdTicks = 0;
        private int phase = 0; // 0 = fade in, 1 = hold, 2 = fade out
        private bool dwmRounded = false;

        public ModeToastForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.Size = new Size(264, 52);
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.DoubleBuffered = true;
            this.BackColor = Color.FromArgb(18, 24, 34);
            this.Opacity = 0.0;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            dwmRounded = NativeInterop.ApplyCrispRoundedWindow(this.Handle, accentColor);
            if (!dwmRounded)
            {
                using (GraphicsPath p = GetRoundedRect(new RectangleF(0, 0, this.Width, this.Height), 12f))
                {
                    this.Region = new Region(p);
                }
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                cp.ExStyle |= 0x00000020; // WS_EX_TRANSPARENT (click-through)
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        public void ShowMode(LayoutMode mode)
        {
            if (mode == LayoutMode.BijoyUnicode)
            {
                displayTitle = "স্বাধীন ইউনিকোড (Unicode)";
                displaySub = "বিজয় ইউনিকোড টাইপিং সক্রিয়";
                accentColor = Color.FromArgb(46, 204, 113);
            }
            else if (mode == LayoutMode.BijoyClassic)
            {
                displayTitle = "স্বাধীন ক্লাসিক (Classic)";
                displaySub = "SutonnyMJ ক্লাসিক টাইপিং সক্রিয়";
                accentColor = Color.FromArgb(255, 193, 7);
            }
            else if (mode == LayoutMode.AvroPhonetic)
            {
                displayTitle = "অভ্র ফোনেটিক (Avro)";
                displaySub = "বাংলিশ টাইপিং সক্রিয় (ami = আমি)";
                accentColor = Color.FromArgb(56, 189, 248);
            }
            else
            {
                displayTitle = "English Mode";
                displaySub = "ইংরেজি টাইপিং সক্রিয়";
                accentColor = Color.FromArgb(160, 175, 195);
            }

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            this.Location = new Point(wa.Left + (wa.Width - this.Width) / 2, wa.Top + 56);

            phase = 0;
            holdTicks = 0;
            this.Opacity = 0.0;
            if (this.IsHandleCreated)
            {
                dwmRounded = NativeInterop.ApplyCrispRoundedWindow(this.Handle, accentColor);
            }
            if (!this.Visible)
            {
                this.Show();
            }
            this.Invalidate();

            if (animTimer != null)
            {
                animTimer.Stop();
                animTimer.Dispose();
            }
            animTimer = new Timer();
            animTimer.Interval = 20;
            animTimer.Tick += OnAnimTick;
            animTimer.Start();
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            if (this.IsDisposed)
            {
                StopTimer();
                return;
            }

            if (phase == 0)
            {
                double next = this.Opacity + 0.16;
                if (next >= 0.94)
                {
                    this.Opacity = 0.94;
                    phase = 1;
                    holdTicks = 0;
                }
                else
                {
                    this.Opacity = next;
                }
            }
            else if (phase == 1)
            {
                holdTicks++;
                if (holdTicks >= 42) // ~840ms hold
                {
                    phase = 2;
                }
            }
            else
            {
                double next = this.Opacity - 0.12;
                if (next <= 0.0)
                {
                    this.Opacity = 0.0;
                    StopTimer();
                    this.Hide();
                }
                else
                {
                    this.Opacity = next;
                }
            }
        }

        private void StopTimer()
        {
            if (animTimer != null)
            {
                try { animTimer.Stop(); animTimer.Dispose(); } catch { }
                animTimer = null;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            Rectangle rect = new Rectangle(0, 0, this.Width, this.Height);
            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Point(0, 0), new Point(this.Width, this.Height),
                Color.FromArgb(20, 28, 42),
                Color.FromArgb(14, 19, 30)))
            {
                g.FillRectangle(bg, rect);
            }

            // Glowing status dot on left
            using (SolidBrush dotBrush = new SolidBrush(accentColor))
            {
                g.FillEllipse(dotBrush, 18, 19, 12, 12);
            }

            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Near,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoClip
            })
            {
                using (Font fTitle = BengaliFontHelper.GetFont(10.5f, FontStyle.Bold))
                using (SolidBrush bTitle = new SolidBrush(Color.White))
                {
                    g.DrawString(displayTitle, fTitle, bTitle, new RectangleF(38, 6, this.Width - 52, 22), sf);
                }
                using (Font fSub = BengaliFontHelper.GetFont(8.2f, FontStyle.Regular))
                using (SolidBrush bSub = new SolidBrush(Color.FromArgb(180, 200, 225)))
                {
                    g.DrawString(displaySub, fSub, bSub, new RectangleF(38, 27, this.Width - 52, 18), sf);
                }
            }

            if (!dwmRounded)
            {
                using (GraphicsPath borderPath = GetRoundedRect(new RectangleF(1f, 1f, this.Width - 2.5f, this.Height - 2.5f), 11f))
                using (Pen borderPen = new Pen(accentColor, 1.5f))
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

        protected override void Dispose(bool disposing)
        {
            if (disposing) StopTimer();
            base.Dispose(disposing);
        }
    }
}

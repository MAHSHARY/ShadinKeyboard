using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShadinKeyboard
{
    public class FloatingBarForm : Form
    {
        private readonly KeyboardHook hook;
        private readonly LayoutEngine engine;
        private NoteManagerForm noteManagerForm;
        private AboutPopupForm aboutPopupForm;
        private KeyboardLayoutForm layoutForm;
        private UpdaterForm updaterForm;
        private ModeToastForm modeToast;

        public Action OnExitForUpdate { get; set; }
        public bool ShowModeToast { get; set; }
        public bool ShowOnlyOnDesktop { get; set; }

        private Panel pnlGrip;
        private Panel pnlLogo;
        private Panel pnlIconBadge;
        private Panel pnlModePill;
        private ContextMenuStrip modeMenu;
        private ToolStripMenuItem miPillEng;
        private ToolStripMenuItem miPillUni;
        private ToolStripMenuItem miPillClassic;
        private ToolStripMenuItem miPillAvro;
        private Button btnNotes;
        private Button btnLayout;
        private Button btnMinimize;
        private Button btnClose;
        private ToolTip toolTip;

        private bool modePillHovered = false;
        private Timer fadeTimer;
        private Timer monitorTimer;
        private bool suppressFirstToast = true;
        private bool dwmRounded = false;

        private DateTime modeMenuClosedAt = DateTime.MinValue;
        private DateTime lastInteractionUtc = DateTime.UtcNow;
        private bool isIdleDimmed = false;
        private bool manuallyHidden = false;
        private bool autoHiddenForApp = false;
        private bool isSplashActive = false;
        private bool suppressActivationOnShow = false;
        private AboutPopupForm activeSplashForm = null;
        private Point dragStartScreenPos = Point.Empty;
        private bool dragInitiated = false;
        private const double IdleDimOpacity = 0.45;

        public FloatingBarForm(KeyboardHook keyboardHook, LayoutEngine layoutEngine)
        {
            if (keyboardHook == null) throw new ArgumentNullException("keyboardHook");
            if (layoutEngine == null) throw new ArgumentNullException("layoutEngine");

            hook = keyboardHook;
            engine = layoutEngine;
            ShowModeToast = true;
            ShowOnlyOnDesktop = true;

            InitializeComponent();

            monitorTimer = new Timer();
            monitorTimer.Interval = 200;
            monitorTimer.Tick += OnMonitorTick;
            monitorTimer.Start();

            hook.ModeChanged += OnModeChanged;
            UpdateModeDisplay(engine.CurrentMode);
            suppressFirstToast = false;
        }

        private void InitializeComponent()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.Size = new Size(376, 40);
            this.BackColor = Color.FromArgb(18, 28, 36);
            this.DoubleBuffered = true;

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

            ResetToTopCenter();

            toolTip = new ToolTip
            {
                AutoPopDelay = 5000,
                InitialDelay = 350,
                ReshowDelay = 200,
                ShowAlways = true
            };

            // 0. Subtle Drag Grip (⋮⋮)
            pnlGrip = new Panel
            {
                Location = new Point(10, 8),
                Size = new Size(10, 24),
                BackColor = Color.Transparent,
                Cursor = Cursors.SizeAll
            };
            pnlGrip.Paint += OnPaintGrip;
            pnlGrip.MouseDown += OnDragMouseDown;
            toolTip.SetToolTip(pnlGrip, "টেনে সরান (Drag Toolbar)");

            // 1. Bengali Logo ("স্বাধীন")
            pnlLogo = new Panel
            {
                Location = new Point(22, 4),
                Size = new Size(64, 32),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            pnlLogo.Paint += OnPaintLogo;
            AttachLogoDragAndClick(pnlLogo);
            toolTip.SetToolTip(pnlLogo, "স্বাধীন পরিচিতি (About Shadin) - ক্লিক করুন");

            // 2. Shadin Mini Badge ("স্বা")
            pnlIconBadge = new Panel
            {
                Location = new Point(88, 8),
                Size = new Size(24, 24),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            pnlIconBadge.Paint += OnPaintIconBadge;
            AttachLogoDragAndClick(pnlIconBadge);
            toolTip.SetToolTip(pnlIconBadge, "স্বাধীন লোগো (Shadin Logo)");

            // 3. Custom Mode Selector Pill (Sleek dark-glass capsule dropdown)
            InitModeMenu();
            pnlModePill = new Panel
            {
                Location = new Point(118, 7),
                Size = new Size(130, 26),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            pnlModePill.Paint += OnPaintModePill;
            pnlModePill.MouseEnter += (s, e) => { modePillHovered = true; ResetIdleTimer(); pnlModePill.Invalidate(); };
            pnlModePill.MouseLeave += (s, e) => { modePillHovered = false; pnlModePill.Invalidate(); };
            pnlModePill.Click += (s, e) =>
            {
                if (modeMenu.Visible)
                {
                    modeMenu.Close();
                    return;
                }
                if ((DateTime.UtcNow - modeMenuClosedAt).TotalMilliseconds < 300)
                {
                    return;
                }
                ResetIdleTimer();
                modeMenu.Show(pnlModePill, new Point(0, pnlModePill.Height + 3));
            };
            toolTip.SetToolTip(pnlModePill, "কীবোর্ড মোড পরিবর্তন করুন (Ctrl+Alt+B)");

            // 4. NotePad & Converter Button (Custom painted notepad icon)
            btnNotes = new Button
            {
                Location = new Point(254, 7),
                Size = new Size(26, 26),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            btnNotes.FlatAppearance.BorderSize = 0;
            btnNotes.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 65, 78);
            btnNotes.FlatAppearance.MouseDownBackColor = Color.FromArgb(35, 52, 62);
            btnNotes.Paint += OnPaintNotesButton;
            btnNotes.Click += (s, e) => ShowNoteManager(0);
            toolTip.SetToolTip(btnNotes, "বাংলা নোটপ্যাড ও কনভার্টার (NotePad & Converter)");

            // 5. Keyboard Layout Viewer Button (Custom painted mini keyboard icon)
            btnLayout = new Button
            {
                Location = new Point(282, 7),
                Size = new Size(26, 26),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            btnLayout.FlatAppearance.BorderSize = 0;
            btnLayout.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 65, 78);
            btnLayout.FlatAppearance.MouseDownBackColor = Color.FromArgb(35, 52, 62);
            btnLayout.Paint += OnPaintLayoutButton;
            btnLayout.Click += (s, e) => ShowKeyboardLayout(engine.CurrentMode == LayoutMode.AvroPhonetic ? 1 : 0);
            toolTip.SetToolTip(btnLayout, "বিজয় ও অভ্র কীবোর্ড লেআউট দেখুন (Keyboard Layout)");

            // 6. Green Circular Minimize Button
            btnMinimize = new Button
            {
                Location = new Point(312, 8),
                Size = new Size(24, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            btnMinimize.FlatAppearance.BorderSize = 0;
            btnMinimize.FlatAppearance.MouseDownBackColor = Color.Transparent;
            btnMinimize.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btnMinimize.Paint += OnPaintMinimizeButton;
            btnMinimize.Click += (s, e) => HideManually();
            toolTip.SetToolTip(btnMinimize, "টাস্কবার ট্রে-তে লুকান (Hide to Tray)");

            // 7. Sleek Red X Close Button
            btnClose = new Button
            {
                Location = new Point(340, 8),
                Size = new Size(24, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.FlatAppearance.MouseDownBackColor = Color.Transparent;
            btnClose.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btnClose.Paint += OnPaintCloseButton;
            btnClose.Click += (s, e) => HideManually();
            toolTip.SetToolTip(btnClose, "কীবোর্ড লুকান (Hide) - পুনরায় খুলতে ডেস্কটপ বা ট্রে আইকনে ক্লিক করুন");

            this.MouseDown += OnDragMouseDown;

            this.Controls.Add(pnlGrip);
            this.Controls.Add(pnlLogo);
            this.Controls.Add(pnlIconBadge);
            this.Controls.Add(pnlModePill);
            this.Controls.Add(btnNotes);
            this.Controls.Add(btnLayout);
            this.Controls.Add(btnMinimize);
            this.Controls.Add(btnClose);
        }

        private void InitModeMenu()
        {
            modeMenu = new ContextMenuStrip();
            modeMenu.Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Regular);
            modeMenu.BackColor = Color.FromArgb(24, 32, 46);
            modeMenu.ForeColor = Color.White;
            modeMenu.Renderer = new DarkMenuRenderer();

            miPillEng = new ToolStripMenuItem("English Mode   [Ctrl+Alt+E]", null, (s, e) => hook.SwitchMode(LayoutMode.English));
            miPillUni = new ToolStripMenuItem("ইউনিকোড (Unicode)   [Ctrl+Alt+B]", null, (s, e) => hook.SwitchMode(LayoutMode.BijoyUnicode));
            miPillClassic = new ToolStripMenuItem("ক্লাসিক (Classic)   [Ctrl+Alt+V]", null, (s, e) => hook.SwitchMode(LayoutMode.BijoyClassic));
            miPillAvro = new ToolStripMenuItem("অভ্র (Avro)   [Ctrl+Alt+A]", null, (s, e) => hook.SwitchMode(LayoutMode.AvroPhonetic));

            modeMenu.Items.Add(miPillEng);
            modeMenu.Items.Add(miPillUni);
            modeMenu.Items.Add(miPillClassic);
            modeMenu.Items.Add(miPillAvro);
            modeMenu.Closed += (s, e) =>
            {
                modeMenuClosedAt = DateTime.UtcNow;
                ResetIdleTimer();
            };
        }

        private void OnPaintGrip(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush dot = new SolidBrush(Color.FromArgb(110, 145, 165)))
            {
                for (int r = 0; r < 3; r++)
                {
                    g.FillEllipse(dot, 1, 4 + r * 6, 3, 3);
                    g.FillEllipse(dot, 6, 4 + r * 6, 3, 3);
                }
            }
        }

        private void OnPaintLogo(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            using (Font font = BengaliFontHelper.GetFont(13f, FontStyle.Bold))
            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoClip
            })
            {
                // Compensate for Hind Siliguri's extra bottom descent so visual center aligns at y=20
                RectangleF rect = new RectangleF(0, 5.5f, pnlLogo.Width, pnlLogo.Height);
                using (SolidBrush redBrush = new SolidBrush(Color.FromArgb(255, 82, 82)))
                {
                    g.DrawString("স্বাধীন", font, redBrush, rect, sf);
                }
            }
        }

        private void OnPaintIconBadge(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            RectangleF r = new RectangleF(1, 1, 21, 21);
            using (GraphicsPath path = GetRoundedRect(r, 6f))
            using (LinearGradientBrush bg = new LinearGradientBrush(r,
                Color.FromArgb(13, 71, 161),
                Color.FromArgb(0, 175, 145),
                45f))
            using (Pen gold = new Pen(Color.FromArgb(255, 215, 0), 1.3f))
            {
                g.FillPath(bg, path);
                g.DrawPath(gold, path);
            }

            using (Font f = BengaliFontHelper.GetFont(8.5f, FontStyle.Bold))
            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoClip
            })
            {
                g.DrawString("স্বা", f, Brushes.White, new RectangleF(r.X, r.Y + 2.5f, r.Width, r.Height), sf);
            }
        }

        private void OnPaintModePill(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            RectangleF r = new RectangleF(0.5f, 0.5f, pnlModePill.Width - 1.5f, pnlModePill.Height - 1.5f);
            Color bgTop = modePillHovered ? Color.FromArgb(46, 62, 80) : Color.FromArgb(32, 44, 58);
            Color bgBot = modePillHovered ? Color.FromArgb(36, 48, 64) : Color.FromArgb(24, 34, 46);

            Color dotColor;
            string label;
            if (engine.CurrentMode == LayoutMode.BijoyUnicode)
            {
                dotColor = Color.FromArgb(46, 204, 113);
                label = "ইউনিকোড";
            }
            else if (engine.CurrentMode == LayoutMode.BijoyClassic)
            {
                dotColor = Color.FromArgb(255, 193, 7);
                label = "ক্লাসিক";
            }
            else if (engine.CurrentMode == LayoutMode.AvroPhonetic)
            {
                dotColor = Color.FromArgb(56, 189, 248);
                label = "অভ্র (Avro)";
            }
            else
            {
                dotColor = Color.FromArgb(165, 180, 200);
                label = "English";
            }

            using (GraphicsPath path = GetRoundedRect(r, 12f))
            using (LinearGradientBrush bg = new LinearGradientBrush(r, bgTop, bgBot, 90f))
            using (Pen borderPen = new Pen(modePillHovered ? dotColor : Color.FromArgb(72, 95, 118), 1.2f))
            {
                g.FillPath(bg, path);
                g.DrawPath(borderPen, path);
            }

            // Status Dot (exact center inside 26px pill: y = 9..17 -> mid 13)
            using (SolidBrush dotBrush = new SolidBrush(dotColor))
            {
                g.FillEllipse(dotBrush, 10, 9f, 8f, 8f);
            }

            // Mode Text: use Segoe UI for English, Hind Siliguri with baseline compensation for Bengali
            bool isEng = (engine.CurrentMode == LayoutMode.English);
            float yOffset = isEng ? 0.5f : (engine.CurrentMode == LayoutMode.AvroPhonetic ? 2.5f : 3.5f);
            using (Font f = isEng ? new Font("Segoe UI", 9.2f, FontStyle.Bold) : BengaliFontHelper.GetFont(9.5f, FontStyle.Bold))
            using (SolidBrush txtBrush = new SolidBrush(Color.White))
            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Near,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoClip
            })
            {
                g.DrawString(label, f, txtBrush, new RectangleF(23, yOffset, pnlModePill.Width - 40, pnlModePill.Height), sf);
            }

            // Down Chevron
            using (Pen chev = new Pen(Color.FromArgb(190, 215, 235), 1.6f))
            {
                chev.StartCap = LineCap.Round;
                chev.EndCap = LineCap.Round;
                int cx = pnlModePill.Width - 15;
                int cy = 11;
                g.DrawLine(chev, cx, cy, cx + 4, cy + 4);
                g.DrawLine(chev, cx + 4, cy + 4, cx + 8, cy);
            }
        }

        private void OnPaintNotesButton(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            // Pixel-aligned crisp vertical/horizontal lines
            g.SmoothingMode = SmoothingMode.None;

            using (Pen p = new Pen(Color.FromArgb(255, 215, 100), 1f))
            {
                g.DrawRectangle(p, 6, 5, 13, 15);
                g.DrawLine(p, 9, 9, 16, 9);
                g.DrawLine(p, 9, 13, 16, 13);
                g.DrawLine(p, 9, 17, 14, 17);
            }
        }

        private void OnPaintLayoutButton(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            // Pixel-aligned crisp mini keyboard
            g.SmoothingMode = SmoothingMode.None;

            Rectangle kbRect = new Rectangle(4, 6, 18, 13);
            using (Pen borderPen = new Pen(Color.FromArgb(148, 226, 213), 1f))
            {
                g.DrawRectangle(borderPen, kbRect);
            }

            using (SolidBrush keyBrush = new SolidBrush(Color.FromArgb(230, 245, 240)))
            {
                for (int i = 0; i < 4; i++)
                    g.FillRectangle(keyBrush, 6 + i * 4, 9, 2, 2);
                for (int i = 0; i < 4; i++)
                    g.FillRectangle(keyBrush, 6 + i * 4, 12, 2, 2);
                g.FillRectangle(keyBrush, 8, 16, 10, 2);
            }
        }

        private void OnPaintMinimizeButton(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle r = new Rectangle(2, 2, 20, 20);
            using (LinearGradientBrush b = new LinearGradientBrush(r,
                Color.FromArgb(72, 199, 142),
                Color.FromArgb(28, 132, 84),
                90f))
            {
                g.FillEllipse(b, r);
            }

            using (Pen p = new Pen(Color.FromArgb(140, 255, 255, 255), 1f))
            {
                g.DrawEllipse(p, r);
            }

            using (Pen arrowPen = new Pen(Color.White, 2f))
            {
                arrowPen.StartCap = LineCap.Round;
                arrowPen.EndCap = LineCap.Round;
                g.DrawLine(arrowPen, 12, 7, 12, 14);
                g.DrawLine(arrowPen, 8, 11, 12, 15);
                g.DrawLine(arrowPen, 16, 11, 12, 15);
            }
        }

        private void OnPaintCloseButton(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle r = new Rectangle(2, 2, 20, 20);
            using (SolidBrush circleBrush = new SolidBrush(Color.FromArgb(65, 235, 64, 64)))
            {
                g.FillEllipse(circleBrush, r);
            }

            using (Pen pen = new Pen(Color.FromArgb(255, 95, 95), 2.2f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, 7, 7, 17, 17);
                g.DrawLine(pen, 17, 7, 7, 17);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle rect = new Rectangle(0, 0, this.Width, this.Height);
            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Point(0, 0), new Point(this.Width, this.Height),
                Color.FromArgb(18, 28, 38),
                Color.FromArgb(20, 42, 40)))
            {
                g.FillRectangle(bg, rect);
            }

            if (!dwmRounded)
            {
                using (GraphicsPath borderPath = GetRoundedRect(new RectangleF(0.8f, 0.8f, this.Width - 2.2f, this.Height - 2.2f), 9f))
                using (Pen borderPen = new Pen(Color.FromArgb(75, 160, 150), 1.4f))
                {
                    g.DrawPath(borderPen, borderPath);
                }
            }
        }

        private void AttachLogoDragAndClick(Control ctrl)
        {
            ctrl.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    dragStartScreenPos = Cursor.Position;
                    dragInitiated = false;
                    ResetIdleTimer();
                }
            };
            ctrl.MouseMove += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && !dragInitiated)
                {
                    Point cur = Cursor.Position;
                    if (Math.Abs(cur.X - dragStartScreenPos.X) >= 4 || Math.Abs(cur.Y - dragStartScreenPos.Y) >= 4)
                    {
                        dragInitiated = true;
                        NativeInterop.ReleaseCapture();
                        NativeInterop.SendMessage(this.Handle, NativeInterop.WM_NCLBUTTONDOWN, NativeInterop.HTCAPTION, 0);
                        ClampToScreen();
                        ResetIdleTimer();
                    }
                }
            };
            ctrl.MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && !dragInitiated)
                {
                    ShowAboutPopup();
                }
                dragInitiated = false;
            };
        }

        private void OnDragMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ResetIdleTimer();
                NativeInterop.ReleaseCapture();
                NativeInterop.SendMessage(this.Handle, NativeInterop.WM_NCLBUTTONDOWN, NativeInterop.HTCAPTION, 0);
                ClampToScreen();
                ResetIdleTimer();
            }
        }

        public void ResetToTopCenter()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            this.Location = new Point(wa.Left + (wa.Width - this.Width) / 2, wa.Top + 10);
            ClampToScreen();
        }

        public void ClampToScreen()
        {
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            int nx = this.Left;
            int ny = this.Top;
            if (nx < wa.Left) nx = wa.Left;
            if (ny < wa.Top) ny = wa.Top;
            if (nx + this.Width > wa.Right) nx = wa.Right - this.Width;
            if (ny + this.Height > wa.Bottom) ny = wa.Bottom - this.Height;
            if (nx != this.Left || ny != this.Top)
            {
                this.Location = new Point(nx, ny);
            }
        }

        public void ResetIdleTimer()
        {
            lastInteractionUtc = DateTime.UtcNow;
            if (isIdleDimmed)
            {
                isIdleDimmed = false;
                if (this.Visible) AnimateOpacityTo(1.0);
            }
        }

        public void HideManually()
        {
            manuallyHidden = true;
            autoHiddenForApp = false;
            HideWithFade();
        }

        private void OnMonitorTick(object sender, EventArgs e)
        {
            if (this.IsDisposed) return;

            if (this.Visible && this.WindowState != FormWindowState.Normal)
            {
                this.WindowState = FormWindowState.Normal;
            }

            // 1. Desktop / Home-Screen-only visibility
            if (ShowOnlyOnDesktop && !manuallyHidden && !isSplashActive && (modeMenu == null || !modeMenu.Visible))
            {
                bool isDesktop = NativeInterop.IsDesktopOrSelfForeground();
                if (!isDesktop && this.Visible)
                {
                    autoHiddenForApp = true;
                    StopFadeTimer();
                    this.Hide();
                    return;
                }
                else if (isDesktop && (autoHiddenForApp || !this.Visible))
                {
                    autoHiddenForApp = false;
                    ShowWithFade(false);
                    return;
                }
            }

            // 2. Auto-dim opacity after 6 seconds of idle inactivity
            if (this.Visible)
            {
                bool hovering = this.Bounds.Contains(Cursor.Position) || (modeMenu != null && modeMenu.Visible);
                if (hovering)
                {
                    lastInteractionUtc = DateTime.UtcNow;
                    if (isIdleDimmed)
                    {
                        isIdleDimmed = false;
                        AnimateOpacityTo(1.0);
                    }
                }
                else if (!isIdleDimmed && (DateTime.UtcNow - lastInteractionUtc).TotalSeconds >= 6.0)
                {
                    isIdleDimmed = true;
                    AnimateOpacityTo(IdleDimOpacity);
                }
            }
        }

        private void StopFadeTimer()
        {
            if (fadeTimer != null)
            {
                try { fadeTimer.Stop(); fadeTimer.Dispose(); } catch { }
                fadeTimer = null;
            }
        }

        private void AnimateOpacityTo(double targetOpacity)
        {
            if (this.IsDisposed || !this.Visible) return;
            StopFadeTimer();

            fadeTimer = new Timer();
            fadeTimer.Interval = 20;
            fadeTimer.Tick += (s, e) =>
            {
                if (this.IsDisposed || !this.Visible)
                {
                    StopFadeTimer();
                    return;
                }
                double diff = targetOpacity - this.Opacity;
                if (Math.Abs(diff) <= 0.08)
                {
                    this.Opacity = targetOpacity;
                    StopFadeTimer();
                }
                else
                {
                    this.Opacity += Math.Sign(diff) * 0.08;
                }
            };
            fadeTimer.Start();
        }

        public void ShowWithFade(bool activate = true)
        {
            if (this.IsDisposed) return;
            StopFadeTimer();
            manuallyHidden = false;
            autoHiddenForApp = false;
            isIdleDimmed = false;
            lastInteractionUtc = DateTime.UtcNow;

            if (this.WindowState != FormWindowState.Normal)
            {
                this.WindowState = FormWindowState.Normal;
            }
            ClampToScreen();
            suppressActivationOnShow = !activate;
            this.Opacity = 0.0;
            if (!this.Visible)
            {
                this.Show();
            }
            if (activate)
            {
                this.BringToFront();
                this.Activate();
            }
            else if (this.IsHandleCreated)
            {
                NativeInterop.EnsureTopMostNoActivate(this.Handle);
            }
            suppressActivationOnShow = false;

            AnimateOpacityTo(1.0);
        }

        public void HideWithFade()
        {
            if (this.IsDisposed || !this.Visible) return;
            StopFadeTimer();

            fadeTimer = new Timer();
            fadeTimer.Interval = 15;
            fadeTimer.Tick += (s, e) =>
            {
                if (this.IsDisposed)
                {
                    StopFadeTimer();
                    return;
                }
                double next = this.Opacity - 0.14;
                if (next <= 0.0)
                {
                    this.Opacity = 0.0;
                    StopFadeTimer();
                    this.Hide();
                    this.Opacity = 1.0;
                }
                else
                {
                    this.Opacity = next;
                }
            };
            fadeTimer.Start();
        }

        /// <summary>
        /// Called when the user clicks the shortcut or tray icon:
        /// Displays the animated Bijoy-style middle splash popup, then reveals the capsule topbar.
        /// </summary>
        public void ActivateFromTrayOrShortcut()
        {
            ShowSplashThenRevealBar(true);
        }

        public void ShowSplashThenRevealBar(bool activate)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(() => ShowSplashThenRevealBar(activate)));
                return;
            }

            manuallyHidden = false;
            autoHiddenForApp = false;

            if (activeSplashForm != null && !activeSplashForm.IsDisposed)
            {
                if (activate)
                {
                    activeSplashForm.BringToFront();
                    activeSplashForm.Activate();
                }
                return;
            }

            isSplashActive = true;
            activeSplashForm = new AboutPopupForm();
            activeSplashForm.ShowAsSplash(1800, () =>
            {
                isSplashActive = false;
                activeSplashForm = null;
                ResetToTopCenter();
                ShowWithFade(activate);
            }, activate);
        }

        public void ShowAboutPopup()
        {
            if (aboutPopupForm == null || aboutPopupForm.IsDisposed)
            {
                aboutPopupForm = new AboutPopupForm();
                aboutPopupForm.StartPosition = FormStartPosition.Manual;
                int px = this.Left + (this.Width - aboutPopupForm.Width) / 2;
                int py = this.Bottom + 8;
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                if (px < wa.Left) px = wa.Left + 10;
                if (px + aboutPopupForm.Width > wa.Right) px = wa.Right - aboutPopupForm.Width - 10;
                if (py + aboutPopupForm.Height > wa.Bottom) py = this.Top - aboutPopupForm.Height - 8;
                aboutPopupForm.Location = new Point(px, py);
            }
            aboutPopupForm.ShowWithAnimation();
        }

        private void OnModeChanged(LayoutMode mode)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(() =>
                {
                    UpdateModeDisplay(mode);
                    ShowToastIfEnabled(mode);
                }));
            }
            else
            {
                UpdateModeDisplay(mode);
                ShowToastIfEnabled(mode);
            }
        }

        private void ShowToastIfEnabled(LayoutMode mode)
        {
            if (suppressFirstToast || !ShowModeToast) return;
            try
            {
                if (modeToast == null || modeToast.IsDisposed)
                {
                    modeToast = new ModeToastForm();
                }
                modeToast.ShowMode(mode);
            }
            catch { }
        }

        private void UpdateModeDisplay(LayoutMode mode)
        {
            miPillEng.Checked = (mode == LayoutMode.English);
            miPillUni.Checked = (mode == LayoutMode.BijoyUnicode);
            miPillClassic.Checked = (mode == LayoutMode.BijoyClassic);
            miPillAvro.Checked = (mode == LayoutMode.AvroPhonetic);
            if (pnlModePill != null) pnlModePill.Invalidate();
        }

        public void ShowNoteManager(int tabIndex)
        {
            if (noteManagerForm == null || noteManagerForm.IsDisposed)
            {
                noteManagerForm = new NoteManagerForm();
            }
            if (noteManagerForm.WindowState == FormWindowState.Minimized)
                noteManagerForm.WindowState = FormWindowState.Normal;
            noteManagerForm.SelectTab(tabIndex);
            noteManagerForm.Show();
            noteManagerForm.BringToFront();
            noteManagerForm.Activate();
            noteManagerForm.Focus();
        }

        public void ShowKeyboardLayout(int tabIndex)
        {
            if (layoutForm == null || layoutForm.IsDisposed)
            {
                layoutForm = new KeyboardLayoutForm();
            }
            if (layoutForm.WindowState == FormWindowState.Minimized)
                layoutForm.WindowState = FormWindowState.Normal;
            layoutForm.SelectTab(tabIndex);
            layoutForm.Show();
            layoutForm.BringToFront();
            layoutForm.Activate();
            layoutForm.Focus();
        }

        public void ShowUpdater(ReleaseInfo preloadedRelease = null)
        {
            if (updaterForm != null && !updaterForm.IsDisposed)
            {
                updaterForm.Close();
                updaterForm.Dispose();
            }
            Action exitAction = OnExitForUpdate ?? new Action(() => Application.Exit());
            updaterForm = new UpdaterForm(exitAction, preloadedRelease);
            updaterForm.Show();
            updaterForm.BringToFront();
            updaterForm.Activate();
            updaterForm.Focus();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            dwmRounded = NativeInterop.ApplyCrispRoundedWindow(this.Handle, Color.FromArgb(72, 165, 150));
            if (!dwmRounded)
            {
                using (GraphicsPath rgn = GetRoundedRect(new RectangleF(0, 0, this.Width, this.Height), 10f))
                {
                    this.Region = new Region(rgn);
                }
            }

            try
            {
                NativeInterop.ChangeWindowMessageFilter(NativeInterop.WM_SHADIN_ACTIVATE, NativeInterop.MSGFLT_ADD);
            }
            catch { }

            try
            {
                uint mod = NativeInterop.MOD_CONTROL | NativeInterop.MOD_ALT | NativeInterop.MOD_NOREPEAT;
                NativeInterop.RegisterHotKey(this.Handle, 1, mod, (uint)Keys.B);
                NativeInterop.RegisterHotKey(this.Handle, 2, mod, (uint)Keys.V);
                NativeInterop.RegisterHotKey(this.Handle, 3, mod, (uint)Keys.E);
                NativeInterop.RegisterHotKey(this.Handle, 4, mod, (uint)Keys.Space);
                NativeInterop.RegisterHotKey(this.Handle, 5, mod, (uint)Keys.A);
            }
            catch { }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (monitorTimer != null)
            {
                try { monitorTimer.Stop(); monitorTimer.Dispose(); } catch { }
                monitorTimer = null;
            }
            StopFadeTimer();
            try
            {
                NativeInterop.UnregisterHotKey(this.Handle, 1);
                NativeInterop.UnregisterHotKey(this.Handle, 2);
                NativeInterop.UnregisterHotKey(this.Handle, 3);
                NativeInterop.UnregisterHotKey(this.Handle, 4);
                NativeInterop.UnregisterHotKey(this.Handle, 5);
            }
            catch { }
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeInterop.WM_MOVING && m.LParam != IntPtr.Zero)
            {
                NativeInterop.RECT rc = (NativeInterop.RECT)Marshal.PtrToStructure(m.LParam, typeof(NativeInterop.RECT));
                int w = rc.Right - rc.Left;
                int h = rc.Top < rc.Bottom ? (rc.Bottom - rc.Top) : this.Height;
                Rectangle probe = new Rectangle(rc.Left, rc.Top, w, h);
                Rectangle wa = Screen.FromRectangle(probe).WorkingArea;

                if (rc.Left < wa.Left) rc.Left = wa.Left;
                if (rc.Top < wa.Top) rc.Top = wa.Top;
                if (rc.Left + w > wa.Right) rc.Left = wa.Right - w;
                if (rc.Top + h > wa.Bottom) rc.Top = wa.Bottom - h;
                rc.Right = rc.Left + w;
                rc.Bottom = rc.Top + h;

                Marshal.StructureToPtr(rc, m.LParam, false);
                m.Result = (IntPtr)1;
                return;
            }

            if ((uint)m.Msg == NativeInterop.WM_SHADIN_ACTIVATE)
            {
                ActivateFromTrayOrShortcut();
                return;
            }

            if (m.Msg == NativeInterop.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == 1 || id == 4)
                {
                    if (engine.CurrentMode == LayoutMode.English)
                        hook.SwitchMode(LayoutMode.BijoyUnicode);
                    else if (engine.CurrentMode == LayoutMode.BijoyUnicode)
                        hook.SwitchMode(LayoutMode.BijoyClassic);
                    else if (engine.CurrentMode == LayoutMode.BijoyClassic)
                        hook.SwitchMode(LayoutMode.AvroPhonetic);
                    else
                        hook.SwitchMode(LayoutMode.English);
                }
                else if (id == 2)
                {
                    if (engine.CurrentMode == LayoutMode.BijoyClassic)
                        hook.SwitchMode(LayoutMode.English);
                    else
                        hook.SwitchMode(LayoutMode.BijoyClassic);
                }
                else if (id == 3)
                {
                    hook.SwitchMode(LayoutMode.English);
                }
                else if (id == 5)
                {
                    if (engine.CurrentMode == LayoutMode.AvroPhonetic)
                        hook.SwitchMode(LayoutMode.English);
                    else
                        hook.SwitchMode(LayoutMode.AvroPhonetic);
                }
            }
            base.WndProc(ref m);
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

        protected override bool ShowWithoutActivation
        {
            get { return suppressActivationOnShow; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // Drop shadow
                cp.ExStyle |= NativeInterop.WS_EX_TOOLWINDOW; // Keep out of Alt+Tab and immune to Win+D minimize
                return cp;
            }
        }

        private class DarkMenuRenderer : ToolStripProfessionalRenderer
        {
            public DarkMenuRenderer() : base(new DarkColorTable()) { }
        }

        private class DarkColorTable : ProfessionalColorTable
        {
            public override Color MenuItemSelected { get { return Color.FromArgb(46, 66, 92); } }
            public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(46, 66, 92); } }
            public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(46, 66, 92); } }
            public override Color MenuItemBorder { get { return Color.FromArgb(72, 165, 145); } }
            public override Color ToolStripDropDownBackground { get { return Color.FromArgb(24, 32, 46); } }
            public override Color ImageMarginGradientBegin { get { return Color.FromArgb(24, 32, 46); } }
            public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(24, 32, 46); } }
            public override Color ImageMarginGradientEnd { get { return Color.FromArgb(24, 32, 46); } }
            public override Color CheckBackground { get { return Color.FromArgb(0, 150, 110); } }
            public override Color CheckSelectedBackground { get { return Color.FromArgb(0, 175, 130); } }
        }
    }
}

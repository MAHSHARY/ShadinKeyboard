using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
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

        public Action OnExitForUpdate { get; set; }

        private Panel pnlLogo;
        private Panel pnlIconBadge;
        private ComboBox cmbLayout;
        private Button btnNotes;
        private Button btnLayout;
        private Button btnMinimize;
        private Button btnClose;
        private ToolTip toolTip;

        public FloatingBarForm(KeyboardHook keyboardHook, LayoutEngine layoutEngine)
        {
            if (keyboardHook == null) throw new ArgumentNullException("keyboardHook");
            if (layoutEngine == null) throw new ArgumentNullException("layoutEngine");

            hook = keyboardHook;
            engine = layoutEngine;

            InitializeComponent();

            hook.ModeChanged += OnModeChanged;
            UpdateModeDisplay(engine.CurrentMode);
        }

        private void InitializeComponent()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.Size = new Size(344, 36);
            this.BackColor = Color.FromArgb(22, 34, 30); // Dark Slate Teal matching Bijoy 52 topbar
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

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            this.Location = new Point((wa.Width - this.Width) / 2, 8);

            toolTip = new ToolTip
            {
                AutoPopDelay = 5000,
                InitialDelay = 400,
                ReshowDelay = 200,
                ShowAlways = true
            };

            // 1. Logo Panel (ONLY "স্বাধীন" in Red, Hind Siliguri, NoClip)
            pnlLogo = new Panel
            {
                Location = new Point(4, 3),
                Size = new Size(74, 30),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            pnlLogo.Paint += OnPaintLogo;
            pnlLogo.Click += (s, e) => ShowAboutPopup();
            pnlLogo.MouseDown += OnDragMouseDown;
            toolTip.SetToolTip(pnlLogo, "স্বাধীন পরিচিতি (About Shadin) - ক্লিক করুন");

            // 2. Square Icon Badge ("স্বা")
            pnlIconBadge = new Panel
            {
                Location = new Point(80, 6),
                Size = new Size(24, 24),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            pnlIconBadge.Paint += OnPaintIconBadge;
            pnlIconBadge.Click += (s, e) => ShowAboutPopup();
            pnlIconBadge.MouseDown += OnDragMouseDown;
            toolTip.SetToolTip(pnlIconBadge, "স্বাধীন লোগো (Shadin Logo)");

            // 3. Dropdown ComboBox (Matching Image 1: White bg, black text, clean border)
            cmbLayout = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                BackColor = Color.White,
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.System,
                Location = new Point(108, 7),
                Width = 114,
                Cursor = Cursors.Hand
            };
            cmbLayout.Items.Add("English");
            cmbLayout.Items.Add("ইউনিকোড (Uni)");
            cmbLayout.Items.Add("ক্লাসিক (Classic)");
            cmbLayout.Items.Add("অভ্র (Avro)");
            cmbLayout.SelectedIndex = 1; // Default to Unicode
            cmbLayout.SelectedIndexChanged += (s, e) =>
            {
                var targetMode = (LayoutMode)cmbLayout.SelectedIndex;
                if (engine.CurrentMode != targetMode)
                {
                    hook.SwitchMode(targetMode);
                }
            };
            toolTip.SetToolTip(cmbLayout, "কীবোর্ড মোড পরিবর্তন করুন (Switch Mode)");

            // 4. NotePad / Converter Button (📝)
            btnNotes = new Button
            {
                Text = "📝",
                Font = new Font("Segoe UI Emoji", 9f),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(35, 52, 46),
                ForeColor = Color.White,
                Location = new Point(226, 6),
                Size = new Size(24, 24),
                Cursor = Cursors.Hand
            };
            btnNotes.FlatAppearance.BorderSize = 0;
            btnNotes.Click += (s, e) => ShowNoteManager(0);
            toolTip.SetToolTip(btnNotes, "বাংলা নোটপ্যাড ও কনভার্টার (NotePad & Converter)");

            // 5. Keyboard Layout Viewer Button (Custom painted mini keyboard icon)
            btnLayout = new Button
            {
                Location = new Point(254, 6),
                Size = new Size(24, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(35, 52, 46),
                ForeColor = Color.FromArgb(148, 226, 213),
                Cursor = Cursors.Hand
            };
            btnLayout.FlatAppearance.BorderSize = 0;
            btnLayout.Paint += OnPaintLayoutButton;
            btnLayout.Click += (s, e) => ShowKeyboardLayout(engine.CurrentMode == LayoutMode.AvroPhonetic ? 1 : 0);
            toolTip.SetToolTip(btnLayout, "বিজয় ও অভ্র কীবোর্ড লেআউট ছবি দেখুন (Keyboard Layout)");

            // 6. Green Circular Minimize Button with White Down Arrow (Matching Image 1)
            btnMinimize = new Button
            {
                Location = new Point(282, 6),
                Size = new Size(24, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            btnMinimize.FlatAppearance.BorderSize = 0;
            btnMinimize.FlatAppearance.MouseDownBackColor = Color.Transparent;
            btnMinimize.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btnMinimize.Paint += OnPaintMinimizeButton;
            btnMinimize.Click += (s, e) => this.Hide();
            toolTip.SetToolTip(btnMinimize, "টাস্কবার ট্রে-তে লুকান (Hide to Tray)");

            // 7. Red X Close Button (Matching Image 1)
            // Clicking close hides to tray/background, just like Bijoy 52!
            btnClose = new Button
            {
                Location = new Point(310, 6),
                Size = new Size(24, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.FlatAppearance.MouseDownBackColor = Color.Transparent;
            btnClose.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btnClose.Paint += OnPaintCloseButton;
            btnClose.Click += (s, e) => this.Hide();
            toolTip.SetToolTip(btnClose, "কীবোর্ড লুকান (Hide) - পুনরায় খুলতে ডেস্কটপ বা ট্রে আইকনে ক্লিক করুন");

            this.MouseDown += OnDragMouseDown;

            this.Controls.Add(pnlLogo);
            this.Controls.Add(pnlIconBadge);
            this.Controls.Add(cmbLayout);
            this.Controls.Add(btnNotes);
            this.Controls.Add(btnLayout);
            this.Controls.Add(btnMinimize);
            this.Controls.Add(btnClose);
        }

        private void OnPaintLogo(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            using (Font font = BengaliFontHelper.GetFont(13.5f, FontStyle.Bold))
            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoClip
            })
            {
                // Only "স্বাধীন" in Crimson Red - Hind Siliguri, unclipped
                RectangleF rect = new RectangleF(0, 0, pnlLogo.Width, pnlLogo.Height);
                using (SolidBrush redBrush = new SolidBrush(Color.FromArgb(235, 45, 45)))
                {
                    g.DrawString("স্বাধীন", font, redBrush, rect, sf);
                }
            }
        }

        private void OnPaintIconBadge(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            Rectangle rect = new Rectangle(1, 1, 21, 21);

            // Green Border
            using (Pen borderPen = new Pen(Color.FromArgb(46, 125, 50), 1.5f))
            {
                g.DrawRectangle(borderPen, rect);
            }

            // White / Ivory Background
            using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(250, 250, 252)))
            {
                g.FillRectangle(bgBrush, 2, 2, 20, 20);
            }

            // Red Key Accent / Triangle
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddPolygon(new PointF[] {
                    new PointF(12, 4),
                    new PointF(20, 18),
                    new PointF(4, 18)
                });
                using (SolidBrush redBrush = new SolidBrush(Color.FromArgb(211, 47, 47)))
                {
                    g.FillPath(redBrush, path);
                }
            }

            // Inner White Chevron
            using (Pen whitePen = new Pen(Color.White, 1.8f))
            {
                g.DrawLine(whitePen, 7, 16, 12, 7);
                g.DrawLine(whitePen, 12, 7, 17, 16);
            }
        }

        private void OnPaintLayoutButton(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Mini keyboard outline
            Rectangle kbRect = new Rectangle(3, 5, 18, 13);
            using (Pen borderPen = new Pen(Color.FromArgb(148, 226, 213), 1.4f))
            {
                g.DrawRectangle(borderPen, kbRect);
            }

            // Mini keycaps
            using (SolidBrush keyBrush = new SolidBrush(Color.FromArgb(230, 245, 240)))
            {
                // Top row keys
                for (int i = 0; i < 4; i++)
                {
                    g.FillRectangle(keyBrush, 5 + i * 4, 7, 2, 2);
                }
                // Middle row keys
                for (int i = 0; i < 4; i++)
                {
                    g.FillRectangle(keyBrush, 5 + i * 4, 11, 2, 2);
                }
                // Spacebar
                g.FillRectangle(keyBrush, 7, 15, 10, 2);
            }
        }

        private void OnPaintMinimizeButton(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int size = 20;
            int x = 2;
            int y = 2;

            // Green Gradient Circle
            Rectangle r = new Rectangle(x, y, size, size);
            using (LinearGradientBrush b = new LinearGradientBrush(r,
                Color.FromArgb(102, 187, 106),
                Color.FromArgb(46, 125, 50),
                90f))
            {
                g.FillEllipse(b, r);
            }

            // Subtle highlight
            using (Pen p = new Pen(Color.FromArgb(180, 255, 255, 255), 1f))
            {
                g.DrawEllipse(p, r);
            }

            // White Down Arrow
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
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Stylized Red X (Image 1 style)
            using (Pen pen = new Pen(Color.FromArgb(229, 57, 53), 2.5f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, 5, 5, 17, 18);
                g.DrawLine(pen, 17, 5, 5, 18);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            // 1px Border around toolbar
            using (Pen borderPen = new Pen(Color.FromArgb(40, 60, 52), 1f))
            {
                g.DrawRectangle(borderPen, 0, 0, this.Width - 1, this.Height - 1);
            }
        }

        private void OnDragMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                NativeInterop.ReleaseCapture();
                NativeInterop.SendMessage(this.Handle, NativeInterop.WM_NCLBUTTONDOWN, NativeInterop.HTCAPTION, 0);
            }
        }

        /// <summary>
        /// Called when the user clicks the shortcut or tray icon:
        /// Displays the Bijoy-style middle splash popup for ~1.8 seconds, then reveals the topbar.
        /// </summary>
        public void ActivateFromTrayOrShortcut()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(ActivateFromTrayOrShortcut));
                return;
            }

            var splash = new AboutPopupForm();
            splash.ShowAsSplash(1800, () =>
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                this.Location = new Point((wa.Width - this.Width) / 2, 8);
                this.Show();
                this.BringToFront();
                this.Activate();
            });
        }

        public void ShowAboutPopup()
        {
            if (aboutPopupForm == null || aboutPopupForm.IsDisposed)
            {
                aboutPopupForm = new AboutPopupForm();
                // Position popup nicely right below the floating bar
                aboutPopupForm.StartPosition = FormStartPosition.Manual;
                int px = this.Left + (this.Width - aboutPopupForm.Width) / 2;
                int py = this.Bottom + 6;
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                if (px < wa.Left) px = wa.Left + 10;
                if (px + aboutPopupForm.Width > wa.Right) px = wa.Right - aboutPopupForm.Width - 10;
                if (py + aboutPopupForm.Height > wa.Bottom) py = this.Top - aboutPopupForm.Height - 6;
                aboutPopupForm.Location = new Point(px, py);
            }
            aboutPopupForm.Show();
            aboutPopupForm.BringToFront();
            aboutPopupForm.Focus();
        }

        private void OnModeChanged(LayoutMode mode)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(() => UpdateModeDisplay(mode)));
            }
            else
            {
                UpdateModeDisplay(mode);
            }
        }

        private void UpdateModeDisplay(LayoutMode mode)
        {
            int idx = (int)mode;
            if (cmbLayout.SelectedIndex != idx)
            {
                cmbLayout.SelectedIndex = idx;
            }
        }

        public void ShowNoteManager(int tabIndex)
        {
            if (noteManagerForm == null || noteManagerForm.IsDisposed)
            {
                noteManagerForm = new NoteManagerForm();
            }
            noteManagerForm.SelectTab(tabIndex);
            noteManagerForm.Show();
            noteManagerForm.BringToFront();
            noteManagerForm.Focus();
        }

        public void ShowKeyboardLayout(int tabIndex)
        {
            if (layoutForm == null || layoutForm.IsDisposed)
            {
                layoutForm = new KeyboardLayoutForm();
            }
            layoutForm.SelectTab(tabIndex);
            layoutForm.Show();
            layoutForm.BringToFront();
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
            updaterForm.Focus();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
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
            if ((uint)m.Msg == NativeInterop.WM_SHADIN_ACTIVATE)
            {
                ActivateFromTrayOrShortcut();
                return;
            }

            if (m.Msg == NativeInterop.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == 1 || id == 4) // Ctrl+Alt+B or Ctrl+Alt+Space: Cycle English -> Unicode -> Classic -> Avro -> English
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
                else if (id == 2) // Ctrl+Alt+V: Toggle Classic / English
                {
                    if (engine.CurrentMode == LayoutMode.BijoyClassic)
                        hook.SwitchMode(LayoutMode.English);
                    else
                        hook.SwitchMode(LayoutMode.BijoyClassic);
                }
                else if (id == 3) // Ctrl+Alt+E: English
                {
                    hook.SwitchMode(LayoutMode.English);
                }
                else if (id == 5) // Ctrl+Alt+A: Toggle Avro / English
                {
                    if (engine.CurrentMode == LayoutMode.AvroPhonetic)
                        hook.SwitchMode(LayoutMode.English);
                    else
                        hook.SwitchMode(LayoutMode.AvroPhonetic);
                }
            }
            base.WndProc(ref m);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // Drop shadow
                return cp;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace ShadinKeyboard
{
    public class NoteManagerForm : Form
    {
        private Panel pnlHeader;
        private Button btnTabNotes;
        private Button btnTabConverter;
        private Panel pnlBody;
        private Panel pnlNotesPage;
        private Panel pnlConverterPage;
        private int activeTabIndex = 0;

        private ListBox lstNotes;
        private TextBox txtSearch;
        private TextBox txtTitle;
        private TextBox txtContent;
        private Button btnNewNote;
        private Button btnSaveNote;
        private Button btnDeleteNote;
        private Button btnExportNote;
        private Button btnCopyNote;
        private Label lblStats;

        private List<NoteItem> notesList = new List<NoteItem>();
        private NoteItem currentNote;

        private TextBox txtConvInput;
        private TextBox txtConvOutput;
        private Button btnToUnicode;
        private Button btnToClassic;
        private Button btnCopyOutput;
        private Button btnSendToNote;
        private Button btnClearConv;

        public NoteManagerForm()
        {
            InitializeComponent();
            LoadNotesData();
            SelectTab(0);
        }

        public void SelectTab(int index)
        {
            activeTabIndex = (index == 1) ? 1 : 0;
            if (pnlNotesPage != null && pnlConverterPage != null)
            {
                pnlNotesPage.Visible = (activeTabIndex == 0);
                pnlConverterPage.Visible = (activeTabIndex == 1);
            }
            UpdateTabButtons();
        }

        private void UpdateTabButtons()
        {
            if (btnTabNotes == null || btnTabConverter == null) return;
            bool isNotes = (activeTabIndex == 0);

            btnTabNotes.BackColor = isNotes ? Color.FromArgb(0, 155, 115) : Color.FromArgb(30, 38, 54);
            btnTabNotes.ForeColor = isNotes ? Color.White : Color.FromArgb(180, 196, 220);

            btnTabConverter.BackColor = !isNotes ? Color.FromArgb(14, 130, 195) : Color.FromArgb(30, 38, 54);
            btnTabConverter.ForeColor = !isNotes ? Color.White : Color.FromArgb(180, 196, 220);
        }

        private void InitializeComponent()
        {
            this.Text = "স্বাধীন নোটপ্যাড ও কনভার্টার — Shadin Keyboard";
            this.Size = new Size(920, 600);
            this.MinimumSize = new Size(760, 490);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(24, 30, 44);
            this.ForeColor = Color.White;
            this.Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Regular);
            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.S && activeTabIndex == 0)
                {
                    e.SuppressKeyPress = true;
                    SaveCurrentNote();
                }
            };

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

            // 1. Sleek Top Studio Header
            pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Color.FromArgb(17, 22, 34),
                Padding = new Padding(14, 10, 14, 10)
            };

            var pnlLogoBadge = new Panel
            {
                Location = new Point(14, 10),
                Size = new Size(32, 32),
                BackColor = Color.Transparent
            };
            pnlLogoBadge.Paint += OnPaintMiniBadge;

            var lblBrand = new Label
            {
                Text = "স্বাধীন নোটপ্যাড ও কনভার্টার",
                Font = BengaliFontHelper.GetFont(12.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(240, 248, 255),
                Location = new Point(54, 11),
                AutoSize = true
            };

            btnTabConverter = new Button
            {
                Text = "রূপান্তরকারী (Converter)",
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Dock = DockStyle.Right,
                Width = 178,
                Cursor = Cursors.Hand
            };
            btnTabConverter.FlatAppearance.BorderSize = 0;
            btnTabConverter.Click += (s, e) => SelectTab(1);

            var pnlTabSpacer = new Panel
            {
                Dock = DockStyle.Right,
                Width = 8,
                BackColor = Color.Transparent
            };

            btnTabNotes = new Button
            {
                Text = "নোটপ্যাড (NotePad)",
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Dock = DockStyle.Right,
                Width = 158,
                Cursor = Cursors.Hand
            };
            btnTabNotes.FlatAppearance.BorderSize = 0;
            btnTabNotes.Click += (s, e) => SelectTab(0);

            pnlHeader.Controls.Add(pnlLogoBadge);
            pnlHeader.Controls.Add(lblBrand);
            pnlHeader.Controls.Add(btnTabNotes);
            pnlHeader.Controls.Add(pnlTabSpacer);
            pnlHeader.Controls.Add(btnTabConverter);

            // 2. Main Body Container
            pnlBody = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(24, 30, 44)
            };

            pnlNotesPage = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(24, 30, 44)
            };
            InitNotesTab();

            pnlConverterPage = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(24, 30, 44)
            };
            InitConverterTab();

            pnlBody.Controls.Add(pnlNotesPage);
            pnlBody.Controls.Add(pnlConverterPage);

            this.Controls.Add(pnlBody);
            this.Controls.Add(pnlHeader);
        }

        private void OnPaintMiniBadge(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            RectangleF r = new RectangleF(1, 1, 29, 29);
            using (GraphicsPath p = new GraphicsPath())
            {
                float d = 14f;
                p.AddArc(r.X, r.Y, d, d, 180, 90);
                p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                p.CloseFigure();

                using (LinearGradientBrush b = new LinearGradientBrush(r,
                    Color.FromArgb(13, 71, 161),
                    Color.FromArgb(0, 175, 145),
                    45f))
                using (Pen gold = new Pen(Color.FromArgb(255, 215, 0), 1.4f))
                {
                    g.FillPath(b, p);
                    g.DrawPath(gold, p);
                }
            }

            using (Font f = BengaliFontHelper.GetFont(11f, FontStyle.Bold))
            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoClip
            })
            {
                g.DrawString("স্বা", f, Brushes.White, new RectangleF(r.X, r.Y + 2f, r.Width, r.Height), sf);
            }
        }

        private void InitNotesTab()
        {
            // Sidebar
            var pnlSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 264,
                BackColor = Color.FromArgb(19, 24, 36),
                Padding = new Padding(12)
            };

            var pnlSearchWrap = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.FromArgb(30, 38, 56),
                Padding = new Padding(8, 6, 8, 6)
            };

            txtSearch = new TextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 38, 56),
                ForeColor = Color.FromArgb(165, 182, 210),
                BorderStyle = BorderStyle.None,
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Regular),
                Text = "নোট খুঁজুন..."
            };
            txtSearch.GotFocus += (s, e) =>
            {
                if (txtSearch.Text == "নোট খুঁজুন...")
                {
                    txtSearch.Text = "";
                    txtSearch.ForeColor = Color.White;
                }
            };
            txtSearch.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtSearch.Text))
                {
                    txtSearch.Text = "নোট খুঁজুন...";
                    txtSearch.ForeColor = Color.FromArgb(165, 182, 210);
                }
            };
            txtSearch.TextChanged += (s, e) => FilterNotesList();
            pnlSearchWrap.Controls.Add(txtSearch);

            var pnlSideSpacer = new Panel
            {
                Dock = DockStyle.Top,
                Height = 10,
                BackColor = Color.Transparent
            };

            var pnlSideButtons = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 42,
                Padding = new Padding(0, 8, 0, 0)
            };

            btnNewNote = CreateStyledButton("+ নতুন নোট", Color.FromArgb(0, 155, 115), Color.White);
            btnNewNote.Dock = DockStyle.Left;
            btnNewNote.Width = 122;
            btnNewNote.Click += (s, e) => CreateNewNote();

            btnDeleteNote = CreateStyledButton("মুছুন", Color.FromArgb(190, 62, 82), Color.White);
            btnDeleteNote.Dock = DockStyle.Right;
            btnDeleteNote.Width = 108;
            btnDeleteNote.Click += (s, e) => DeleteCurrentNote();

            pnlSideButtons.Controls.Add(btnNewNote);
            pnlSideButtons.Controls.Add(btnDeleteNote);

            lstNotes = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(19, 24, 36),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 56,
                IntegralHeight = false
            };
            lstNotes.DrawItem += OnDrawNoteCard;
            lstNotes.SelectedIndexChanged += (s, e) => OnNoteSelected();

            pnlSidebar.Controls.Add(lstNotes);
            pnlSidebar.Controls.Add(pnlSideButtons);
            pnlSidebar.Controls.Add(pnlSideSpacer);
            pnlSidebar.Controls.Add(pnlSearchWrap);

            // Right Editor Area
            var pnlEditor = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(24, 30, 44),
                Padding = new Padding(16, 14, 16, 12)
            };

            var pnlTopBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 42,
                Padding = new Padding(0, 0, 0, 6)
            };

            var pnlTitleBoxWrap = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(32, 40, 58),
                Padding = new Padding(10, 6, 10, 4)
            };

            txtTitle = new TextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(32, 40, 58),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = BengaliFontHelper.GetFont(12f, FontStyle.Bold)
            };
            pnlTitleBoxWrap.Controls.Add(txtTitle);

            btnSaveNote = CreateStyledButton("সংরক্ষণ (Ctrl+S)", Color.FromArgb(46, 185, 130), Color.White);
            btnSaveNote.Dock = DockStyle.Right;
            btnSaveNote.Width = 132;
            btnSaveNote.Click += (s, e) => SaveCurrentNote();

            var sp1 = new Panel { Dock = DockStyle.Right, Width = 6, BackColor = Color.Transparent };

            btnCopyNote = CreateStyledButton("কপি", Color.FromArgb(46, 62, 90), Color.White);
            btnCopyNote.Dock = DockStyle.Right;
            btnCopyNote.Width = 68;
            btnCopyNote.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(txtContent.Text))
                {
                    Clipboard.SetText(txtContent.Text);
                    lblStats.Text = "ক্লিপবোর্ডে কপি হয়েছে!   |   " + GetStatsText();
                }
            };

            var sp2 = new Panel { Dock = DockStyle.Right, Width = 6, BackColor = Color.Transparent };

            btnExportNote = CreateStyledButton("এক্সপোর্ট (.txt)", Color.FromArgb(40, 120, 175), Color.White);
            btnExportNote.Dock = DockStyle.Right;
            btnExportNote.Width = 112;
            btnExportNote.Click += (s, e) => ExportCurrentNote();

            var sp3 = new Panel { Dock = DockStyle.Right, Width = 10, BackColor = Color.Transparent };

            pnlTopBar.Controls.Add(pnlTitleBoxWrap);
            pnlTopBar.Controls.Add(sp3);
            pnlTopBar.Controls.Add(btnCopyNote);
            pnlTopBar.Controls.Add(sp2);
            pnlTopBar.Controls.Add(btnExportNote);
            pnlTopBar.Controls.Add(sp1);
            pnlTopBar.Controls.Add(btnSaveNote);

            // Quick Bengali Symbols Strip
            var pnlSymbols = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.FromArgb(30, 38, 56),
                Padding = new Padding(6, 5, 6, 5),
                WrapContents = false,
                AutoScroll = true
            };

            var lblSymTitle = new Label
            {
                Text = "চিহ্ন:",
                Font = BengaliFontHelper.GetFont(9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(148, 226, 213),
                AutoSize = true,
                Padding = new Padding(2, 4, 6, 0)
            };
            pnlSymbols.Controls.Add(lblSymTitle);

            string[] quickSymbols = new string[] { "৳", "।", "ঁ", "ং", "ঃ", "ৎ", "ক্ষ", "জ্ঞ", "—", "‘", "’", "“", "”" };
            foreach (string sym in quickSymbols)
            {
                string sCopy = sym;
                var btnSym = new Button
                {
                    Text = sCopy,
                    Size = new Size(32, 24),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(44, 54, 78),
                    ForeColor = Color.FromArgb(235, 245, 255),
                    Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Bold),
                    Margin = new Padding(2, 0, 2, 0),
                    Cursor = Cursors.Hand
                };
                btnSym.FlatAppearance.BorderSize = 0;
                btnSym.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 150, 115);
                btnSym.Click += (s, e) =>
                {
                    int pos = txtContent.SelectionStart;
                    txtContent.Text = txtContent.Text.Insert(pos, sCopy);
                    txtContent.SelectionStart = pos + sCopy.Length;
                    txtContent.Focus();
                };
                pnlSymbols.Controls.Add(btnSym);
            }

            var pnlSymSpacer = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent };

            lblStats = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 26,
                ForeColor = Color.FromArgb(148, 226, 213),
                Font = BengaliFontHelper.GetFont(9f, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleRight,
                Text = "শব্দ: 0  |  বর্ণ: 0"
            };

            var pnlContentCard = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(28, 35, 52),
                Padding = new Padding(12)
            };

            txtContent = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(28, 35, 52),
                ForeColor = Color.FromArgb(228, 236, 248),
                BorderStyle = BorderStyle.None,
                Font = BengaliFontHelper.GetFont(11.5f, FontStyle.Regular)
            };
            txtContent.TextChanged += (s, e) => UpdateTextStats();
            pnlContentCard.Controls.Add(txtContent);

            pnlEditor.Controls.Add(pnlContentCard);
            pnlEditor.Controls.Add(lblStats);
            pnlEditor.Controls.Add(pnlSymSpacer);
            pnlEditor.Controls.Add(pnlSymbols);
            pnlEditor.Controls.Add(pnlTopBar);

            pnlNotesPage.Controls.Add(pnlEditor);
            pnlNotesPage.Controls.Add(pnlSidebar);
        }

        private void OnDrawNoteCard(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstNotes.Items.Count) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            // Clear row background
            using (SolidBrush bgClear = new SolidBrush(Color.FromArgb(19, 24, 36)))
            {
                g.FillRectangle(bgClear, e.Bounds);
            }

            NoteItem note = lstNotes.Items[e.Index] as NoteItem;
            if (note == null) return;

            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            RectangleF cardRect = new RectangleF(e.Bounds.X + 2, e.Bounds.Y + 3, e.Bounds.Width - 6, e.Bounds.Height - 6);

            Color cardBg = isSelected ? Color.FromArgb(34, 48, 70) : Color.FromArgb(26, 33, 50);
            Color cardBorder = isSelected ? Color.FromArgb(0, 175, 130) : Color.FromArgb(40, 50, 72);

            using (GraphicsPath cardPath = GetRoundedRect(cardRect, 7f))
            using (SolidBrush cardBrush = new SolidBrush(cardBg))
            using (Pen borderPen = new Pen(cardBorder, isSelected ? 1.4f : 1f))
            {
                g.FillPath(cardBrush, cardPath);
                g.DrawPath(borderPen, cardPath);
            }

            // Left accent indicator when selected
            if (isSelected)
            {
                using (SolidBrush bar = new SolidBrush(Color.FromArgb(0, 200, 145)))
                {
                    g.FillRectangle(bar, cardRect.X + 2, cardRect.Y + 8, 3.5f, cardRect.Height - 16);
                }
            }

            string title = string.IsNullOrWhiteSpace(note.Title) ? "শিরোনামহীন নোট" : note.Title;
            string preview = string.IsNullOrWhiteSpace(note.Content)
                ? "খালি নোট..."
                : note.Content.Replace("\r", " ").Replace("\n", " ").Trim();
            if (preview.Length > 34) preview = preview.Substring(0, 34) + "...";

            using (StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Near,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip
            })
            {
                using (Font fTitle = BengaliFontHelper.GetFont(10f, FontStyle.Bold))
                using (SolidBrush bTitle = new SolidBrush(isSelected ? Color.White : Color.FromArgb(215, 228, 245)))
                {
                    g.DrawString(title, fTitle, bTitle, new RectangleF(cardRect.X + 10, cardRect.Y + 4, cardRect.Width - 16, 22), sf);
                }

                using (Font fPrev = BengaliFontHelper.GetFont(8.5f, FontStyle.Regular))
                using (SolidBrush bPrev = new SolidBrush(Color.FromArgb(145, 165, 195)))
                {
                    g.DrawString(preview, fPrev, bPrev, new RectangleF(cardRect.X + 10, cardRect.Y + 26, cardRect.Width - 16, 18), sf);
                }
            }
        }

        private void InitConverterTab()
        {
            var pnlContainer = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18),
                BackColor = Color.FromArgb(24, 30, 44)
            };

            var lblIn = new Label
            {
                Text = "মূল টেক্সট (এখানে বিজয় ক্লাসিক বা ইউনিকোড লেখা পেস্ট করুন):",
                Dock = DockStyle.Top,
                Height = 26,
                ForeColor = Color.FromArgb(148, 226, 213),
                Font = BengaliFontHelper.GetFont(10f, FontStyle.Bold)
            };

            var pnlInCard = new Panel
            {
                Dock = DockStyle.Top,
                Height = 156,
                BackColor = Color.FromArgb(30, 38, 56),
                Padding = new Padding(10)
            };
            txtConvInput = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(30, 38, 56),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = BengaliFontHelper.GetFont(11f, FontStyle.Regular)
            };
            pnlInCard.Controls.Add(txtConvInput);

            var pnlButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 50,
                Padding = new Padding(0, 9, 0, 9)
            };

            btnToUnicode = CreateStyledButton("বিজয় ক্লাসিক ➔ ইউনিকোড", Color.FromArgb(0, 155, 115), Color.White);
            btnToUnicode.Size = new Size(220, 32);
            btnToUnicode.Click += (s, e) => ConvertText(true);

            btnToClassic = CreateStyledButton("ইউনিকোড ➔ বিজয় ক্লাসিক", Color.FromArgb(25, 120, 190), Color.White);
            btnToClassic.Size = new Size(220, 32);
            btnToClassic.Click += (s, e) => ConvertText(false);

            btnClearConv = CreateStyledButton("পরিষ্কার করুন", Color.FromArgb(62, 74, 98), Color.White);
            btnClearConv.Size = new Size(120, 32);
            btnClearConv.Click += (s, e) => { txtConvInput.Clear(); txtConvOutput.Clear(); };

            pnlButtons.Controls.Add(btnToUnicode);
            pnlButtons.Controls.Add(btnToClassic);
            pnlButtons.Controls.Add(btnClearConv);

            var lblOut = new Label
            {
                Text = "রূপান্তরিত টেক্সট (Converted Output):",
                Dock = DockStyle.Top,
                Height = 26,
                ForeColor = Color.FromArgb(255, 215, 0),
                Font = BengaliFontHelper.GetFont(10f, FontStyle.Bold)
            };

            var pnlBottomActions = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 44,
                Padding = new Padding(0, 10, 0, 0)
            };

            btnCopyOutput = CreateStyledButton("ফলাফল কপি করুন", Color.FromArgb(46, 185, 130), Color.White);
            btnCopyOutput.Dock = DockStyle.Left;
            btnCopyOutput.Width = 170;
            btnCopyOutput.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(txtConvOutput.Text))
                {
                    Clipboard.SetText(txtConvOutput.Text);
                    MessageBox.Show("কপিকৃত হয়েছে! (Copied to clipboard)", "স্বাধীন কীবোর্ড", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };

            var spB = new Panel { Dock = DockStyle.Left, Width = 10, BackColor = Color.Transparent };

            btnSendToNote = CreateStyledButton("নোটপ্যাডে পাঠান", Color.FromArgb(95, 110, 195), Color.White);
            btnSendToNote.Dock = DockStyle.Left;
            btnSendToNote.Width = 175;
            btnSendToNote.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(txtConvOutput.Text))
                {
                    var newNote = new NoteItem
                    {
                        Title = "রূপান্তরিত নোট",
                        Content = txtConvOutput.Text
                    };
                    NoteStorage.SaveNote(newNote);
                    LoadNotesData();
                    SelectTab(0);
                }
            };

            pnlBottomActions.Controls.Add(btnSendToNote);
            pnlBottomActions.Controls.Add(spB);
            pnlBottomActions.Controls.Add(btnCopyOutput);

            var pnlOutCard = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 38, 56),
                Padding = new Padding(10)
            };
            txtConvOutput = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(30, 38, 56),
                ForeColor = Color.FromArgb(228, 236, 248),
                BorderStyle = BorderStyle.None,
                Font = BengaliFontHelper.GetFont(11.5f, FontStyle.Regular)
            };
            pnlOutCard.Controls.Add(txtConvOutput);

            pnlContainer.Controls.Add(pnlOutCard);
            pnlContainer.Controls.Add(pnlBottomActions);
            pnlContainer.Controls.Add(lblOut);
            pnlContainer.Controls.Add(pnlButtons);
            pnlContainer.Controls.Add(pnlInCard);
            pnlContainer.Controls.Add(lblIn);

            pnlConverterPage.Controls.Add(pnlContainer);
        }

        private Button CreateStyledButton(string text, Color bg, Color fg)
        {
            var btn = new Button
            {
                Text = text,
                Font = BengaliFontHelper.GetFont(9f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = fg,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 8, 0)
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void LoadNotesData()
        {
            notesList = NoteStorage.LoadAllNotes();
            FilterNotesList();
            if (notesList.Count > 0)
            {
                lstNotes.SelectedIndex = 0;
            }
        }

        private void FilterNotesList()
        {
            lstNotes.Items.Clear();
            string q = txtSearch.Text;
            if (q == "নোট খুঁজুন..." || q == "Search notes...") q = "";

            foreach (var note in notesList)
            {
                if (string.IsNullOrWhiteSpace(q) ||
                    note.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    note.Content.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    lstNotes.Items.Add(note);
                }
            }
        }

        private void OnNoteSelected()
        {
            NoteItem note = lstNotes.SelectedItem as NoteItem;
            if (note != null)
            {
                currentNote = note;
                txtTitle.Text = note.Title;
                txtContent.Text = note.Content;
                txtContent.SelectionStart = 0;
                txtContent.SelectionLength = 0;
                UpdateTextStats();
            }
        }

        private void CreateNewNote()
        {
            var note = new NoteItem();
            NoteStorage.SaveNote(note);
            notesList.Insert(0, note);
            FilterNotesList();
            lstNotes.SelectedItem = note;
            txtTitle.Focus();
        }

        private void SaveCurrentNote()
        {
            if (currentNote == null)
            {
                currentNote = new NoteItem();
                notesList.Insert(0, currentNote);
            }

            currentNote.Title = txtTitle.Text;
            currentNote.Content = txtContent.Text;
            NoteStorage.SaveNote(currentNote);

            FilterNotesList();
            lstNotes.SelectedItem = currentNote;

            lblStats.Text = "সংরক্ষিত হয়েছে!   |   " + GetStatsText();
        }

        private void DeleteCurrentNote()
        {
            if (currentNote != null)
            {
                string msg = "আপনি কি নিশ্চিত এই নোটটি মুছতে চান?\n\"" + currentNote.Title + "\"";
                var dr = MessageBox.Show(msg, "নিশ্চিতকরণ", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (dr == DialogResult.Yes)
                {
                    NoteStorage.DeleteNote(currentNote.Id);
                    notesList.Remove(currentNote);
                    currentNote = null;
                    txtTitle.Clear();
                    txtContent.Clear();
                    FilterNotesList();
                    if (lstNotes.Items.Count > 0)
                        lstNotes.SelectedIndex = 0;
                }
            }
        }

        private void ExportCurrentNote()
        {
            if (currentNote == null) return;

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "Text Files (*.txt)|*.txt|All Files (*.*)|*.*";
                string safeTitle = string.IsNullOrWhiteSpace(currentNote.Title) ? "ShadinNote" : currentNote.Title;
                foreach (char bad in Path.GetInvalidFileNameChars())
                {
                    safeTitle = safeTitle.Replace(bad, '_');
                }
                sfd.FileName = safeTitle + ".txt";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    File.WriteAllText(sfd.FileName, currentNote.Title + "\r\n\r\n" + currentNote.Content, System.Text.Encoding.UTF8);
                    MessageBox.Show("নোট এক্সপোর্ট সম্পন্ন হয়েছে!", "স্বাধীন কীবোর্ড", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private string GetStatsText()
        {
            string text = txtContent.Text;
            int charCount = text.Length;
            int wordCount = string.IsNullOrWhiteSpace(text) ? 0 : text.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
            return "শব্দ: " + wordCount + "  |  বর্ণ: " + charCount;
        }

        private void UpdateTextStats()
        {
            lblStats.Text = GetStatsText();
        }

        private void ConvertText(bool toUnicode)
        {
            string input = txtConvInput.Text;
            if (string.IsNullOrEmpty(input))
            {
                txtConvOutput.Text = string.Empty;
                return;
            }

            if (toUnicode)
                txtConvOutput.Text = BanglaConverter.AnsiToUnicode(input);
            else
                txtConvOutput.Text = BanglaConverter.UnicodeToAnsi(input);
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

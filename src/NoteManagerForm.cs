using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ShadinKeyboard
{
    public class NoteManagerForm : Form
    {
        private TabControl tabControl;
        private TabPage tabNotes;
        private TabPage tabConverter;

        private ListBox lstNotes;
        private TextBox txtSearch;
        private TextBox txtTitle;
        private TextBox txtContent;
        private Button btnNewNote;
        private Button btnSaveNote;
        private Button btnDeleteNote;
        private Button btnExportNote;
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
        }

        public void SelectTab(int index)
        {
            if (index >= 0 && index < tabControl.TabPages.Count)
            {
                tabControl.SelectedIndex = index;
            }
        }

        private void InitializeComponent()
        {
            this.Text = "স্বাধীন কীবোর্ড - নোট ম্যানেজার ও কনভার্টার (Shadin Keyboard)";
            this.Size = new Size(860, 560);
            this.MinimumSize = new Size(720, 450);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(30, 30, 46);
            this.ForeColor = Color.White;
            this.Font = new Font("Segoe UI", 9.5f);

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

            tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular)
            };

            tabNotes = new TabPage("📝 নোটপ্যাড (NotePad)")
            {
                BackColor = Color.FromArgb(30, 30, 46)
            };
            InitNotesTab();
            tabControl.TabPages.Add(tabNotes);

            tabConverter = new TabPage("🔄 রূপান্তরকারী (Converter)")
            {
                BackColor = Color.FromArgb(30, 30, 46)
            };
            InitConverterTab();
            tabControl.TabPages.Add(tabConverter);

            this.Controls.Add(tabControl);
        }

        private void InitNotesTab()
        {
            var pnlSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 240,
                BackColor = Color.FromArgb(24, 24, 37),
                Padding = new Padding(10)
            };

            txtSearch = new TextBox
            {
                Dock = DockStyle.Top,
                BackColor = Color.FromArgb(49, 50, 68),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9f)
            };
            txtSearch.Text = "Search notes...";
            txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "Search notes...") txtSearch.Text = ""; };
            txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) txtSearch.Text = "Search notes..."; };
            txtSearch.TextChanged += (s, e) => FilterNotesList();

            var pnlSideButtons = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                Padding = new Padding(0, 4, 0, 0)
            };

            btnNewNote = CreateStyledButton("+ নতুন নোট", Color.FromArgb(137, 180, 250), Color.FromArgb(30, 30, 46));
            btnNewNote.Dock = DockStyle.Left;
            btnNewNote.Width = 105;
            btnNewNote.Click += (s, e) => CreateNewNote();

            btnDeleteNote = CreateStyledButton("🗑 মুছুন", Color.FromArgb(243, 139, 168), Color.FromArgb(30, 30, 46));
            btnDeleteNote.Dock = DockStyle.Right;
            btnDeleteNote.Width = 105;
            btnDeleteNote.Click += (s, e) => DeleteCurrentNote();

            pnlSideButtons.Controls.Add(btnNewNote);
            pnlSideButtons.Controls.Add(btnDeleteNote);

            lstNotes = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 30, 46),
                ForeColor = Color.FromArgb(205, 214, 244),
                BorderStyle = BorderStyle.None,
                Font = BengaliFontHelper.GetFont(10.5f, FontStyle.Regular),
                ItemHeight = 26
            };
            lstNotes.SelectedIndexChanged += (s, e) => OnNoteSelected();

            pnlSidebar.Controls.Add(lstNotes);
            pnlSidebar.Controls.Add(pnlSideButtons);
            pnlSidebar.Controls.Add(txtSearch);

            var pnlEditor = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12)
            };

            var pnlTopBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 40
            };

            txtTitle = new TextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(49, 50, 68),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = BengaliFontHelper.GetFont(12f, FontStyle.Bold)
            };

            btnSaveNote = CreateStyledButton("💾 সংরক্ষণ (Save)", Color.FromArgb(166, 227, 161), Color.FromArgb(30, 30, 46));
            btnSaveNote.Dock = DockStyle.Right;
            btnSaveNote.Width = 140;
            btnSaveNote.Click += (s, e) => SaveCurrentNote();

            btnExportNote = CreateStyledButton("📤 এক্সপোর্ট (.txt)", Color.FromArgb(148, 226, 213), Color.FromArgb(30, 30, 46));
            btnExportNote.Dock = DockStyle.Right;
            btnExportNote.Width = 130;
            btnExportNote.Click += (s, e) => ExportCurrentNote();

            pnlTopBar.Controls.Add(txtTitle);
            pnlTopBar.Controls.Add(btnExportNote);
            pnlTopBar.Controls.Add(btnSaveNote);

            lblStats = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 25,
                ForeColor = Color.FromArgb(166, 173, 200),
                Font = new Font("Segoe UI", 8.5f),
                Text = "শব্দ: ০ | বর্ণ: ০"
            };

            txtContent = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(30, 30, 46),
                ForeColor = Color.FromArgb(205, 214, 244),
                BorderStyle = BorderStyle.FixedSingle,
                Font = BengaliFontHelper.GetFont(11.5f, FontStyle.Regular)
            };
            txtContent.TextChanged += (s, e) => UpdateTextStats();

            // Quick Bengali Symbols & Conjuncts Insertion Strip
            var pnlSymbols = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 32,
                BackColor = Color.FromArgb(38, 40, 58),
                Padding = new Padding(2, 3, 2, 3),
                WrapContents = false,
                AutoScroll = true
            };
            string[] quickSymbols = new string[] { "৳", "।", "ঁ", "ং", "ঃ", "ৎ", "ক্ষ", "জ্ঞ", "—", "‘", "’", "“", "”" };
            foreach (string sym in quickSymbols)
            {
                string sCopy = sym;
                var btnSym = new Button
                {
                    Text = sCopy,
                    Size = new Size(30, 24),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(52, 56, 78),
                    ForeColor = Color.FromArgb(230, 240, 255),
                    Font = BengaliFontHelper.GetFont(10f, FontStyle.Bold),
                    Margin = new Padding(2, 0, 2, 0),
                    Cursor = Cursors.Hand
                };
                btnSym.FlatAppearance.BorderSize = 0;
                btnSym.Click += (s, e) =>
                {
                    int pos = txtContent.SelectionStart;
                    txtContent.Text = txtContent.Text.Insert(pos, sCopy);
                    txtContent.SelectionStart = pos + sCopy.Length;
                    txtContent.Focus();
                };
                pnlSymbols.Controls.Add(btnSym);
            }

            pnlEditor.Controls.Add(txtContent);
            pnlEditor.Controls.Add(lblStats);
            pnlEditor.Controls.Add(pnlSymbols);
            pnlEditor.Controls.Add(pnlTopBar);

            tabNotes.Controls.Add(pnlEditor);
            tabNotes.Controls.Add(pnlSidebar);
        }

        private void InitConverterTab()
        {
            var pnlContainer = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(15)
            };

            var lblIn = new Label
            {
                Text = "মূল টেক্সট (Source Text - Paste SutonnyMJ ANSI or Unicode):",
                Dock = DockStyle.Top,
                Height = 24,
                ForeColor = Color.FromArgb(137, 180, 250),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };

            txtConvInput = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 150,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(49, 50, 68),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10.5f)
            };

            var pnlButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                Padding = new Padding(0, 8, 0, 8),
                AutoSize = false
            };

            btnToUnicode = CreateStyledButton("➡️ বিজয় ক্লাসিক থেকে ইউনিকোড (Classic -> Unicode)", Color.FromArgb(137, 180, 250), Color.FromArgb(30, 30, 46));
            btnToUnicode.Size = new Size(330, 32);
            btnToUnicode.Click += (s, e) => ConvertText(true);

            btnToClassic = CreateStyledButton("⬅️ ইউনিকোড থেকে বিজয় ক্লাসিক (Unicode -> Classic)", Color.FromArgb(250, 179, 135), Color.FromArgb(30, 30, 46));
            btnToClassic.Size = new Size(330, 32);
            btnToClassic.Click += (s, e) => ConvertText(false);

            btnClearConv = CreateStyledButton("🧹 পরিষ্কার", Color.FromArgb(108, 112, 134), Color.White);
            btnClearConv.Size = new Size(80, 32);
            btnClearConv.Click += (s, e) => { txtConvInput.Clear(); txtConvOutput.Clear(); };

            pnlButtons.Controls.Add(btnToUnicode);
            pnlButtons.Controls.Add(btnToClassic);
            pnlButtons.Controls.Add(btnClearConv);

            var lblOut = new Label
            {
                Text = "রূপান্তরিত টেক্সট (Converted Output):",
                Dock = DockStyle.Top,
                Height = 24,
                ForeColor = Color.FromArgb(166, 227, 161),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };

            var pnlBottomActions = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 40,
                Padding = new Padding(0, 6, 0, 0)
            };

            btnCopyOutput = CreateStyledButton("📋 ফলাফল কপি করুন (Copy)", Color.FromArgb(166, 227, 161), Color.FromArgb(30, 30, 46));
            btnCopyOutput.Dock = DockStyle.Left;
            btnCopyOutput.Width = 200;
            btnCopyOutput.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(txtConvOutput.Text))
                {
                    Clipboard.SetText(txtConvOutput.Text);
                    MessageBox.Show("কপিকৃত হয়েছে! (Copied to clipboard)", "স্বাধীন কীবোর্ড", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };

            btnSendToNote = CreateStyledButton("📥 নোটপ্যাডে পাঠান (Send to Note)", Color.FromArgb(203, 166, 247), Color.FromArgb(30, 30, 46));
            btnSendToNote.Dock = DockStyle.Left;
            btnSendToNote.Width = 220;
            btnSendToNote.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(txtConvOutput.Text))
                {
                    var newNote = new NoteItem
                    {
                        Title = "রূপান্তরিত টেক্সট (Converted Note)",
                        Content = txtConvOutput.Text
                    };
                    NoteStorage.SaveNote(newNote);
                    LoadNotesData();
                    tabControl.SelectedIndex = 0;
                }
            };

            pnlBottomActions.Controls.Add(btnSendToNote);
            pnlBottomActions.Controls.Add(btnCopyOutput);

            txtConvOutput = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(49, 50, 68),
                ForeColor = Color.FromArgb(205, 214, 244),
                BorderStyle = BorderStyle.FixedSingle,
                Font = BengaliFontHelper.GetFont(11.5f, FontStyle.Regular)
            };

            pnlContainer.Controls.Add(txtConvOutput);
            pnlContainer.Controls.Add(pnlBottomActions);
            pnlContainer.Controls.Add(lblOut);
            pnlContainer.Controls.Add(pnlButtons);
            pnlContainer.Controls.Add(txtConvInput);
            pnlContainer.Controls.Add(lblIn);

            tabConverter.Controls.Add(pnlContainer);
        }

        private Button CreateStyledButton(string text, Color bg, Color fg)
        {
            var btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = fg,
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 0, 3, 0)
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
            if (q == "Search notes...") q = "";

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

            int sel = lstNotes.SelectedIndex;
            FilterNotesList();
            if (sel >= 0 && sel < lstNotes.Items.Count)
                lstNotes.SelectedIndex = sel;

            MessageBox.Show("নোট সফলভাবে সংরক্ষিত হয়েছে! (Note saved)", "স্বাধীন কীবোর্ড", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                sfd.FileName = currentNote.Title + ".txt";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    File.WriteAllText(sfd.FileName, currentNote.Title + "\r\n\r\n" + currentNote.Content, System.Text.Encoding.UTF8);
                    MessageBox.Show("নোট এক্সপোর্ট সম্পন্ন হয়েছে!", "স্বাধীন কীবোর্ড", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void UpdateTextStats()
        {
            string text = txtContent.Text;
            int charCount = text.Length;
            int wordCount = string.IsNullOrWhiteSpace(text) ? 0 : text.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
            lblStats.Text = "শব্দ: " + wordCount + " | বর্ণ: " + charCount;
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
            {
                txtConvOutput.Text = BanglaConverter.AnsiToUnicode(input);
            }
            else
            {
                txtConvOutput.Text = BanglaConverter.UnicodeToAnsi(input);
            }
        }
    }
}

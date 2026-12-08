using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace ShadinKeyboard
{
    public class KeyboardLayoutForm : Form
    {
        private Panel pnlHeader;
        private Button btnTabBijoy;
        private Button btnTabAvro;
        private Button btnSaveImg;
        private CheckBox chkAlwaysOnTop;
        private PictureBox picLayout;

        private Image bijoyImage;
        private Image avroImage;
        private int activeTabIndex = 0;

        public KeyboardLayoutForm()
        {
            LoadLayoutImages();
            InitializeComponent();
            SelectTab(0);
        }

        public void SelectTab(int index)
        {
            activeTabIndex = (index == 1) ? 1 : 0;
            if (picLayout != null)
            {
                picLayout.Image = (activeTabIndex == 1) ? avroImage : bijoyImage;
                picLayout.BackColor = (activeTabIndex == 1)
                    ? Color.FromArgb(246, 250, 253)
                    : Color.FromArgb(248, 251, 253);
            }
            UpdateTabStyles();
        }

        private void UpdateTabStyles()
        {
            if (btnTabBijoy == null || btnTabAvro == null) return;

            bool isBijoy = (activeTabIndex == 0);
            btnTabBijoy.BackColor = isBijoy ? Color.FromArgb(0, 155, 115) : Color.FromArgb(32, 42, 60);
            btnTabBijoy.ForeColor = isBijoy ? Color.White : Color.FromArgb(185, 200, 222);

            btnTabAvro.BackColor = !isBijoy ? Color.FromArgb(14, 130, 195) : Color.FromArgb(32, 42, 60);
            btnTabAvro.ForeColor = !isBijoy ? Color.White : Color.FromArgb(185, 200, 222);
        }

        private void LoadLayoutImages()
        {
            bijoyImage = LoadEmbeddedOrFileImage("ShadinKeyboard.bijoy_layout.jpg", "bijoy_layout.jpg");
            avroImage = LoadEmbeddedOrFileImage("ShadinKeyboard.avro_layout.jpg", "avro_layout.jpg");
        }

        private static Image LoadEmbeddedOrFileImage(string resourceName, string fileName)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream stream = asm.GetManifestResourceStream(resourceName))
                {
                    if (stream != null)
                    {
                        using (MemoryStream ms = new MemoryStream())
                        {
                            byte[] buf = new byte[8192];
                            int read;
                            while ((read = stream.Read(buf, 0, buf.Length)) > 0)
                            {
                                ms.Write(buf, 0, read);
                            }
                            ms.Position = 0;
                            using (Image tmp = Image.FromStream(ms))
                            {
                                return new Bitmap(tmp);
                            }
                        }
                    }
                }
            }
            catch { }

            string[] paths = new string[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", fileName),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName)
            };
            foreach (string p in paths)
            {
                if (File.Exists(p))
                {
                    try
                    {
                        using (Image tmp = Image.FromFile(p))
                        {
                            return new Bitmap(tmp);
                        }
                    }
                    catch { }
                }
            }
            return null;
        }

        private void InitializeComponent()
        {
            this.Text = "স্বাধীন কীবোর্ড — বিজয় ও অভ্র লেআউট গাইড";
            this.ClientSize = new Size(1024, 624); // 48px sleek header + exact 1024x576 16:9 image canvas
            this.MinimumSize = new Size(820, 510);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(246, 250, 253);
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

            // Sleek Unified Dark Header with Integrated Tab Pills
            pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = Color.FromArgb(20, 26, 38),
                Padding = new Padding(12, 8, 12, 8)
            };

            btnTabBijoy = new Button
            {
                Text = "বিজয় বাংলা লেআউট (Bijoy)",
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Location = new Point(12, 8),
                Size = new Size(195, 32),
                Cursor = Cursors.Hand
            };
            btnTabBijoy.FlatAppearance.BorderSize = 0;
            btnTabBijoy.Click += (s, e) => SelectTab(0);

            btnTabAvro = new Button
            {
                Text = "অভ্র ফোনেটিক লেআউট (Avro)",
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Location = new Point(214, 8),
                Size = new Size(205, 32),
                Cursor = Cursors.Hand
            };
            btnTabAvro.FlatAppearance.BorderSize = 0;
            btnTabAvro.Click += (s, e) => SelectTab(1);

            chkAlwaysOnTop = new CheckBox
            {
                Text = "সর্বদা উপরে রাখুন",
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(200, 215, 235),
                BackColor = Color.Transparent,
                Checked = true,
                Dock = DockStyle.Right,
                AutoSize = true,
                Cursor = Cursors.Hand,
                Padding = new Padding(8, 5, 4, 0)
            };
            chkAlwaysOnTop.CheckedChanged += (s, e) => { this.TopMost = chkAlwaysOnTop.Checked; };

            btnSaveImg = new Button
            {
                Text = "ছবি সেভ করুন",
                Font = BengaliFontHelper.GetFont(9f, FontStyle.Bold),
                BackColor = Color.FromArgb(40, 54, 76),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Dock = DockStyle.Right,
                Width = 120,
                Cursor = Cursors.Hand
            };
            btnSaveImg.FlatAppearance.BorderSize = 0;
            btnSaveImg.Click += (s, e) => SaveCurrentLayoutImage();

            pnlHeader.Controls.Add(btnTabBijoy);
            pnlHeader.Controls.Add(btnTabAvro);
            pnlHeader.Controls.Add(btnSaveImg);
            pnlHeader.Controls.Add(chkAlwaysOnTop);

            // Seamless Edge-to-Edge High-Quality Layout Viewport
            picLayout = new HighQualityPictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(246, 250, 253)
            };

            this.Controls.Add(picLayout);
            this.Controls.Add(pnlHeader);
        }

        private void SaveCurrentLayoutImage()
        {
            try
            {
                bool isAvro = (activeTabIndex == 1);
                Image img = isAvro ? avroImage : bijoyImage;
                if (img == null)
                {
                    MessageBox.Show(this, "লেআউট ছবি পাওয়া যায়নি।", "স্বাধীন কীবোর্ড", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Filter = "JPEG Image (*.jpg)|*.jpg|PNG Image (*.png)|*.png";
                    sfd.FileName = isAvro ? "Avro_Phonetic_Layout.jpg" : "Bijoy_Bangla_Layout.jpg";
                    sfd.Title = "কীবোর্ড লেআউট ছবি সংরক্ষণ করুন";
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                    {
                        var fmt = sfd.FileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                            ? System.Drawing.Imaging.ImageFormat.Png
                            : System.Drawing.Imaging.ImageFormat.Jpeg;
                        img.Save(sfd.FileName, fmt);
                        MessageBox.Show(this, "লেআউট ছবি সফলভাবে সংরক্ষিত হয়েছে:\n" + sfd.FileName,
                            "স্বাধীন কীবোর্ড", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "ছবি সেভ করতে সমস্যা হয়েছে: " + ex.Message,
                    "স্বাধীন কীবোর্ড", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (bijoyImage != null) { bijoyImage.Dispose(); bijoyImage = null; }
                if (avroImage != null) { avroImage.Dispose(); avroImage = null; }
            }
            base.Dispose(disposing);
        }

        private class HighQualityPictureBox : PictureBox
        {
            protected override void OnPaint(PaintEventArgs pe)
            {
                pe.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                pe.Graphics.SmoothingMode = SmoothingMode.HighQuality;
                pe.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                base.OnPaint(pe);
            }
        }
    }
}

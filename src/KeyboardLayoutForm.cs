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
        private TabControl tabControl;
        private PictureBox picBijoy;
        private PictureBox picAvro;
        private CheckBox chkAlwaysOnTop;
        private Image bijoyImage;
        private Image avroImage;

        public KeyboardLayoutForm()
        {
            LoadLayoutImages();
            InitializeComponent();
        }

        public void SelectTab(int index)
        {
            if (index >= 0 && index < tabControl.TabPages.Count)
            {
                tabControl.SelectedIndex = index;
            }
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
            this.Text = "স্বাধীন কীবোর্ড — বিজয় ও অভ্র লেআউট গাইড (Keyboard Layout)";
            this.Size = new Size(1060, 680);
            this.MinimumSize = new Size(800, 500);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(20, 24, 34);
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

            // Top Header Bar
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = Color.FromArgb(26, 32, 46),
                Padding = new Padding(12, 7, 12, 7)
            };

            var lblTitle = new Label
            {
                Text = "বিজয় বাংলা ও অভ্র ফোনেটিক কীবোর্ড লেআউট গাইড",
                Font = BengaliFontHelper.GetFont(12f, FontStyle.Bold),
                ForeColor = Color.FromArgb(148, 226, 213),
                Dock = DockStyle.Left,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft
            };

            chkAlwaysOnTop = new CheckBox
            {
                Text = "সর্বদা উপরে রাখুন (Always on Top)",
                Font = BengaliFontHelper.GetFont(9.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(210, 220, 240),
                Checked = true,
                Dock = DockStyle.Right,
                AutoSize = true,
                Cursor = Cursors.Hand
            };
            chkAlwaysOnTop.CheckedChanged += (s, e) => { this.TopMost = chkAlwaysOnTop.Checked; };

            var btnSaveImg = new Button
            {
                Text = "ছবি সেভ করুন (Save Image)",
                Font = BengaliFontHelper.GetFont(9f, FontStyle.Bold),
                BackColor = Color.FromArgb(0, 150, 110),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Dock = DockStyle.Right,
                Width = 185,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 12, 0)
            };
            btnSaveImg.FlatAppearance.BorderSize = 0;
            btnSaveImg.Click += (s, e) => SaveCurrentLayoutImage();

            pnlHeader.Controls.Add(lblTitle);
            pnlHeader.Controls.Add(btnSaveImg);
            pnlHeader.Controls.Add(chkAlwaysOnTop);

            // TabControl with Bijoy & Avro Layout Image Tabs
            tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = BengaliFontHelper.GetFont(10f, FontStyle.Bold)
            };

            var tabBijoy = new TabPage("বিজয় বাংলা লেআউট (Bijoy Layout)")
            {
                BackColor = Color.FromArgb(245, 248, 250),
                Padding = new Padding(4)
            };
            picBijoy = CreateLayoutPictureBox(bijoyImage);
            tabBijoy.Controls.Add(picBijoy);
            tabControl.TabPages.Add(tabBijoy);

            var tabAvro = new TabPage("অভ্র ফোনেটিক লেআউট (Avro Layout)")
            {
                BackColor = Color.FromArgb(245, 248, 250),
                Padding = new Padding(4)
            };
            picAvro = CreateLayoutPictureBox(avroImage);
            tabAvro.Controls.Add(picAvro);
            tabControl.TabPages.Add(tabAvro);

            this.Controls.Add(tabControl);
            this.Controls.Add(pnlHeader);
        }

        private static PictureBox CreateLayoutPictureBox(Image img)
        {
            return new HighQualityPictureBox
            {
                Dock = DockStyle.Fill,
                Image = img,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(245, 248, 250)
            };
        }

        private void SaveCurrentLayoutImage()
        {
            try
            {
                bool isAvro = (tabControl.SelectedIndex == 1);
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

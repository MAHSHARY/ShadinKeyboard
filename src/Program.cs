using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace ShadinKeyboard
{
    public class TrayAppContext : ApplicationContext
    {
        private readonly Mutex mutex;
        private readonly LayoutEngine engine;
        private readonly KeyboardHook hook;
        private readonly FloatingBarForm barForm;
        private readonly NotifyIcon trayIcon;

        private ToolStripMenuItem miUnicode;
        private ToolStripMenuItem miClassic;
        private ToolStripMenuItem miAvro;
        private ToolStripMenuItem miEnglish;

        public TrayAppContext(Mutex appMutex)
        {
            mutex = appMutex;

            engine = new LayoutEngine();
            hook = new KeyboardHook(engine);

            barForm = new FloatingBarForm(hook, engine);
            barForm.OnExitForUpdate = ExitApplication;
            // Ensure window handle is created so it can receive Win32 broadcast messages
            IntPtr unused = barForm.Handle;

            var contextMenu = new ContextMenuStrip();
            contextMenu.Font = new Font("Segoe UI", 9f);

            var miHeader = new ToolStripMenuItem("❖ স্বাধীন কীবোর্ড (Shadin Keyboard)") { Enabled = false };
            miHeader.Font = new Font("Segoe UI", 9f, FontStyle.Bold);

            var miNotes = new ToolStripMenuItem("📝 নোটপ্যাড ও ম্যানেজার (Notes)", null, (s, e) => barForm.ShowNoteManager(0));
            var miConv = new ToolStripMenuItem("🔄 টেক্সট কনভার্টার (Converter)", null, (s, e) => barForm.ShowNoteManager(1));
            var miLayout = new ToolStripMenuItem("⌨️ বিজয় ও অভ্র লেআউট (Keyboard Layout)", null, (s, e) => barForm.ShowKeyboardLayout(engine.CurrentMode == LayoutMode.AvroPhonetic ? 1 : 0));
            var miUpdate = new ToolStripMenuItem("⬇️ আপডেট চেক করুন (Check for Updates)", null, (s, e) => barForm.ShowUpdater(null));

            var miSep1 = new ToolStripSeparator();

            miUnicode = new ToolStripMenuItem("স্বাধীন ইউনিকোড (Unicode) [Ctrl+Alt+B]", null, (s, e) => hook.SwitchMode(LayoutMode.BijoyUnicode));
            miClassic = new ToolStripMenuItem("স্বাধীন ক্লাসিক (Classic) [Ctrl+Alt+V]", null, (s, e) => hook.SwitchMode(LayoutMode.BijoyClassic));
            miAvro = new ToolStripMenuItem("অভ্র ফোনেটিক (Avro Banglish) [Ctrl+Alt+A]", null, (s, e) => hook.SwitchMode(LayoutMode.AvroPhonetic));
            miEnglish = new ToolStripMenuItem("ইংরেজি (English) [Ctrl+Alt+E]", null, (s, e) => hook.SwitchMode(LayoutMode.English));

            var miSep2 = new ToolStripSeparator();

            var miShowBar = new ToolStripMenuItem("উইন্ডো বার প্রদর্শন / লুকান (Toggle Bar)", null, (s, e) =>
            {
                if (barForm.Visible) barForm.Hide();
                else barForm.ActivateFromTrayOrShortcut();
            });

            var miResetPos = new ToolStripMenuItem("উইন্ডো বার রিসেট (Reset Bar Position)", null, (s, e) =>
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                barForm.Location = new Point((wa.Width - barForm.Width) / 2, 8);
                barForm.Show();
                barForm.BringToFront();
            });

            var miAbout = new ToolStripMenuItem("ℹ️ পরিচিতি (About Shadin)", null, (s, e) => barForm.ShowAboutPopup());
            var miExit = new ToolStripMenuItem("✕ প্রস্থান (Exit)", null, (s, e) => ExitApplication());

            contextMenu.Items.Add(miHeader);
            contextMenu.Items.Add(miAbout);
            contextMenu.Items.Add(miUpdate);
            contextMenu.Items.Add(miLayout);
            contextMenu.Items.Add(miNotes);
            contextMenu.Items.Add(miConv);
            contextMenu.Items.Add(miSep1);
            contextMenu.Items.Add(miUnicode);
            contextMenu.Items.Add(miClassic);
            contextMenu.Items.Add(miAvro);
            contextMenu.Items.Add(miEnglish);
            contextMenu.Items.Add(miSep2);
            contextMenu.Items.Add(miShowBar);
            contextMenu.Items.Add(miResetPos);
            contextMenu.Items.Add(miExit);

            Icon appIcon = null;
            try
            {
                appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            if (appIcon == null)
            {
                string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
                if (!File.Exists(icoPath))
                    icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "app.ico");
                if (File.Exists(icoPath))
                {
                    try { appIcon = new Icon(icoPath); } catch { }
                }
            }

            if (appIcon == null)
                appIcon = SystemIcons.Application;

            trayIcon = new NotifyIcon
            {
                Text = "স্বাধীন কীবোর্ড (Shadin Keyboard)",
                Icon = appIcon,
                ContextMenuStrip = contextMenu,
                Visible = true
            };
            trayIcon.DoubleClick += (s, e) =>
            {
                if (barForm.Visible) barForm.Hide();
                else barForm.ActivateFromTrayOrShortcut();
            };

            hook.ModeChanged += OnModeChanged;
            hook.Install();

            UpdateTrayCheckmarks(engine.CurrentMode);

            // Also attach right-click menu on the floating bar for quick access to Updater & Layout
            barForm.ContextMenuStrip = contextMenu;

            // Startup: Show Bijoy-style middle splash popup for 1.8 seconds, then open the topbar!
            AboutPopupForm splash = new AboutPopupForm();
            splash.ShowAsSplash(1800, () =>
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                barForm.Location = new Point((wa.Width - barForm.Width) / 2, 8);
                barForm.Show();
                barForm.BringToFront();
                barForm.Activate();
            });

            // Silent background update check after startup (notifies only if a newer GitHub Release exists)
            StartBackgroundUpdateCheck();
        }

        private ReleaseInfo pendingUpdateInfo = null;

        private void StartBackgroundUpdateCheck()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    Thread.Sleep(5000);
                    ReleaseInfo info = GitHubUpdater.CheckForUpdate();
                    if (info != null && string.IsNullOrEmpty(info.ErrorMessage) && info.IsUpdateAvailable)
                    {
                        pendingUpdateInfo = info;
                        if (barForm != null && !barForm.IsDisposed && barForm.IsHandleCreated)
                        {
                            barForm.BeginInvoke(new Action(() =>
                            {
                                try
                                {
                                    trayIcon.BalloonTipTitle = "স্বাধীন কীবোর্ড আপডেট (" + info.TagName + ")";
                                    trayIcon.BalloonTipText = "নতুন ভার্সন পাওয়া গেছে! আপডেট করতে এখানে ক্লিক করুন।";
                                    trayIcon.BalloonTipClicked += OnUpdateBalloonClicked;
                                    trayIcon.ShowBalloonTip(7000);
                                }
                                catch { }
                            }));
                        }
                    }
                }
                catch { }
            });
        }

        private void OnUpdateBalloonClicked(object sender, EventArgs e)
        {
            trayIcon.BalloonTipClicked -= OnUpdateBalloonClicked;
            barForm.ShowUpdater(pendingUpdateInfo);
        }

        private void OnModeChanged(LayoutMode mode)
        {
            UpdateTrayCheckmarks(mode);
            string modeName = mode == LayoutMode.BijoyUnicode ? "ইউনিকোড" :
                              mode == LayoutMode.BijoyClassic ? "ক্লাসিক" :
                              mode == LayoutMode.AvroPhonetic ? "অভ্র (Avro)" : "ইংরেজি";
            trayIcon.Text = "স্বাধীন কীবোর্ড: " + modeName;
        }

        private void UpdateTrayCheckmarks(LayoutMode mode)
        {
            miUnicode.Checked = (mode == LayoutMode.BijoyUnicode);
            miClassic.Checked = (mode == LayoutMode.BijoyClassic);
            miAvro.Checked = (mode == LayoutMode.AvroPhonetic);
            miEnglish.Checked = (mode == LayoutMode.English);
        }

        private void ExitApplication()
        {
            trayIcon.Visible = false;
            hook.Uninstall();
            barForm.Close();
            Application.Exit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (trayIcon != null) trayIcon.Dispose();
                if (hook != null) hook.Dispose();
                if (barForm != null) barForm.Dispose();
                if (mutex != null)
                {
                    mutex.ReleaseMutex();
                    mutex.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }

    internal static class Program
    {
        private const string MutexName = "ShadinKeyboard_SingletonMutex_2026";

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool createdNew;
            Mutex appMutex = new Mutex(true, MutexName, out createdNew);

            if (!createdNew)
            {
                // App is already running in background!
                // Wake it up with Bijoy-style middle splash popup and show topbar:
                NativeInterop.PostMessage(NativeInterop.HWND_BROADCAST, NativeInterop.WM_SHADIN_ACTIVATE, IntPtr.Zero, IntPtr.Zero);
                return;
            }

            try
            {
                Application.Run(new TrayAppContext(appMutex));
            }
            catch (Exception ex)
            {
                MessageBox.Show("ত্রুটি (Error): " + ex.Message, "স্বাধীন কীবোর্ড", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}

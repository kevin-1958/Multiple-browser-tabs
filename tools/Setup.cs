using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MultiBrowserSetup
{
    internal static class Const
    {
        public const string AppName = "多开浏览器配置管理器";
        public const string AppExeName = "多开浏览器配置管理器.exe";
        public const string UninstallExe = "uninstall.exe";
        public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MultiBrowserProfileManager";
        public const string Publisher = "kevin-1958";
        public const string PayloadResource = "Payload.exe";
        public const string CertResource = "Cert.cer";
    }

    internal static class Paths
    {
        public static string DefaultDir
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "Programs", Const.AppName);
            }
        }

        public static string DesktopLnk
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Const.AppName + ".lnk"); }
        }

        public static string StartMenuLnk
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Const.AppName + ".lnk");
            }
        }
    }

    internal static class Installer
    {
        public static string Version
        {
            get
            {
                try
                {
                    Assembly asm = Assembly.GetExecutingAssembly();
                    return asm.GetName().Version.ToString(3);
                }
                catch { return "1.0.4"; }
            }
        }

        public static byte[] Payload()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(Const.PayloadResource))
            {
                if (s == null) throw new InvalidOperationException("安装包内容缺失（Payload）");
                byte[] data = new byte[s.Length];
                int read = 0;
                while (read < data.Length)
                {
                    int n = s.Read(data, read, data.Length - read);
                    if (n <= 0) break;
                    read += n;
                }
                return data;
            }
        }

        public static byte[] CertBytes()
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(Const.CertResource))
                {
                    if (s == null) return null;
                    byte[] data = new byte[s.Length];
                    s.Read(data, 0, data.Length);
                    return data;
                }
            }
            catch { return null; }
        }

        public static bool Install(string dir, bool desktopShortcut, bool startMenuShortcut,
                                   bool trustCert, out string message)
        {
            message = "";
            try
            {
                dir = Path.GetFullPath(dir);
                Directory.CreateDirectory(dir);

                byte[] payload = Payload();
                string exePath = Path.Combine(dir, Const.AppExeName);
                File.WriteAllBytes(exePath, payload);
                Program.Log("payload written: " + exePath);

                // 卸载程序 = 安装包自己的一份拷贝
                string self = Application.ExecutablePath;
                string uninstallPath = Path.Combine(dir, Const.UninstallExe);
                if (!string.Equals(self, uninstallPath, StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Copy(self, uninstallPath, true); }
                    catch { }
                }

                if (desktopShortcut)
                {
                    ShellLink.Create(Paths.DesktopLnk, exePath, dir, Const.AppName);
                    Program.Log("desktop shortcut: " + File.Exists(Paths.DesktopLnk));
                }
                if (startMenuShortcut)
                {
                    ShellLink.Create(Paths.StartMenuLnk, exePath, dir, Const.AppName);
                    Program.Log("startmenu shortcut: " + File.Exists(Paths.StartMenuLnk));
                }

                bool regOk = WriteUninstallInfo(dir, exePath, uninstallPath, payload.Length);
                Program.Log("registry: " + regOk);

                bool certOk = false;
                if (trustCert) certOk = TrustCert();

                message = "安装完成。";
                if (certOk) message += "已导入签名证书。";
                if (!regOk) message += "\\n（未能写入“应用和功能”卸载项，可用安装目录里的 uninstall.exe 卸载）";
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                message = "没有权限写入该目录：\n" + dir + "\n\n请换一个目录（默认位置在当前用户目录下，不需要管理员权限）。";
                return false;
            }
            catch (Exception ex)
            {
                message = "安装失败：" + ex.Message;
                return false;
            }
        }

        private static bool WriteUninstallInfo(string dir, string exePath, string uninstallPath, int size)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(Const.UninstallKey))
                {
                    if (key == null) return false;
                    key.SetValue("DisplayName", Const.AppName);
                    key.SetValue("DisplayVersion", Version);
                    key.SetValue("Publisher", Const.Publisher);
                    key.SetValue("DisplayIcon", exePath + ",0");
                    key.SetValue("InstallLocation", dir);
                    key.SetValue("UninstallString", "\"" + uninstallPath + "\" --uninstall");
                    key.SetValue("QuietUninstallString", "\"" + uninstallPath + "\" --uninstall /S");
                    key.SetValue("EstimatedSize", Math.Max(1, size / 1024), RegistryValueKind.DWord);
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
                return true;
            }
            catch (Exception ex)
            {
                Program.Log("registry failed: " + ex);
                return false;
            }
        }

        private static bool TrustCert()
        {
            try
            {
                byte[] raw = CertBytes();
                if (raw == null) return false;
                X509Certificate2 cert = new X509Certificate2(raw);
                bool ok = true;
                string[] stores = new string[] { "Root", "TrustedPublisher" };
                for (int i = 0; i < stores.Length; i++)
                {
                    try
                    {
                        X509Store store = new X509Store(stores[i], StoreLocation.CurrentUser);
                        store.Open(OpenFlags.ReadWrite);
                        store.Add(cert);
                        store.Close();
                    }
                    catch { ok = false; }
                }
                return ok;
            }
            catch { return false; }
        }

        public static string ReadInstallLocation()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(Const.UninstallKey))
                {
                    if (key == null) return null;
                    return key.GetValue("InstallLocation") as string;
                }
            }
            catch { return null; }
        }

        public static bool Uninstall(string dir, bool removeUserData, out string message)
        {
            message = "";
            try
            {
                if (string.IsNullOrEmpty(dir)) dir = ReadInstallLocation();
                bool existed = !string.IsNullOrEmpty(dir) && Directory.Exists(dir);

                try { File.Delete(Paths.DesktopLnk); }
                catch { }
                try { File.Delete(Paths.StartMenuLnk); }
                catch { }

                try { Registry.CurrentUser.DeleteSubKeyTree(Const.UninstallKey, false); }
                catch { }

                if (existed)
                {
                    string exePath = Path.Combine(dir, Const.AppExeName);
                    string uninstallPath = Path.Combine(dir, Const.UninstallExe);
                    try { if (File.Exists(exePath)) File.Delete(exePath); }
                    catch { }
                    try { if (File.Exists(uninstallPath)) File.Delete(uninstallPath); }
                    catch { }

                    // 目录里可能还有残留文件：交给 cmd 收尾，避免删除正在运行的自己
                    ScheduleCleanup(dir);
                }

                if (removeUserData) RemoveUserData();

                message = existed ? "已卸载。" : "没有找到安装信息，已清理快捷方式和注册表项。";
                return true;
            }
            catch (Exception ex)
            {
                message = "卸载失败：" + ex.Message;
                return false;
            }
        }

        private static void ScheduleCleanup(string dir)
        {
            try
            {
                string cmd = "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + dir + "\"";
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", cmd);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
            catch { }
        }

        /// <summary>删除本程序的配置与浏览器数据（用户数据）</summary>
        public static void RemoveUserData()
        {
            try
            {
                string appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MultiBrowser");
                string dataFile = Path.Combine(appData, "data.json");
                string root = null;
                if (File.Exists(dataFile))
                {
                    string json = File.ReadAllText(dataFile, Encoding.UTF8);
                    int i = json.IndexOf("\"Root\":\"", StringComparison.Ordinal);
                    if (i >= 0)
                    {
                        int s = i + 8;
                        int e = json.IndexOf('"', s);
                        if (e > s)
                        {
                            root = json.Substring(s, e - s).Replace("\\\\", "\\");
                        }
                    }
                }
                if (!string.IsNullOrEmpty(root) && Directory.Exists(root) &&
                    root.IndexOf("MultiBrowser", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Directory.Delete(root, true);
                }
                string local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MultiBrowser");
                if (Directory.Exists(local)) Directory.Delete(local, true);
                if (Directory.Exists(appData)) Directory.Delete(appData, true);
            }
            catch { }
        }
    }

    internal static class ShellLink
    {
        public static bool Create(string lnkPath, string target, string workDir, string description)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return false;
                object shell = Activator.CreateInstance(shellType);
                object link = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod,
                                                     null, shell, new object[] { lnkPath });
                Type linkType = link.GetType();
                linkType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { target });
                linkType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { workDir });
                linkType.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { description });
                linkType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { target + ",0" });
                linkType.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
                if (Marshal.IsComObject(link)) Marshal.ReleaseComObject(link);
                if (Marshal.IsComObject(shell)) Marshal.ReleaseComObject(shell);
                return File.Exists(lnkPath);
            }
            catch (Exception ex)
            {
                Program.Log("shortcut failed: " + lnkPath + " -> " + ex.GetType().Name + " " + ex.Message);
                return false;
            }
        }
    }

    internal class SetupForm : Form
    {
        private readonly Panel pageMain = new Panel();
        private readonly Panel pageDone = new Panel();
        private readonly TextBox pathBox = new TextBox();
        private readonly CheckBox cbDesktop = new CheckBox();
        private readonly CheckBox cbStartMenu = new CheckBox();
        private readonly CheckBox cbRun = new CheckBox();
        private readonly CheckBox cbCert = new CheckBox();
        private readonly ProgressBar bar = new ProgressBar();
        private readonly Label status = new Label();
        private readonly ButtonFlat btnInstall = new ButtonFlat();
        private readonly ButtonFlat btnCancel = new ButtonFlat();
        private readonly Label donePath = new Label();
        private string installDir;

        public SetupForm()
        {
            Text = Const.AppName + " 安装程序";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(660, 440);

            BuildMain();
            BuildDone();

            Controls.Add(pageMain);
            Controls.Add(pageDone);
            pageDone.Visible = false;
            pageMain.Visible = true;
        }

        private void BuildMain()
        {
            pageMain.Dock = DockStyle.Fill;
            pageMain.BackColor = Color.White;

            Label title = new Label();
            title.Text = Const.AppName;
            title.Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(28, 32, 42);
            title.SetBounds(28, 22, 560, 34);

            Label sub = new Label();
            sub.Text = "版本 " + Installer.Version + " · 为每个账号创建独立的浏览器环境（--user-data-dir）";
            sub.Font = new Font("Microsoft YaHei UI", 8.5F);
            sub.ForeColor = Color.FromArgb(130, 138, 154);
            sub.SetBounds(28, 58, 600, 20);

            Panel line = new Panel();
            line.BackColor = Color.FromArgb(229, 233, 241);
            line.SetBounds(28, 86, 604, 1);

            Label l1 = new Label();
            l1.Text = "安装位置";
            l1.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            l1.ForeColor = Color.FromArgb(28, 32, 42);
            l1.SetBounds(28, 104, 200, 20);

            pathBox.Text = Paths.DefaultDir;
            pathBox.Font = new Font("Microsoft YaHei UI", 9F);
            pathBox.BorderStyle = BorderStyle.FixedSingle;
            pathBox.SetBounds(28, 128, 492, 26);

            ButtonFlat browse = new ButtonFlat();
            browse.Text = "浏览…";
            browse.SetBounds(528, 127, 104, 29);
            browse.Click += delegate { BrowseDir(); };

            Label tip = new Label();
            tip.Text = "默认装在当前用户目录，不需要管理员权限；程序启动时会向系统申请管理员权限。";
            tip.Font = new Font("Microsoft YaHei UI", 7.5F);
            tip.ForeColor = Color.FromArgb(163, 170, 184);
            tip.SetBounds(28, 160, 604, 18);

            cbDesktop.Text = "创建桌面快捷方式";
            cbDesktop.Checked = true;
            cbDesktop.SetBounds(28, 190, 300, 24);

            cbStartMenu.Text = "创建开始菜单快捷方式";
            cbStartMenu.Checked = true;
            cbStartMenu.SetBounds(28, 216, 300, 24);

            cbRun.Text = "安装完成后立即启动程序";
            cbRun.Checked = true;
            cbRun.SetBounds(28, 242, 300, 24);

            cbCert.Text = "同时导入本程序的签名证书（让 Windows 显示发布者，而不是「未知发布者」）";
            cbCert.Checked = true;
            cbCert.SetBounds(28, 268, 604, 24);

            bar.Style = ProgressBarStyle.Marquee;
            bar.MarqueeAnimationSpeed = 30;
            bar.SetBounds(28, 310, 604, 6);
            bar.Visible = false;

            status.Text = "";
            status.ForeColor = Color.FromArgb(130, 138, 154);
            status.Font = new Font("Microsoft YaHei UI", 8F);
            status.SetBounds(28, 322, 604, 20);

            btnInstall.Text = "安 装";
            btnInstall.Style = ButtonFlat.Kind.Primary;
            btnInstall.SetBounds(452, 380, 96, 40);
            btnInstall.Click += delegate { DoInstall(); };

            btnCancel.Text = "取消";
            btnCancel.Style = ButtonFlat.Kind.Outline;
            btnCancel.SetBounds(556, 380, 76, 40);
            btnCancel.Click += delegate { Close(); };

            pageMain.Controls.Add(title);
            pageMain.Controls.Add(sub);
            pageMain.Controls.Add(line);
            pageMain.Controls.Add(l1);
            pageMain.Controls.Add(pathBox);
            pageMain.Controls.Add(browse);
            pageMain.Controls.Add(tip);
            pageMain.Controls.Add(cbDesktop);
            pageMain.Controls.Add(cbStartMenu);
            pageMain.Controls.Add(cbRun);
            pageMain.Controls.Add(cbCert);
            pageMain.Controls.Add(bar);
            pageMain.Controls.Add(status);
            pageMain.Controls.Add(btnInstall);
            pageMain.Controls.Add(btnCancel);
        }

        private void BuildDone()
        {
            pageDone.Dock = DockStyle.Fill;
            pageDone.BackColor = Color.White;

            Label ok = new Label();
            ok.Text = "✓ 安装完成";
            ok.Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold);
            ok.ForeColor = Color.FromArgb(28, 156, 100);
            ok.SetBounds(28, 40, 500, 40);

            Label d = new Label();
            d.Text = "已安装到：";
            d.ForeColor = Color.FromArgb(130, 138, 154);
            d.SetBounds(30, 92, 120, 20);

            donePath.ForeColor = Color.FromArgb(28, 32, 42);
            donePath.SetBounds(30, 114, 600, 40);
            donePath.AutoEllipsis = true;

            Label tip = new Label();
            tip.Text = "可以在「设置 → 应用」中卸载，或用安装目录里的 uninstall.exe。";
            tip.Font = new Font("Microsoft YaHei UI", 8F);
            tip.ForeColor = Color.FromArgb(163, 170, 184);
            tip.SetBounds(30, 160, 600, 20);

            ButtonFlat run = new ButtonFlat();
            run.Text = "启动程序";
            run.Style = ButtonFlat.Kind.Primary;
            run.SetBounds(360, 380, 104, 40);
            run.Click += delegate { RunApp(); };

            ButtonFlat open = new ButtonFlat();
            open.Text = "打开目录";
            open.Style = ButtonFlat.Kind.Outline;
            open.SetBounds(472, 380, 88, 40);
            open.Click += delegate { OpenDir(); };

            ButtonFlat close = new ButtonFlat();
            close.Text = "完成";
            close.Style = ButtonFlat.Kind.Outline;
            close.SetBounds(568, 380, 64, 40);
            close.Click += delegate { Close(); };

            pageDone.Controls.Add(ok);
            pageDone.Controls.Add(d);
            pageDone.Controls.Add(donePath);
            pageDone.Controls.Add(tip);
            pageDone.Controls.Add(run);
            pageDone.Controls.Add(open);
            pageDone.Controls.Add(close);
        }

        private void BrowseDir()
        {
            using (FolderBrowserDialog fb = new FolderBrowserDialog())
            {
                fb.Description = "选择安装位置";
                fb.SelectedPath = pathBox.Text;
                if (fb.ShowDialog(this) == DialogResult.OK) pathBox.Text = fb.SelectedPath;
            }
        }

        private void DoInstall()
        {
            string dir = pathBox.Text.Trim();
            if (dir.Length == 0)
            {
                MessageBox.Show(this, "请选择安装位置。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            pathBox.Enabled = false;
            btnInstall.Enabled = false;
            btnCancel.Enabled = false;
            bar.Visible = true;
            status.Text = "正在安装…";
            Application.DoEvents();

            string message;
            bool ok = Installer.Install(dir, cbDesktop.Checked, cbStartMenu.Checked, cbCert.Checked, out message);
            bar.Visible = false;

            if (!ok)
            {
                pathBox.Enabled = true;
                btnInstall.Enabled = true;
                btnCancel.Enabled = true;
                status.Text = "";
                MessageBox.Show(this, message, "安装失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            installDir = Path.GetFullPath(dir);
            donePath.Text = Path.Combine(installDir, Const.AppExeName);
            pageMain.Visible = false;
            pageDone.Visible = true;
            if (cbRun.Checked) RunApp();
        }

        private void RunApp()
        {
            try
            {
                string exe = Path.Combine(installDir ?? Path.GetFullPath(pathBox.Text), Const.AppExeName);
                if (File.Exists(exe))
                {
                    ProcessStartInfo psi = new ProcessStartInfo(exe);
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "启动失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OpenDir()
        {
            try
            {
                string dir = installDir ?? Path.GetFullPath(pathBox.Text);
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch { }
        }
    }

    /// <summary>自绘按钮（保持和应用一致的观感）</summary>
    internal class ButtonFlat : Control
    {
        public enum Kind { Primary, Outline }

        public Kind Style { get; set; }
        private bool hover;

        public ButtonFlat()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 9F);
            Cursor = Cursors.Hand;
            Style = Kind.Outline;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill, border, fore;
            if (Style == Kind.Primary)
            {
                fill = hover ? Color.FromArgb(33, 76, 206) : Color.FromArgb(56, 103, 240);
                border = Color.Empty;
                fore = Color.White;
            }
            else
            {
                fill = hover ? Color.FromArgb(240, 244, 250) : Color.White;
                border = Color.FromArgb(209, 215, 227);
                fore = Color.FromArgb(28, 32, 42);
            }
            using (GraphicsPath p = Rounded(r, 8))
            using (SolidBrush b = new SolidBrush(fill))
            {
                g.FillPath(b, p);
            }
            if (border != Color.Empty)
            {
                using (GraphicsPath p = Rounded(r, 8))
                using (Pen pen = new Pen(border, 1f))
                {
                    g.DrawPath(pen, p);
                }
            }
            TextRenderer.DrawText(g, Text, Font, r, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        private static GraphicsPath Rounded(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    internal static class Program
    {
        internal static void Log(string msg)
        {
            string line = DateTime.Now.ToString("HH:mm:ss.fff") + "  " + msg + Environment.NewLine;
            try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "MultiBrowserSetup.log"), line); }
            catch { }
            try
            {
                string dir = Path.GetDirectoryName(Application.ExecutablePath);
                File.AppendAllText(Path.Combine(dir, "setup-trace.log"), line);
            }
            catch { }
        }

        [STAThread]
        private static void Main(string[] args)
        {
            bool silent = HasArg(args, "/S") || HasArg(args, "/silent");
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                string dir = ArgValue(args, "/D=");
                bool uninstall = HasArg(args, "--uninstall") || HasArg(args, "/U") || HasArg(args, "/uninstall");
                Log("start silent=" + silent + " uninstall=" + uninstall + " dir=" + dir);


                if (uninstall)
                {
                    string target = dir;
                    if (string.IsNullOrEmpty(target)) target = Installer.ReadInstallLocation();
                    string msg;
                    bool removeData = HasArg(args, "/REMOVEDATA");
                    if (silent)
                    {
                        Installer.Uninstall(target, removeData, out msg);
                        return;
                    }
                    MessageBox.Show("将从本机卸载「" + Const.AppName + "」。\n\n" +
                                    "卸载后会删除程序文件和快捷方式" +
                                    (removeData ? "，以及配置与浏览器数据。" : "，但保留你的配置与浏览器数据。"),
                                    "卸载", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Installer.Uninstall(target, removeData, out msg);
                    MessageBox.Show(msg, "卸载", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (silent)
                {
                    if (string.IsNullOrEmpty(dir)) dir = Paths.DefaultDir;
                    string msg;
                    bool ok = Installer.Install(dir, true, true, false, out msg);
                    Log("install ok=" + ok + " msg=" + msg);
                    Environment.ExitCode = ok ? 0 : 1;
                    return;
                }

                Application.Run(new SetupForm());
            }
            catch (Exception ex)
            {
                try
                {
                    File.AppendAllText(Path.Combine(Path.GetTempPath(), "MultiBrowserSetup-error.log"),
                        DateTime.Now.ToString("s") + "  " + ex + Environment.NewLine);
                }
                catch { }
                if (Environment.UserInteractive && !silent)
                {
                    MessageBox.Show("安装程序出错：" + ex.Message, Const.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                Environment.ExitCode = 2;
            }
        }

        private static bool HasArg(string[] args, string name)
        {
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static string ArgValue(string[] args, string prefix)
        {
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    string v = args[i].Substring(prefix.Length).Trim().Trim('"');
                    if (v.Length > 0) return v;
                }
            }
            return null;
        }
    }
}

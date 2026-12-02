using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace MultiBrowserSetup
{
    /// <summary>安装逻辑的自动化测试（仅开发用）</summary>
    internal static class SetupTest
    {
        private static int fails;
        private static int passes;

        private static void Check(bool ok, string what)
        {
            if (ok) { passes++; Console.WriteLine("PASS  " + what); }
            else { fails++; Console.WriteLine("FAIL  " + what); }
        }

        [STAThread]
        private static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--shot")
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                SetupForm f = new SetupForm();
                f.Show();
                for (int i = 0; i < 8; i++) { Application.DoEvents(); System.Threading.Thread.Sleep(60); }
                using (Bitmap bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(args[1], ImageFormat.Png);
                }
                Console.WriteLine("shot saved " + args[1]);
                f.Close();
                return;
            }

            string dir = args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "mbsetup_test");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);

            string msg;
            bool ok = Installer.Install(dir, true, true, false, out msg);
            Console.WriteLine("install result: " + ok + " / " + msg);
            Check(ok, "安装返回成功");
            Check(File.Exists(Path.Combine(dir, Const.AppExeName)), "主程序已写入");
            Check(File.Exists(Path.Combine(dir, Const.UninstallExe)), "卸载程序已写入");
            Check(File.Exists(Paths.DesktopLnk), "桌面快捷方式已创建");
            Check(File.Exists(Paths.StartMenuLnk), "开始菜单快捷方式已创建");
            Check(Installer.ReadInstallLocation() != null, "卸载信息已注册");

            string exe = Path.Combine(dir, Const.AppExeName);
            FileVersionInfoCheck(exe);

            ok = Installer.Uninstall(dir, false, out msg);
            Console.WriteLine("uninstall result: " + ok + " / " + msg);
            Check(ok, "卸载返回成功");
            Check(!File.Exists(Paths.DesktopLnk), "桌面快捷方式已删除");
            Check(!File.Exists(Paths.StartMenuLnk), "开始菜单快捷方式已删除");
            Check(Installer.ReadInstallLocation() == null, "卸载信息已移除");
            Check(!File.Exists(exe), "主程序已删除");

            Console.WriteLine();
            Console.WriteLine("通过 " + passes + " 项，失败 " + fails + " 项");
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
            Environment.Exit(fails == 0 ? 0 : 1);
        }

        private static void FileVersionInfoCheck(string exe)
        {
            try
            {
                System.Diagnostics.FileVersionInfo vi = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe);
                Check(!string.IsNullOrEmpty(vi.ProductName), "安装出来的主程序版本信息完整: " + vi.ProductName + " " + vi.FileVersion);
            }
            catch (Exception ex)
            {
                Check(false, "读取版本信息失败: " + ex.Message);
            }
        }
    }
}

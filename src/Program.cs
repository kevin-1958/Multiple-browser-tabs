using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace MultiBrowser
{
    /// <summary>把滚轮事件转发给鼠标下方的横向滚动容器</summary>
    internal class WheelRouter : IMessageFilter
    {
        private const int WM_MOUSEWHEEL = 0x020A;
        private const int WM_MOUSEHWHEEL = 0x020E;

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(Point p);

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL && m.Msg != WM_MOUSEHWHEEL) return false;
            IntPtr h = IntPtr.Zero;
            try
            {
                h = WindowFromPoint(Cursor.Position);
            }
            catch { return false; }
            if (h == IntPtr.Zero) return false;

            Control c = Control.FromHandle(h);
            while (c != null)
            {
                HStrip strip = c as HStrip;
                if (strip != null)
                {
                    long wp = m.WParam.ToInt64();
                    int delta = (short)((wp >> 16) & 0xFFFF);
                    if (m.Msg == WM_MOUSEHWHEEL) delta = -delta;
                    strip.DoWheel(delta);
                    return true;
                }
                c = c.Parent;
            }
            return false;
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Theme.ApplyDpi();
                try
                {
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                }
                catch { }
                Application.AddMessageFilter(new WheelRouter());
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    SafeLog(e.Exception);
                    Store.Log(Lang.T("未处理异常: ") + e.Exception);
                    MessageBox.Show(Lang.T("发生错误：") + e.Exception.Message, Lang.T("多开浏览器配置管理器"),
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                {
                    SafeLog(e.ExceptionObject as Exception);
                };

                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                SafeLog(ex);
                try
                {
                    MessageBox.Show(Lang.T("程序启动失败：") + ex.Message, Lang.T("多开浏览器配置管理器"),
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
            }
        }

        /// <summary>把启动异常写到临时目录，便于排查</summary>
        internal static void SafeLog(Exception ex)
        {
            try
            {
                string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MultiBrowser-error.log");
                System.IO.File.AppendAllText(path,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + (ex == null ? "null" : ex.ToString()) +
                    Environment.NewLine + Environment.NewLine);
            }
            catch { }
        }
    }
}

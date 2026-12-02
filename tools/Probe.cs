using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

internal static class Probe
{
    private delegate bool EnumProc(IntPtr h, IntPtr p);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumProc cb, IntPtr p);
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    private static void Main(string[] args)
    {
        string exe = args[0];
        string outPng = args[1];
        string dataDir = args[2];
        Environment.SetEnvironmentVariable("MULTIBROWSER_DATA", dataDir);

        Process proc = Process.Start(exe);
        Thread.Sleep(3500);
        Console.WriteLine("pid=" + proc.Id + " exited=" + proc.HasExited);

        List<IntPtr> wins = new List<IntPtr>();
        EnumWindows(delegate(IntPtr h, IntPtr p)
        {
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            if (pid == (uint)proc.Id) wins.Add(h);
            return true;
        }, IntPtr.Zero);

        IntPtr best = IntPtr.Zero;
        int bestArea = 0;
        foreach (IntPtr h in wins)
        {
            StringBuilder t = new StringBuilder(512);
            GetWindowText(h, t, 512);
            StringBuilder c = new StringBuilder(256);
            GetClassName(h, c, 256);
            RECT r;
            GetWindowRect(h, out r);
            int w = r.Right - r.Left;
            int hh = r.Bottom - r.Top;
            Console.WriteLine(string.Format("hwnd={0} vis={1} {2}x{3} class={4} title={5}",
                h, IsWindowVisible(h), w, hh, c, t));
            if (IsWindowVisible(h) && t.Length > 0 && w * hh > bestArea)
            {
                best = h;
                bestArea = w * hh;
            }
        }

        if (best != IntPtr.Zero)
        {
            RECT r;
            GetWindowRect(best, out r);
            int w = r.Right - r.Left;
            int hh = r.Bottom - r.Top;
            using (Bitmap bmp = new Bitmap(w, hh))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    IntPtr hdc = g.GetHdc();
                    bool ok = PrintWindow(best, hdc, 2);
                    g.ReleaseHdc(hdc);
                    Console.WriteLine("printwindow=" + ok);
                }
                bmp.Save(outPng, ImageFormat.Png);
            }
            Console.WriteLine("saved " + outPng);
        }
        else
        {
            Console.WriteLine("NO_WINDOW");
        }

        if (!proc.HasExited) proc.Kill();
        Console.WriteLine("done");
    }
}

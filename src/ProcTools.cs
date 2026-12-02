using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Management;
using System.Text;

namespace MultiBrowser
{
    internal class ProcInfo
    {
        public int Pid;
        public string Name = "";
        public string CommandLine = "";

        public string Display
        {
            get { return Name + " (" + Pid + ")"; }
        }
    }

    /// <summary>
    /// 浏览器进程查找 / 关闭。
    /// 只认“命令行里带本配置 --user-data-dir”的进程，或者本程序自己记录过的 PID，
    /// 绝不按进程名一刀切，避免误杀用户日常在用的浏览器。
    /// </summary>
    internal static class ProcTools
    {
        private static readonly string[] BrowserExes = new string[]
        {
            "msedge.exe", "chrome.exe", "firefox.exe", "brave.exe",
            "360se.exe", "360chrome.exe", "qqbrowser.exe", "opera.exe"
        };

        public static bool IsBrowserName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            for (int i = 0; i < BrowserExes.Length; i++)
            {
                if (string.Equals(name, BrowserExes[i], StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>枚举浏览器进程；dirFilter 为空表示所有浏览器</summary>
        public static List<ProcInfo> FindBrowsers(string dirFilter)
        {
            List<ProcInfo> list = new List<ProcInfo>();
            try
            {
                StringBuilder where = new StringBuilder();
                for (int i = 0; i < BrowserExes.Length; i++)
                {
                    if (i > 0) where.Append(" OR ");
                    where.Append("Name='").Append(BrowserExes[i]).Append("'");
                }
                string query = "SELECT ProcessId, Name, CommandLine FROM Win32_Process WHERE " + where;

                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(query))
                {
                    foreach (ManagementBaseObject o in searcher.Get())
                    {
                        ProcInfo p = new ProcInfo();
                        try { p.Pid = Convert.ToInt32(o["ProcessId"]); }
                        catch { continue; }
                        p.Name = Convert.ToString(o["Name"]);
                        p.CommandLine = Convert.ToString(o["CommandLine"]);
                        if (!string.IsNullOrEmpty(dirFilter) && !MatchesProfile(p.CommandLine, dirFilter)) continue;
                        list.Add(p);
                    }
                }
            }
            catch (Exception ex)
            {
                Store.Log("枚举浏览器进程失败: " + ex.Message);
            }
            return list;
        }

        /// <summary>命令行里是否用的是这个配置目录</summary>
        public static bool MatchesProfile(string cmd, string dir)
        {
            if (string.IsNullOrEmpty(dir)) return true;
            if (string.IsNullOrEmpty(cmd)) return false;
            string d = dir.TrimEnd('\\', '/');
            if (cmd.IndexOf("--user-data-dir=\"" + d + "\"", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (cmd.IndexOf("-profile \"" + d + "\"", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (cmd.IndexOf(d + "\"", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (cmd.IndexOf(d + "\\", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        /// <summary>本程序上次启动、且现在仍然活着的那个进程（PID + 启动时间双重校验）</summary>
        public static bool IsRecordedProcessAlive(ProfileConfig cfg)
        {
            if (cfg == null || cfg.LastPid <= 0) return false;
            try
            {
                using (Process p = Process.GetProcessById(cfg.LastPid))
                {
                    if (p.HasExited) return false;
                    if (!IsBrowserName(p.ProcessName + ".exe")) return false;
                    if (cfg.LastPidStart > 0)
                    {
                        long start = p.StartTime.ToUniversalTime().Ticks;
                        // 允许 2 秒误差，避免因时间精度差异误判
                        if (Math.Abs(start - cfg.LastPidStart) > TimeSpan.TicksPerSecond * 2) return false;
                    }
                    return true;
                }
            }
            catch { return false; }
        }

        /// <summary>结束进程树，返回 null 表示成功</summary>
        public static string KillTree(int pid)
        {
            if (pid <= 0) return "无效的进程号";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("taskkill", "/F /T /PID " + pid);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process p = Process.Start(psi))
                {
                    if (p == null) return "无法启动 taskkill";
                    if (!p.WaitForExit(6000)) return "结束进程超时";
                    if (p.ExitCode != 0) return "taskkill 返回 " + p.ExitCode;
                }
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        /// <summary>关闭一组进程，返回成功个数</summary>
        public static int KillAll(List<ProcInfo> list, out string lastError)
        {
            lastError = null;
            int n = 0;
            if (list == null) return 0;
            for (int i = 0; i < list.Count; i++)
            {
                string err = KillTree(list[i].Pid);
                if (err == null) n++;
                else lastError = list[i].Display + "：" + err;
            }
            return n;
        }

        /// <summary>查找该配置对应的浏览器进程（命令行匹配 + 记录的 PID），去重</summary>
        public static List<ProcInfo> FindForProfile(ProfileConfig cfg)
        {
            List<ProcInfo> list = new List<ProcInfo>();
            if (cfg == null) return list;

            List<ProcInfo> byCmd = FindBrowsers(cfg.Dir);
            for (int i = 0; i < byCmd.Count; i++)
            {
                if (byCmd[i].Pid != Process.GetCurrentProcess().Id) list.Add(byCmd[i]);
            }

            if (IsRecordedProcessAlive(cfg))
            {
                bool exists = false;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].Pid == cfg.LastPid) { exists = true; break; }
                }
                if (!exists)
                {
                    ProcInfo p = new ProcInfo();
                    p.Pid = cfg.LastPid;
                    p.Name = "浏览器";
                    p.CommandLine = "";
                    list.Add(p);
                }
            }
            return list;
        }
    }
}

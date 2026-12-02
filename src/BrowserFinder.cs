using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace MultiBrowser
{
    public class BrowserInfo
    {
        public string Name = "";
        public string Path = "";
        public bool IsFirefox = false;

        public string Version
        {
            get
            {
                try
                {
                    if (!File.Exists(Path)) return "";
                    FileVersionInfo vi = FileVersionInfo.GetVersionInfo(Path);
                    string v = vi.ProductVersion;
                    if (string.IsNullOrEmpty(v)) v = vi.FileVersion;
                    return v == null ? "" : v.Trim();
                }
                catch { return ""; }
            }
        }

        public string Display
        {
            get
            {
                string v = Version;
                return string.IsNullOrEmpty(v) ? Name : (Name + " " + v);
            }
        }
    }

    public static class BrowserFinder
    {
        private static string PF
        {
            get { return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles); }
        }

        private static string PF86
        {
            get
            {
                string s = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
                return s;
            }
        }

        private static string LocalApp
        {
            get { return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); }
        }

        public static List<BrowserInfo> Detect()
        {
            List<BrowserInfo> list = new List<BrowserInfo>();
            List<string> used = new List<string>();

            Add(list, used, "Microsoft Edge", RegistryAppPath("msedge.exe"),
                PF86 + @"\Microsoft\Edge\Application\msedge.exe",
                PF + @"\Microsoft\Edge\Application\msedge.exe");

            Add(list, used, "Google Chrome", RegistryAppPath("chrome.exe"),
                PF + @"\Google\Chrome\Application\chrome.exe",
                PF86 + @"\Google\Chrome\Application\chrome.exe",
                LocalApp + @"\Google\Chrome\Application\chrome.exe");

            Add(list, used, "Mozilla Firefox", RegistryAppPath("firefox.exe"),
                PF + @"\Mozilla Firefox\firefox.exe",
                PF86 + @"\Mozilla Firefox\firefox.exe",
                LocalApp + @"\Mozilla Firefox\firefox.exe");

            Add(list, used, "Brave", RegistryAppPath("brave.exe"),
                PF + @"\BraveSoftware\Brave-Browser\Application\brave.exe",
                PF86 + @"\BraveSoftware\Brave-Browser\Application\brave.exe",
                LocalApp + @"\BraveSoftware\Brave-Browser\Application\brave.exe");

            return list;
        }

        private static void Add(List<BrowserInfo> list, List<string> used, string name, params string[] paths)
        {
            for (int i = 0; i < paths.Length; i++)
            {
                string p = paths[i];
                if (string.IsNullOrEmpty(p)) continue;
                try
                {
                    if (!File.Exists(p)) continue;
                    string full = Path.GetFullPath(p);
                    bool dup = false;
                    for (int k = 0; k < used.Count; k++)
                    {
                        if (string.Equals(used[k], full, StringComparison.OrdinalIgnoreCase)) { dup = true; break; }
                    }
                    if (dup) continue;
                    BrowserInfo b = new BrowserInfo();
                    b.Name = name;
                    b.Path = full;
                    b.IsFirefox = Path.GetFileName(full).ToLowerInvariant().IndexOf("firefox") >= 0;
                    list.Add(b);
                    used.Add(full);
                    return;
                }
                catch { }
            }
        }

        private static string RegistryAppPath(string exe)
        {
            try
            {
                RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                string v = ReadAppPath(baseKey, exe);
                if (v != null) return v;

                baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
                v = ReadAppPath(baseKey, exe);
                if (v != null) return v;

                v = ReadAppPath(Registry.CurrentUser, exe);
                if (v != null) return v;
            }
            catch { }
            return null;
        }

        private static string ReadAppPath(RegistryKey root, string exe)
        {
            try
            {
                using (RegistryKey k = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + exe))
                {
                    if (k == null) return null;
                    string v = k.GetValue(null) as string;
                    if (string.IsNullOrEmpty(v)) return null;
                    v = v.Trim().Trim('"');
                    if (!File.Exists(v)) return null;
                    return v;
                }
            }
            catch { return null; }
        }

        public static bool IsFirefox(string exe)
        {
            try
            {
                return Path.GetFileName(exe).ToLowerInvariant().IndexOf("firefox") >= 0;
            }
            catch { return false; }
        }

        public static string NameOf(string exe)
        {
            try
            {
                string f = Path.GetFileNameWithoutExtension(exe).ToLowerInvariant();
                if (f.IndexOf("msedge") >= 0) return "Microsoft Edge";
                if (f.IndexOf("chrome") >= 0) return "Google Chrome";
                if (f.IndexOf("firefox") >= 0) return "Mozilla Firefox";
                if (f.IndexOf("brave") >= 0) return "Brave";
                return Path.GetFileNameWithoutExtension(exe);
            }
            catch { return "浏览器"; }
        }

        /// <summary>构造启动参数：Chromium 系用 --user-data-dir，Firefox 用 -profile</summary>
        public static string ArgumentsFor(string exe, string dir)
        {
            return ArgumentsFor(exe, dir, null);
        }

        /// <summary>构造启动参数，extra 为该配置固定保存的附加参数</summary>
        public static string ArgumentsFor(string exe, string dir, string extra)
        {
            string baseArgs;
            if (IsFirefox(exe))
            {
                baseArgs = string.Format("-profile \"{0}\" -no-remote", dir);
            }
            else
            {
                baseArgs = string.Format("--user-data-dir=\"{0}\" --no-first-run --no-default-browser-check", dir);
            }
            string e = (extra == null) ? "" : extra.Trim();
            if (e.Length == 0) return baseArgs;
            return baseArgs + " " + e;
        }

        /// <summary>启动，返回错误信息（null 表示成功）</summary>
        public static string Launch(string exe, string dir, string extraArgs, out int pid, out bool deElevated)
        {
            pid = 0;
            deElevated = false;
            if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) return "没有找到浏览器程序，请先选择浏览器。";
            try
            {
                Directory.CreateDirectory(dir);
                string args = ArgumentsFor(exe, dir, extraArgs);
                string workDir = Path.GetDirectoryName(exe);

                // 本程序是管理员权限时，用当前登录用户的普通权限启动浏览器
                if (ProcessLaunch.IsElevated)
                {
                    int shellPid;
                    if (ProcessLaunch.StartAsDesktopUser(exe, args, workDir, out shellPid))
                    {
                        pid = shellPid;
                        deElevated = true;
                        return null;
                    }
                    Log("降权启动失败，改为直接启动");
                }

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exe;
                psi.Arguments = args;
                psi.UseShellExecute = false;
                psi.WorkingDirectory = workDir;
                Process p = Process.Start(psi);
                if (p != null) pid = p.Id;
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        private static void Log(string msg)
        {
            try { MultiBrowser.Store.Log(msg); } catch { }
        }
    }
}

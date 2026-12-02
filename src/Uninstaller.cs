using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MultiBrowser
{
    /// <summary>卸载本程序：备份、清理快捷方式与注册表、自删除</summary>
    internal static class Uninstaller
    {
        public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MultiBrowserProfileManager";

        public static string InstallLocation()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(UninstallKey))
                {
                    if (key == null) return null;
                    string dir = key.GetValue("InstallLocation") as string;
                    return string.IsNullOrEmpty(dir) ? null : dir;
                }
            }
            catch { return null; }
        }

        public static bool IsInstalled()
        {
            string loc = InstallLocation();
            if (string.IsNullOrEmpty(loc)) return false;
            try
            {
                return string.Equals(Path.GetFullPath(loc).TrimEnd('\\'),
                                     Path.GetFullPath(Path.GetDirectoryName(Application.ExecutablePath)).TrimEnd('\\'),
                                     StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        public static string DefaultBackupDir()
        {
            string doc = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrEmpty(doc)) doc = Path.GetTempPath();
            return Path.Combine(doc, "MultiBrowser-Backup-" + DateTime.Now.ToString("yyyyMMdd-HHmm"));
        }

        public static void RemoveShortcuts()
        {
            try
            {
                string desk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                                           Lang.T("多开浏览器配置管理器") + ".lnk");
                if (File.Exists(desk)) File.Delete(desk);
            }
            catch { }
            try
            {
                string start = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                                            Lang.T("多开浏览器配置管理器") + ".lnk");
                if (File.Exists(start)) File.Delete(start);
            }
            catch { }
            // 中文名快捷方式（安装器创建的名字）也清掉
            try
            {
                string desk2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                                            "多开浏览器配置管理器.lnk");
                if (File.Exists(desk2)) File.Delete(desk2);
            }
            catch { }
            try
            {
                string start2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                                             "多开浏览器配置管理器.lnk");
                if (File.Exists(start2)) File.Delete(start2);
            }
            catch { }
        }

        public static void RemoveRegistry()
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); }
            catch { }
        }

        /// <summary>备份配置清单与（可选的）浏览器数据，返回备份目录</summary>
        public static string Backup(AppData data, string destDir, bool includeProfiles, Action<string> progress)
        {
            Directory.CreateDirectory(destDir);
            string dataFile = Store.DataFile;
            if (File.Exists(dataFile))
            {
                Directory.CreateDirectory(destDir);
                File.Copy(dataFile, Path.Combine(destDir, "data.json"), true);
            }

            StringBuilder map = new StringBuilder();
            map.AppendLine("多开浏览器配置管理器 备份 / Multi-Browser Profile Manager backup");
            map.AppendLine("备份时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            map.AppendLine("原数据文件: " + dataFile);
            map.AppendLine();
            map.AppendLine("配置编号 -> 名称 -> 原目录");
            map.AppendLine("Number -> Name -> Original folder");
            map.AppendLine();

            if (includeProfiles)
            {
                string profileRoot = Path.Combine(destDir, "Profiles");
                Directory.CreateDirectory(profileRoot);
                for (int i = 0; i < data.Categories.Count; i++)
                {
                    Category cat = data.Categories[i];
                    for (int k = 0; k < cat.Configs.Count; k++)
                    {
                        ProfileConfig p = cat.Configs[k];
                        string number = Rules.Number(cat.Index, p.Seq);
                        map.AppendLine(number + " -> " + p.Name + " -> " + p.Dir);
                        if (string.IsNullOrEmpty(p.Dir) || !Directory.Exists(p.Dir)) continue;
                        if (progress != null) progress(Lang.T("正在复制 ") + number + " " + p.Name);
                        CopyDir(p.Dir, Path.Combine(profileRoot, number));
                    }
                }
            }
            else
            {
                for (int i = 0; i < data.Categories.Count; i++)
                {
                    Category cat = data.Categories[i];
                    for (int k = 0; k < cat.Configs.Count; k++)
                    {
                        ProfileConfig p = cat.Configs[k];
                        map.AppendLine(Rules.Number(cat.Index, p.Seq) + " -> " + p.Name + " -> " + p.Dir);
                    }
                }
            }

            map.AppendLine();
            map.AppendLine("恢复方法 / Restore:");
            map.AppendLine("1) 把 data.json 放回 " + dataFile);
            if (includeProfiles)
                map.AppendLine("2) 把 Profiles\\<编号> 放回对应配置的原目录（见上表）");
            File.WriteAllText(Path.Combine(destDir, "restore-info.txt"), map.ToString(), new UTF8Encoding(false));
            return destDir;
        }

        public static void CopyDir(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (string file in Directory.GetFiles(src))
            {
                try { File.Copy(file, Path.Combine(dst, Path.GetFileName(file)), true); }
                catch { }
            }
            foreach (string dir in Directory.GetDirectories(src))
            {
                CopyDir(dir, Path.Combine(dst, Path.GetFileName(dir)));
            }
        }

        /// <summary>退出后删除自身（如为安装版，连安装目录一起删）</summary>
        public static void ScheduleSelfDelete()
        {
            try
            {
                string exe = Application.ExecutablePath;
                string dir = Path.GetDirectoryName(exe);
                bool removeDir = IsInstalled() &&
                                 string.Equals(Path.GetFullPath(dir).TrimEnd('\\'),
                                               Path.GetFullPath(InstallLocation()).TrimEnd('\\'),
                                               StringComparison.OrdinalIgnoreCase);
                string cmd = "/c ping -n 3 127.0.0.1 >nul & del /f /q \"" + exe + "\"";
                if (removeDir) cmd += " & rmdir /s /q \"" + dir + "\"";
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", cmd);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
            catch { }
        }

        public static void DeleteData(AppData data)
        {
            for (int i = 0; i < data.Categories.Count; i++)
            {
                Category cat = data.Categories[i];
                for (int k = 0; k < cat.Configs.Count; k++)
                {
                    Store.DeleteProfileData(cat.Configs[k]);
                }
            }
            try
            {
                string dir = Store.DataDir;
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
            catch { }
        }
    }
}

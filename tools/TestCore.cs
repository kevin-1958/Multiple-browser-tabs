using System;
using System.Collections.Generic;
using System.IO;

namespace MultiBrowser
{
    internal static class TestCore
    {
        private static int fails;
        private static int passes;

        private static void Check(bool ok, string what)
        {
            if (ok) { passes++; Console.WriteLine("PASS  " + what); }
            else { fails++; Console.WriteLine("FAIL  " + what); }
        }

        private static void Eq(string a, string b, string what)
        {
            Check(string.Equals(a, b, StringComparison.OrdinalIgnoreCase), what + "  [" + a + " == " + b + "]");
        }

        private static void Main()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "mbtest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmp);
            Store.DataOverride = Path.Combine(tmp, "data");
            Directory.CreateDirectory(Store.DataOverride);

            // 编号规则
            Eq(Rules.Number(1, 1), "01001", "编号 1/1");
            Eq(Rules.Number(1, 2), "01002", "编号 1/2");
            Eq(Rules.Number(2, 1), "02001", "编号 2/1");
            Eq(Rules.Number(12, 34), "12034", "编号 12/34");
            Eq(Rules.Number(99, 999), "99999", "编号 99/999");

            // 数据与目录
            AppData d = new AppData();
            d.Root = Path.Combine(tmp, "Profiles");
            Category c1 = new Category();
            c1.Index = 1;
            c1.Name = "分类-01";
            d.Categories.Add(c1);

            ProfileConfig p1 = Store.CreateConfig(d, c1, "张三号");
            ProfileConfig p2 = Store.CreateConfig(d, c1, "李四号");
            Check(p1 != null && p1.Seq == 1, "第一个配置 seq=1");
            Check(p2 != null && p2.Seq == 2, "第二个配置 seq=2");
            Eq(p1.Dir, Path.Combine(d.Root, "01001"), "配置目录 01001");

            Category c2 = new Category();
            c2.Index = 2;
            c2.Name = "分类-02";
            d.Categories.Add(c2);
            ProfileConfig p3 = Store.CreateConfig(d, c2, "店铺A");
            Eq(Rules.Number(2, p3.Seq), "02001", "第二个分类的首个配置 02001");

            // 删除后序号复用
            c1.Configs.Remove(p1);
            ProfileConfig p4 = Store.CreateConfig(d, c1, "王五号");
            Check(p4.Seq == 1, "删除后复用 seq=1");

            // 序列化
            string json = Store.Serialize(d);
            AppData back = Store.Deserialize(json);
            Check(back != null && back.Categories.Count == 2, "JSON 往返分类数");
            Check(back.Categories[0].Configs.Count == 2, "JSON 往返配置数");
            Eq(back.Categories[0].Configs[0].Dir, p4.Dir, "JSON 往返目录");

            // 落盘
            Store.Save(d);
            Check(File.Exists(Store.DataFile), "数据文件已写入");
            AppData loaded = Store.Load();
            Check(loaded.Categories.Count == 2 && loaded.TotalConfigs() == 3, "重新读取数据");

            // 启动参数
            string chromiumArgs = BrowserFinder.ArgumentsFor("msedge.exe", @"C:\profiles\01001");
            Check(chromiumArgs.Contains("--user-data-dir=\"C:\\profiles\\01001\""), "Chromium 参数 --user-data-dir");
            string ffArgs = BrowserFinder.ArgumentsFor("firefox.exe", @"C:\profiles\01001");
            Check(ffArgs.Contains("-profile") && ffArgs.Contains("-no-remote"), "Firefox 参数 -profile");

            // 附加启动参数
            string withExtra = BrowserFinder.ArgumentsFor("msedge.exe", @"C:\profiles\01001", "--lang=zh-CN --window-size=1280,800");
            Check(withExtra.Contains("--user-data-dir=\"C:\\profiles\\01001\""), "附加参数保留基础参数");
            Check(withExtra.EndsWith("--lang=zh-CN --window-size=1280,800"), "附加参数拼在末尾");
            string withEmpty = BrowserFinder.ArgumentsFor("msedge.exe", @"C:\profiles\01001", "   ");
            Check(!withEmpty.EndsWith(" "), "空附加参数不产生多余空格");

            // 进程命令行匹配（只认本配置的目录，不能误伤 010011）
            Check(ProcTools.MatchesProfile("msedge.exe --user-data-dir=\"C:\\p\\01001\" --no-first-run", @"C:\p\01001"), "命令行匹配本配置");
            Check(!ProcTools.MatchesProfile("msedge.exe --user-data-dir=\"C:\\p\\010011\"", @"C:\p\01001"), "不误伤相邻编号的目录");
            Check(ProcTools.MatchesProfile("firefox.exe -profile \"C:\\p\\01001\" -no-remote", @"C:\p\01001"), "Firefox -profile 也能匹配");
            Check(!ProcTools.MatchesProfile("chrome.exe", @"C:\p\01001"), "普通进程不匹配");

            // 浏览器进程枚举（WMI）
            System.Collections.Generic.List<ProcInfo> noMatch = ProcTools.FindBrowsers(@"C:\__no_such_profile__\99999");
            Check(noMatch.Count == 0, "不存在的配置目录没有进程");

            // 结束进程树
            System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c ping -n 30 127.0.0.1");
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
            System.Diagnostics.Process victim = System.Diagnostics.Process.Start(psi);
            System.Threading.Thread.Sleep(400);
            string kerr = ProcTools.KillTree(victim.Id);
            System.Threading.Thread.Sleep(400);
            Check(kerr == null && victim.HasExited, "taskkill 能结束指定进程树");

            // 卸载备份
            string profileDir = Path.Combine(d.Root, "01002");
            Directory.CreateDirectory(profileDir);
            File.WriteAllText(Path.Combine(profileDir, "Cookies"), "x");
            string backupDir = Path.Combine(tmp, "backup");
            Uninstaller.Backup(d, backupDir, true, null);
            Check(File.Exists(Path.Combine(backupDir, "data.json")), "备份包含 data.json");
            Check(File.Exists(Path.Combine(backupDir, "restore-info.txt")), "备份包含恢复说明");
            Check(Directory.Exists(Path.Combine(backupDir, "Profiles", "01002")), "备份包含浏览器数据目录");
            Check(File.Exists(Path.Combine(backupDir, "Profiles", "01002", "Cookies")), "备份文件内容完整");
            Check(File.ReadAllText(Path.Combine(backupDir, "restore-info.txt")).Contains("01002"), "恢复说明含编号映射");

            string backupDir2 = Path.Combine(tmp, "backup2");
            Uninstaller.Backup(d, backupDir2, false, null);
            Check(!Directory.Exists(Path.Combine(backupDir2, "Profiles")), "不勾选时不备份浏览器数据");

            // 浏览器检测
            List<BrowserInfo> found = BrowserFinder.Detect();
            Console.WriteLine("检测到 " + found.Count + " 个浏览器");
            for (int i = 0; i < found.Count; i++)
                Console.WriteLine("   - " + found[i].Name + " " + found[i].Version + " -> " + found[i].Path);
            Check(found.Count >= 0, "浏览器检测无异常");

            // 分类索引分配
            Check(d.NextIndex() == 3, "空闲分类编号 = 03");
            AppData full = new AppData();
            for (int i = 1; i <= 99; i++)
            {
                Category fc = new Category();
                fc.Index = i;
                fc.Name = "c" + i;
                full.Categories.Add(fc);
            }
            Check(full.NextIndex() == 0, "99 个分类后没有空位");

            // 分类内 999 上限
            Category big = full.Categories[0];
            for (int i = 1; i <= 999; i++)
            {
                ProfileConfig bp = new ProfileConfig();
                bp.Seq = i;
                bp.Name = "p" + i;
                big.Configs.Add(bp);
            }
            Check(big.NextSeq() == 0, "999 个配置后没有空位");

            Console.WriteLine();
            Console.WriteLine("通过 " + passes + " 项，失败 " + fails + " 项");
            try { Directory.Delete(tmp, true); } catch { }
            Environment.Exit(fails == 0 ? 0 : 1);
        }
    }
}

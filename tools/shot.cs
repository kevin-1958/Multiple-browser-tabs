using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace MultiBrowser
{
    /// <summary>离线渲染界面用于检查布局（仅开发用）</summary>
    internal static class ShotProgram
    {
        [STAThread]
        private static void Main(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "mbshot");
            Directory.CreateDirectory(outDir);
            Store.DataOverride = Path.Combine(outDir, "data");
            Directory.CreateDirectory(Store.DataOverride);

            Theme.ApplyDpi();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            AppData d = DemoData(outDir);
            Store.Save(d);

            MainForm f = new MainForm();
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(0, 0);
            f.Show();
            Pump();
            Shot(f, Path.Combine(outDir, "main.png"));

            Set(f, "selCat", 1);
            Set(f, "selSeq", 2);
            Call(f, "RefreshAll", null, null);
            Pump();
            Shot(f, Path.Combine(outDir, "selected.png"));

            Call(f, "ShowToast", "已启动「李四号」 · 编号 01002", false);
            Pump();
            foreach (Control tc in f.Controls[0].Controls)
            {
                if (tc is Toast)
                {
                    Console.WriteLine("toast vis=" + tc.Visible + " bounds=" + tc.Bounds + " idx=" + f.Controls[0].Controls.GetChildIndex(tc));
                    tc.Invalidate();
                    tc.Update();
                    tc.Refresh();
                    using (Bitmap tb = new Bitmap(tc.Width, tc.Height))
                    {
                        tc.DrawToBitmap(tb, new Rectangle(0, 0, tc.Width, tc.Height));
                        tb.Save(Path.Combine(outDir, "toast-only.png"), ImageFormat.Png);
                    }
                }
            }
            Shot(f, Path.Combine(outDir, "toast.png"));

            // 分类下拉菜单
            ContextMenuStrip cm = CallRet(f, "BuildCategoryMenu") as ContextMenuStrip;
            if (cm != null)
            {
                cm.Show(new Point(240, 200));
                Pump();
                using (Bitmap mb = new Bitmap(cm.Width, cm.Height))
                {
                    cm.DrawToBitmap(mb, new Rectangle(0, 0, cm.Width, cm.Height));
                    mb.Save(Path.Combine(outDir, "menu-category.png"), ImageFormat.Png);
                }
                Console.WriteLine("saved menu-category.png " + cm.Size);
                cm.Close();
                cm.Dispose();
            }
            else
            {
                Console.WriteLine("menu build failed");
            }
            f.Close();

            // 空状态
            AppData empty = new AppData();
            empty.Root = Store.DefaultRoot;
            Category c = new Category();
            c.Index = 1;
            c.Name = "分类-01";
            empty.Categories.Add(c);
            Store.Save(empty);
            MainForm f2 = new MainForm();
            f2.Show();
            Pump();
            Shot(f2, Path.Combine(outDir, "empty.png"));
            f2.Close();

            // 大量配置（检查横向滚动）
            AppData many = DemoData(outDir);
            Category m = many.Categories[0];
            for (int i = 0; i < 14; i++)
            {
                ProfileConfig p = new ProfileConfig();
                p.Seq = m.Configs.Count + 1;
                p.Name = "账号" + p.Seq;
                p.Dir = Rules.DirFor(many.Root, Rules.Number(m.Index, p.Seq));
                m.Configs.Add(p);
            }
            Store.Save(many);
            MainForm f3 = new MainForm();
            f3.Show();
            Pump();
            Set(f3, "selCat", 1);
            Set(f3, "selSeq", 1);
            Call(f3, "RefreshAll", null, null);
            Pump();
            Shot(f3, Path.Combine(outDir, "many.png"));
            f3.Close();

            // 弹窗
            Store.Save(d);
            NameDialog nd = new NameDialog("新建配置", "新建配置", "配置03001",
                "编号自动分配为 03001\n数据目录：" + Rules.DirFor(d.Root, "03001"), "添加");
            nd.Show();
            Pump();
            Shot(nd, Path.Combine(outDir, "dialog-name.png"));
            nd.Close();

            BrowserDialog bd = new BrowserDialog(d.BrowserPath);
            bd.Show();
            Pump();
            Shot(bd, Path.Combine(outDir, "dialog-browser.png"));
            bd.Close();

            SettingsDialog sd = new SettingsDialog(d.Root, true, false);
            sd.Show();
            Pump();
            Shot(sd, Path.Combine(outDir, "dialog-settings.png"));
            sd.Close();

            ArgsDialog ad = new ArgsDialog("李四号",
                "--user-data-dir=\"C:\\Profiles\\01002\" --no-first-run --no-default-browser-check",
                "--lang=zh-CN --window-size=1280,800");
            ad.Show();
            Pump();
            Shot(ad, Path.Combine(outDir, "dialog-args.png"));
            ad.Close();

            // 样式化的普通右键菜单（模拟配置卡片菜单）
            ContextMenuStrip demoMenu = UiMenu.Create(false);
            demoMenu.Items.Add(new ToolStripMenuItem("启动浏览器"));
            demoMenu.Items.Add(new ToolStripMenuItem("关闭该配置的浏览器"));
            demoMenu.Items.Add(new ToolStripSeparator());
            demoMenu.Items.Add(new ToolStripMenuItem("重命名"));
            demoMenu.Items.Add(new ToolStripMenuItem("启动参数…"));
            demoMenu.Items.Add(new ToolStripMenuItem("打开数据目录"));
            demoMenu.Items.Add(new ToolStripMenuItem("复制启动命令"));
            demoMenu.Items.Add(new ToolStripSeparator());
            demoMenu.Items.Add(new ToolStripMenuItem("删除配置"));
            demoMenu.Show(new Point(200, 200));
            Pump();
            using (Bitmap mb = new Bitmap(demoMenu.Width, demoMenu.Height))
            {
                demoMenu.DrawToBitmap(mb, new Rectangle(0, 0, demoMenu.Width, demoMenu.Height));
                mb.Save(Path.Combine(outDir, "menu-styled.png"), ImageFormat.Png);
            }
            demoMenu.Close();
            demoMenu.Dispose();

            UninstallDialog ud = new UninstallDialog();
            ud.Show();
            Pump();
            Shot(ud, Path.Combine(outDir, "dialog-uninstall.png"));
            ud.Close();


            // 最小尺寸
            MainForm f4 = new MainForm();
            f4.StartPosition = FormStartPosition.Manual;
            f4.Location = new Point(0, 0);
            f4.Show();
            f4.ClientSize = new Size(Theme.S(900), Theme.S(640));
            Pump();
            Set(f4, "selCat", 5);
            Set(f4, "selSeq", 2);
            Call(f4, "RefreshAll", null, null);
            Pump();
            Shot(f4, Path.Combine(outDir, "small.png"));
            f4.Close();

            // 英文界面
            AppData en = DemoData(outDir);
            en.Language = "en";
            Store.Save(en);
            MainForm f5 = new MainForm();
            f5.Show();
            Pump();
            Set(f5, "selCat", 1);
            Set(f5, "selSeq", 2);
            Call(f5, "RefreshAll", null, null);
            Pump();
            Shot(f5, Path.Combine(outDir, "en-selected.png"));
            f5.Close();

            SettingsDialog sd2 = new SettingsDialog(en.Root, true, false);
            sd2.Show();
            Pump();
            Shot(sd2, Path.Combine(outDir, "en-settings.png"));
            sd2.Close();

            ArgsDialog ad2 = new ArgsDialog("李四号",
                "--user-data-dir=\"C:\\Profiles\\01002\" --no-first-run --no-default-browser-check",
                "--lang=zh-CN --window-size=1280,800");
            ad2.Show();
            Pump();
            Shot(ad2, Path.Combine(outDir, "en-args.png"));
            ad2.Close();
            Lang.Current = "zh";
            Store.Save(d);

            Console.WriteLine("OK " + outDir);
        }

        private static void Pump()
        {
            for (int i = 0; i < 6; i++)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(60);
            }
        }

        private static AppData DemoData(string outDir)
        {
            AppData d = new AppData();
            d.Root = Path.Combine(outDir, "Profiles");
            d.BrowserPath = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe";

            string[] names = new string[] { "分类-01", "分类-02", "分类-03", "分类-04", "分类-05",
                                            "分类-06", "分类-07", "分类-08", "分类-09", "分类-10" };
            string[][] cfgNames = new string[][]
            {
                new string[] { "张三号", "李四号", "王五号" },
                new string[] { "店铺A", "店铺B" },
                new string[] { },
                new string[] { "测试1" },
                new string[] { "客服-01", "客服-02", "客服-03" },
                new string[] { },
                new string[] { },
                new string[] { },
                new string[] { },
                new string[] { }
            };

            for (int i = 0; i < names.Length; i++)
            {
                Category c = new Category();
                c.Index = i + 1;
                c.Name = names[i];
                for (int k = 0; k < cfgNames[i].Length; k++)
                {
                    ProfileConfig p = new ProfileConfig();
                    p.Seq = k + 1;
                    p.Name = cfgNames[i][k];
                    p.Dir = Rules.DirFor(d.Root, Rules.Number(c.Index, p.Seq));
                    p.Created = DateTime.Now.Ticks;
                    c.Configs.Add(p);
                }
                d.Categories.Add(c);
            }
            return d;
        }

        private static void Set(object target, string field, object value)
        {
            FieldInfo fi = target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance);
            if (fi != null) fi.SetValue(target, value);
        }

        private static object CallRet(object target, string method)
        {
            MethodInfo mi = target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
            if (mi == null) return null;
            return mi.Invoke(target, null);
        }

        private static void Call(object target, string method, object a1, object a2)
        {
            MethodInfo mi = target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance);
            if (mi == null) { Console.WriteLine("no method " + method); return; }
            object[] ps = mi.GetParameters().Length == 2 ? new object[] { a1, a2 } : new object[] { };
            mi.Invoke(target, ps);
        }

        private static void Shot(Form f, string path)
        {
            using (Bitmap bmp = new Bitmap(f.Width, f.Height))
            {
                f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                bmp.Save(path, ImageFormat.Png);
            }
            Console.WriteLine("saved " + path);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace MultiBrowser
{
    /// <summary>界面级回归测试：模拟点击/右键选中，确认不会“访问已释放的对象”</summary>
    internal static class GuiTest
    {
        private static int fails;
        private static int passes;
        private static MainForm form;

        private static void Check(bool ok, string what)
        {
            if (ok) { passes++; Console.WriteLine("PASS  " + what); }
            else { fails++; Console.WriteLine("FAIL  " + what); }
        }

        private static object Field(string name)
        {
            FieldInfo fi = typeof(MainForm).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            return fi.GetValue(form);
        }

        private static void Call(string name, params object[] args)
        {
            MethodInfo mi = typeof(MainForm).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance);
            mi.Invoke(form, args);
        }

        private static object Call1(string name, object a1)
        {
            MethodInfo mi = typeof(MainForm).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance);
            return mi.Invoke(form, new object[] { a1 });
        }

        private static object CallRet(string name)
        {
            MethodInfo mi = typeof(MainForm).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance);
            return mi.Invoke(form, null);
        }

        /// <summary>检查“不透明 Label 盖住按钮”这类重叠（之前设置窗口的按钮左边就被状态文字挡掉了）</summary>
        private static void CheckOverlaps(Form f, string name)
        {
            int bad = 0;
            foreach (Control c in All(f))
            {
                FlatButton b = c as FlatButton;
                if (b == null) continue;
                foreach (Control o in b.Parent.Controls)
                {
                    if (o == b) continue;
                    Label lb = o as Label;
                    if (lb == null || !lb.Visible) continue;
                    if (lb.BackColor.A != 255) continue;
                    if (lb.Bounds.IntersectsWith(b.Bounds) && lb.Bounds.Width > 0)
                    {
                        bad++;
                        Console.WriteLine("   重叠: " + name + " 的 Label[" + lb.Text.Substring(0, Math.Min(12, lb.Text.Length)) + "] 盖住了按钮[" + b.Text + "]");
                    }
                }
            }
            Check(bad == 0, name + " 没有 Label 盖住按钮");
        }

        private static System.Collections.Generic.IEnumerable<Control> All(Control root)
        {
            foreach (Control c in root.Controls)
            {
                yield return c;
                foreach (Control inner in All(c)) yield return inner;
            }
        }
        private static void Pump()
        {
            for (int i = 0; i < 5; i++)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(30);
            }
        }

        [STAThread]
        private static void Main()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "mbgui_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmp);
            Store.DataOverride = Path.Combine(tmp, "data");
            Directory.CreateDirectory(Store.DataOverride);

            Theme.ApplyDpi();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            AppData d = new AppData();
            d.Root = Path.Combine(tmp, "Profiles");
            d.BrowserPath = "";
            for (int c = 1; c <= 3; c++)
            {
                Category cat = new Category();
                cat.Index = c;
                cat.Name = "分类-0" + c;
                for (int k = 1; k <= 3; k++)
                {
                    ProfileConfig p = new ProfileConfig();
                    p.Seq = k;
                    p.Name = "账号" + c + "" + k;
                    p.Dir = Rules.DirFor(d.Root, Rules.Number(c, k));
                    cat.Configs.Add(p);
                }
                d.Categories.Add(cat);
            }
            Store.Save(d);

            form = new MainForm();
            form.Show();
            Pump();

            HStrip cfgStrip = (HStrip)Field("cfgStrip");
            HStrip catStrip = (HStrip)Field("catStrip");
            Check(cfgStrip.Controls.Count >= 2, "配置卡片已生成");

            // 找到第一张配置卡片
            ConfigTile tile = null;
            for (int i = 0; i < cfgStrip.Controls.Count; i++)
            {
                ConfigTile t = cfgStrip.Controls[i] as ConfigTile;
                if (t != null && t.Config != null) { tile = t; break; }
            }
            Check(tile != null, "找到配置卡片");

            // 模拟左键单击（以前会重建列表，导致后续访问已释放对象）
            bool threw = false;
            try { Call("OnTileClick", tile, EventArgs.Empty); }
            catch (Exception ex) { threw = true; Console.WriteLine("   异常: " + ex.GetType().Name + " " + ex.Message); }
            Check(!threw, "单击配置卡片不抛异常");

            int sel = (int)Field("selSeq");
            Check(sel == tile.Config.Seq, "选中序号正确");

            // 再次单击另一张卡片
            ConfigTile tile2 = null;
            for (int i = 0; i < cfgStrip.Controls.Count; i++)
            {
                ConfigTile t = cfgStrip.Controls[i] as ConfigTile;
                if (t != null && t.Config != null && t != tile) { tile2 = t; break; }
            }
            threw = false;
            try { Call("OnTileClick", tile2, EventArgs.Empty); }
            catch (Exception ex) { threw = true; Console.WriteLine("   异常: " + ex.GetType().Name + " " + ex.Message); }
            Check(!threw, "切换选中不抛异常");
            Check((int)Field("selSeq") == tile2.Config.Seq, "切换后选中序号正确");

            // 模拟重建（删除/新增/刷新会走这里）：旧卡片必须延迟释放
            ConfigTile old = tile2;
            threw = false;
            try { Call("RefreshAll"); }
            catch (Exception ex) { threw = true; Console.WriteLine("   异常: " + ex.GetType().Name + " " + ex.Message); }
            Check(!threw, "刷新列表不抛异常");
            Check(!old.IsDisposed, "刷新后旧卡片不是立刻释放（等事件回调结束再释放）");
            Pump();
            Check(old.IsDisposed, "消息循环空闲后旧卡片已释放");

            // 切换分类
            CategoryChip chip = null;
            for (int i = 0; i < catStrip.Controls.Count; i++)
            {
                CategoryChip c = catStrip.Controls[i] as CategoryChip;
                if (c != null && c.CatIndex == 2) { chip = c; break; }
            }
            threw = false;
            try { Call("OnChipClick", chip, EventArgs.Empty); }
            catch (Exception ex) { threw = true; Console.WriteLine("   异常: " + ex.GetType().Name + " " + ex.Message); }
            Check(!threw, "切换分类不抛异常");
            Check((int)Field("selCat") == 2, "分类选中正确");
            Check(cfgStrip.Controls.Count == 4, "第二分类有 3 张卡片 + 新建卡片");

            // 分类下拉菜单
            object menuObj = CallRet("BuildCategoryMenu");
            ContextMenuStrip cm = menuObj as ContextMenuStrip;
            Check(cm != null, "能构建分类下拉菜单");
            // 3 个分类 + 1 分隔 + 上移/下移 + 1 分隔 + 重命名/删除
            Check(cm != null && cm.Items.Count == 9, "下拉菜单项数量正确");
            if (cm != null) cm.Dispose();

            // 调整顺序：把第一个分类下移一位（用窗体内存里的对象）
            AppData live = (AppData)Field("data");
            Store.Save(live);
            AppData before = Store.Load();
            Category firstCat = live.Categories[0];
            int firstIndex = firstCat.Index;
            Category secondCat = live.Categories[1];
            int firstConfigs = firstCat.Configs.Count;
            threw = false;
            try { Call("MoveCategory", firstCat, 1); }
            catch (Exception ex) { threw = true; Console.WriteLine("   异常: " + ex.GetType().Name + " " + ex.Message); }
            Check(!threw, "分类下移不抛异常");

            AppData after = Store.Load();
            Check(after.Categories[0].Index == secondCat.Index &&
                  after.Categories[1].Index == firstIndex, "顺序已交换并落盘");
            Check(after.Categories[1].Configs.Count == firstConfigs, "下移后配置仍挂在该分类下");
            Check(after.Categories[1].Index == firstIndex, "编号不随顺序变化");

            // 新增：卸载程序按钮 / 帮助按钮 / 卸载弹窗默认值
            FlatButton un = (FlatButton)Field("btnUninstall");
            Check(un != null && un.Text.IndexOf("卸载程序") >= 0, "左下角按钮已改为「卸载程序」");
            FlatButton help = (FlatButton)Field("btnHelp");
            Check(help != null && help.Text == "?", "右下角有帮助按钮");
            UninstallDialog ud = new UninstallDialog();
            Check(ud.DoBackup && ud.BackupProfiles && !ud.DeleteData, "卸载弹窗默认先备份、不删数据");
            Check(ud.BackupPath.Length > 0, "备份目录有默认值");
            ud.Dispose();

            // 中英文切换（重建界面）
            threw = false;
            try { Call1("SetLanguage", Lang.English); }
            catch (Exception ex) { threw = true; Console.WriteLine("   异常: " + ex.GetType().Name + " " + ex.Message); }
            Check(!threw, "切换英文不抛异常");
            Check(form.Text.IndexOf("Multi-Browser") >= 0, "窗口标题已切换为英文: " + form.Text);
            FlatButton addBtn = (FlatButton)Field("btnAddCat");
            Check(addBtn != null && addBtn.Text.IndexOf("New category") >= 0, "按钮文字已切换: " + (addBtn == null ? "" : addBtn.Text));

            threw = false;
            try { Call1("SetLanguage", Lang.Chinese); }
            catch (Exception ex) { threw = true; Console.WriteLine("   异常: " + ex.GetType().Name + " " + ex.Message); }
            Check(!threw, "切回中文不抛异常");
            Check(form.Text.IndexOf("多开浏览器") >= 0, "窗口标题已切回中文");
            Check(Store.Load().Language == Lang.Chinese, "语言选择已保存");

            CheckOverlaps(form, "主窗口");

            // 各弹窗也查一遍
            using (SettingsDialog sd = new SettingsDialog(Store.DefaultRoot, true, false)) CheckOverlaps(sd, "设置");
            using (UninstallDialog ud2 = new UninstallDialog()) CheckOverlaps(ud2, "卸载");
            using (HelpDialog hd = new HelpDialog()) CheckOverlaps(hd, "帮助");
            using (ArgsDialog ad = new ArgsDialog("测试", "--user-data-dir=x", "")) CheckOverlaps(ad, "启动参数");
            using (NameDialog nd = new NameDialog("新建分类", "新建分类", "x", "提示", "创建")) CheckOverlaps(nd, "名称");

            form.Close();
            Console.WriteLine();
            Console.WriteLine("通过 " + passes + " 项，失败 " + fails + " 项");
            try { Directory.Delete(tmp, true); } catch { }
            Environment.Exit(fails == 0 ? 0 : 1);
        }
    }
}

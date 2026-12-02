using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MultiBrowser
{
    /// <summary>虚线“新建配置”卡片</summary>
    internal class NewTile : Control
    {
        private bool hover;

        public NewTile()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            Cursor = Cursors.Hand;
            Size = new Size(Theme.S(96), Theme.S(122));
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = Theme.S(12);
            Theme.FillRound(g, r, radius, hover ? Theme.AccentSoft : Color.FromArgb(250, 251, 254));
            Rectangle rr = new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
            using (GraphicsPath p = Theme.Round(rr, radius))
            using (Pen pen = new Pen(hover ? Theme.Accent : Theme.BorderStrong, 1.2f))
            {
                pen.DashStyle = DashStyle.Dash;
                pen.DashPattern = new float[] { 3f, 2.2f };
                g.DrawPath(pen, p);
            }

            int d = Theme.S(52);
            int cx = (Width - d) / 2;
            int cy = Theme.S(9);
            Color c = hover ? Theme.Accent : Color.FromArgb(150, 160, 178);
            using (Pen pen = new Pen(c, Theme.S(1.8f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                int arm = Theme.S(9);
                g.DrawLine(pen, cx + d / 2 - arm, cy + d / 2, cx + d / 2 + arm, cy + d / 2);
                g.DrawLine(pen, cx + d / 2, cy + d / 2 - arm, cx + d / 2, cy + d / 2 + arm);
            }

            Rectangle t = new Rectangle(Theme.S(4), Theme.S(70), Width - Theme.S(8), Theme.S(22));
            Theme.Draw(g, Lang.T("新建配置"), Theme.NameFont, hover ? Theme.Accent : Theme.Muted, t, Theme.CenterMid);
            Rectangle t2 = new Rectangle(Theme.S(4), Theme.S(92), Width - Theme.S(8), Theme.S(18));
            Theme.Draw(g, hover ? Lang.T("点击添加") : "", Theme.Tiny, Theme.Faint, t2, Theme.CenterMid);
        }
    }

    internal class MainForm : Form
    {
        private AppData data;

        private int selCat = -1;
        private int selSeq = -1;

        private RoundCard card;
        private Label title;
        private Label subtitle;
        private FlatButton btnAddCat;
        private HStrip catStrip;
        private FlatButton btnCatMenu;
        private FlatButton btnSettings;
        private HStrip cfgStrip;
        private DetailCard detail;
        private Panel divider;
        private FlatButton btnUninstall;
        private FlatButton btnImport;
        private FlatButton btnHelp;
        private FlatButton btnExport;
        private BrowserCard browserCard;
        private Toast toast;
        private ToolTip tips;

        public MainForm()
        {
            Text = Lang.T("多开浏览器配置管理器");
            Font = Theme.Base;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Theme.S(1050), Theme.S(690));
            MinimumSize = new Size(Theme.S(900), Theme.S(600));
            BackColor = Theme.Bg;
            Padding = new Padding(Theme.S(12));
            DoubleBuffered = true;
            KeyPreview = true;

            data = Store.Load();
            Lang.Current = data.Language;

            BuildUi();
            LoadDataIntoUi();
        }

        private void BuildUi()
        {
            Text = Lang.T("多开浏览器配置管理器");
            tips = new ToolTip();
            tips.AutoPopDelay = 15000;

            card = new RoundCard();
            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(0);
            card.Radius = 18;
            Controls.Add(card);

            title = new Label();
            title.Text = Lang.T("多开浏览器配置管理器");
            title.Font = Theme.H1;
            title.ForeColor = Theme.Text;
            title.BackColor = Theme.Surface;
            title.AutoSize = false;

            subtitle = new Label();
            subtitle.Text = "";
            subtitle.Font = Theme.Small;
            subtitle.ForeColor = Theme.Muted;
            subtitle.BackColor = Theme.Surface;
            subtitle.AutoSize = false;

            btnAddCat = new FlatButton();
            btnAddCat.Text = Lang.T("＋ 新建分类");
            btnAddCat.Style = BtnStyle.Outline;
            btnAddCat.Font = Theme.Base;
            btnAddCat.Click += delegate { AddCategory(); };

            catStrip = new HStrip();
            catStrip.ItemHeight = Theme.S(36);
            catStrip.IndicatorSpace = Theme.S(16);

            btnCatMenu = new FlatButton();
            btnCatMenu.Text = Lang.T("分类 ▾");
            btnCatMenu.Style = BtnStyle.Outline;
            btnCatMenu.Click += delegate { ShowCategoryMenu(); };
            tips.SetToolTip(btnCatMenu, Lang.T("展开分类列表，可跳转、调整顺序"));

            btnSettings = new FlatButton();
            btnSettings.Text = "\uE713";
            btnSettings.Font = Theme.Glyph;
            btnSettings.Style = BtnStyle.Outline;
            btnSettings.Click += delegate { ShowSettingsMenu(); };
            tips.SetToolTip(btnSettings, Lang.T("更多设置"));

            cfgStrip = new HStrip();
            cfgStrip.ItemHeight = Theme.S(122);
            cfgStrip.IndicatorSpace = Theme.S(16);
            cfgStrip.Gap = Theme.S(12);

            detail = new DetailCard();

            divider = new Panel();
            divider.BackColor = Theme.Border;

            btnUninstall = new FlatButton();
            btnUninstall.Text = Lang.T("卸载程序");
            btnUninstall.Style = BtnStyle.Danger;
            btnUninstall.Click += delegate { UninstallProgram(); };
            tips.SetToolTip(btnUninstall, Lang.T("卸载本程序（可先备份配置和浏览器数据）"));

            btnHelp = new FlatButton();
            btnHelp.Text = "?";
            btnHelp.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
            btnHelp.Style = BtnStyle.Outline;
            btnHelp.Click += delegate { ShowHelp(); };
            tips.SetToolTip(btnHelp, Lang.T("帮助：这个程序怎么用"));

            btnImport = new FlatButton();
            btnImport.Text = Lang.T("导入");
            btnImport.Style = BtnStyle.Outline;
            btnImport.Click += delegate { DoImport(); };

            btnExport = new FlatButton();
            btnExport.Text = Lang.T("导出");
            btnExport.Style = BtnStyle.Outline;
            btnExport.Click += delegate { DoExport(); };

            browserCard = new BrowserCard();
            browserCard.Click += delegate { ChooseBrowser(); };
            tips.SetToolTip(browserCard, Lang.T("点击选择用于多开的浏览器"));

            toast = new Toast();

            card.Controls.Add(title);
            card.Controls.Add(subtitle);
            card.Controls.Add(btnAddCat);
            card.Controls.Add(catStrip);
            card.Controls.Add(btnCatMenu);
            card.Controls.Add(btnSettings);
            card.Controls.Add(cfgStrip);
            card.Controls.Add(detail);
            card.Controls.Add(divider);
            card.Controls.Add(btnUninstall);
            card.Controls.Add(btnImport);
            card.Controls.Add(btnExport);
            card.Controls.Add(btnHelp);
            card.Controls.Add(browserCard);
            card.Controls.Add(toast);

            card.Resize += delegate { LayoutAll(); };

            detail.BtnLaunch.Click += delegate { LaunchSelected(); };
            detail.BtnFolder.Click += delegate { OpenSelectedFolder(); };
            detail.BtnCopy.Click += delegate { CopySelectedCommand(); };

            KeyDown += OnKeyDown;

            LayoutAll();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            LayoutAll();
            if (!string.IsNullOrEmpty(Store.FallbackNote)) ShowToast(Store.FallbackNote, true);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutAll();
        }

        private void LayoutAll()
        {
            if (card == null) return;
            int W = card.ClientSize.Width;
            int H = card.ClientSize.Height;
            if (W < 100 || H < 100) return;

            int pad = Theme.S(26);
            int titleY = Theme.S(18);
            title.SetBounds(pad, titleY, W - pad * 2, Theme.S(28));
            subtitle.SetBounds(pad, titleY + Theme.S(28), W - pad * 2, Theme.S(18));

            int catY = titleY + Theme.S(66);
            int btnH = Theme.S(38);
            int addW = Theme.S(114);
            int setW = Theme.S(40);
            int menuW = Theme.S(84);

            btnAddCat.SetBounds(pad, catY, addW, btnH);
            btnSettings.SetBounds(W - pad - setW, catY, setW, btnH);
            btnCatMenu.SetBounds(btnSettings.Left - Theme.S(8) - menuW, catY, menuW, btnH);
            catStrip.SetBounds(pad + addW + Theme.S(12), catY - Theme.S(1),
                               btnCatMenu.Left - Theme.S(10) - (pad + addW + Theme.S(12)), Theme.S(52));

            int cfgY = catY + Theme.S(54);
            int tileH = Theme.S(122);
            cfgStrip.SetBounds(pad, cfgY, W - pad * 2, tileH + Theme.S(16));

            int bottomH = Theme.S(64);
            int bottomY = H - bottomH;
            int detailY = cfgY + tileH + Theme.S(26);
            int detailH = bottomY - detailY - Theme.S(14);
            if (detailH < Theme.S(120)) detailH = Theme.S(120);
            detail.SetBounds(pad, detailY, W - pad * 2, detailH);

            divider.SetBounds(pad, bottomY, W - pad * 2, 1);

            btnUninstall.SetBounds(pad, bottomY + Theme.S(15), Theme.S(92), Theme.S(34));
            btnHelp.SetBounds(W - pad - Theme.S(36), bottomY + Theme.S(14), Theme.S(36), Theme.S(36));
            btnExport.SetBounds(btnHelp.Left - Theme.S(10) - Theme.S(76), bottomY + Theme.S(15), Theme.S(76), Theme.S(34));
            btnImport.SetBounds(btnExport.Left - Theme.S(10) - Theme.S(76), bottomY + Theme.S(15), Theme.S(76), Theme.S(34));
            browserCard.SetBounds((W - browserCard.Width) / 2, bottomY + Theme.S(8),
                                  browserCard.Width, Theme.S(48));

            if (toast.Visible) PositionToast();
        }

        private void PositionToast()
        {
            int W = card.ClientSize.Width;
            int H = card.ClientSize.Height;
            toast.Left = (W - toast.Width) / 2;
            toast.Top = H - Theme.S(64) - toast.Height - Theme.S(14);
        }

        private void ShowToast(string text, bool error)
        {
            toast.Show(text, error);
            PositionToast();
        }

        // ---------------- 数据 -> 界面 ----------------

        private void LoadDataIntoUi()
        {
            if (data.Categories.Count == 0)
            {
                Category c = new Category();
                c.Index = 1;
                c.Name = Lang.T("分类-1");
                data.Categories.Add(c);
                Store.Save(data);
            }
            if (selCat < 0 || data.Find(selCat) == null)
            {
                selCat = data.Categories[0].Index;
                selSeq = -1;
            }
            RefreshAll();
        }

        private Category CurrentCat
        {
            get { return data.Find(selCat); }
        }

        private ProfileConfig CurrentCfg
        {
            get
            {
                Category c = CurrentCat;
                return c == null ? null : c.Find(selSeq);
            }
        }

        private void RefreshAll()
        {
            RebuildCategories();
            RebuildConfigs();
            UpdateDetail();
            UpdateBrowserCard();
            UpdateSubtitle();
        }

        private void UpdateSubtitle()
        {
            string mode = ProcessLaunch.IsElevated ? Lang.T("管理员模式 · ") : "";
            subtitle.Text = string.Format(Lang.T("{0} 个分类 · {1} 个配置 · {2}环境目录 {3}"),
                data.Categories.Count, data.TotalConfigs(), mode, data.Root);
        }

        private void UpdateBrowserCard()
        {
            if (string.IsNullOrEmpty(data.BrowserPath) || !File.Exists(data.BrowserPath))
            {
                browserCard.BrowserName = Lang.T("未选择");
                browserCard.BrowserVersion = "";
            }
            else
            {
                BrowserInfo bi = new BrowserInfo();
                bi.Name = BrowserFinder.NameOf(data.BrowserPath);
                bi.Path = data.BrowserPath;
                browserCard.BrowserName = bi.Name;
                browserCard.BrowserVersion = bi.Version;
            }
            browserCard.Invalidate();
        }

        private void RebuildCategories()
        {
            List<Control> items = new List<Control>();
            CategoryChip selectedChip = null;
            for (int i = 0; i < data.Categories.Count; i++)
            {
                Category cat = data.Categories[i];
                CategoryChip chip = new CategoryChip();
                chip.Text = cat.Name;
                chip.CatIndex = cat.Index;
                chip.Selected = (cat.Index == selCat);
                chip.Fit();
                chip.Click += OnChipClick;
                chip.MouseUp += OnChipMouseUp;
                items.Add(chip);
                if (chip.Selected) selectedChip = chip;
            }
            catStrip.SetItems(items);
            if (selectedChip != null) catStrip.EnsureVisible(selectedChip);
        }

        private void RebuildConfigs()
        {
            List<Control> items = new List<Control>();
            Category cat = CurrentCat;
            ConfigTile selectedTile = null;

            NewTile nt = new NewTile();
            nt.Click += delegate { AddConfig(); };
            items.Add(nt);

            if (cat != null)
            {
                if (cat.Find(selSeq) == null) selSeq = -1;
                for (int i = 0; i < cat.Configs.Count; i++)
                {
                    ProfileConfig p = cat.Configs[i];
                    ConfigTile tile = new ConfigTile();
                    tile.Config = p;
                    tile.NumberText = cat.NumberOf(p);
                    tile.Selected = (p.Seq == selSeq);
                    tile.Click += OnTileClick;
                    tile.DoubleClick += OnTileDoubleClick;
                    tile.MouseUp += OnTileMouseUp;
                    items.Add(tile);
                    if (tile.Selected) selectedTile = tile;
                }
            }
            cfgStrip.SetItems(items);
            if (selectedTile != null) cfgStrip.EnsureVisible(selectedTile);
        }

        private void UpdateDetail()
        {
            Category cat = CurrentCat;
            ProfileConfig p = CurrentCfg;
            detail.Config = p;
            detail.Owner = cat;
            detail.NumberText = (p == null || cat == null) ? "" : cat.NumberOf(p);
            detail.BrowserName = data.BrowserPath;
            detail.BrowserPath = data.BrowserPath;
            detail.ExtraArgs = (p == null) ? "" : p.ExtraArgs;
            bool has = p != null;
            detail.BtnLaunch.Enabled = has;
            detail.BtnFolder.Enabled = has;
            detail.BtnCopy.Enabled = has;
            detail.Invalidate();
        }

        private void SelectCategory(int index)
        {
            if (selCat == index) return;
            selCat = index;
            selSeq = -1;
            // 就地更新标签选中态：不重建标签，因为它可能正在处理自己的点击事件
            for (int i = 0; i < catStrip.Controls.Count; i++)
            {
                CategoryChip c = catStrip.Controls[i] as CategoryChip;
                if (c == null) continue;
                bool on = (c.CatIndex == index);
                if (c.Selected != on) { c.Selected = on; c.Invalidate(); }
            }
            RebuildConfigs();
            UpdateDetail();
        }

        /// <summary>就地切换选中配置，避免重建导致当前控件被释放</summary>
        private void SelectConfig(int seq, bool ensureVisible)
        {
            selSeq = seq;
            for (int i = 0; i < cfgStrip.Controls.Count; i++)
            {
                ConfigTile t = cfgStrip.Controls[i] as ConfigTile;
                if (t == null || t.Config == null) continue;
                bool on = (t.Config.Seq == seq);
                if (t.Selected != on) { t.Selected = on; t.Invalidate(); }
                if (on && ensureVisible) cfgStrip.EnsureVisible(t);
            }
            UpdateDetail();
        }

        // ---------------- 事件 ----------------

        private void OnChipClick(object sender, EventArgs e)
        {
            CategoryChip chip = sender as CategoryChip;
            if (chip == null) return;
            SelectCategory(chip.CatIndex);
        }

        private void OnChipMouseUp(object sender, MouseEventArgs e)
        {
            CategoryChip chip = sender as CategoryChip;
            if (chip == null || e.Button != MouseButtons.Right) return;
            Category cat = data.Find(chip.CatIndex);
            if (cat == null) return;
            SelectCategory(cat.Index);

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = Theme.Base;

            int pos = data.Categories.IndexOf(cat);
            ToolStripMenuItem up = new ToolStripMenuItem(Lang.T("上移"));
            up.Enabled = pos > 0;
            up.Click += delegate { MoveCategory(cat, -1); };
            ToolStripMenuItem down = new ToolStripMenuItem(Lang.T("下移"));
            down.Enabled = pos >= 0 && pos < data.Categories.Count - 1;
            down.Click += delegate { MoveCategory(cat, 1); };

            ToolStripMenuItem rename = new ToolStripMenuItem(Lang.T("重命名分类"));
            rename.Click += delegate { RenameCategory(cat); };
            ToolStripMenuItem del = new ToolStripMenuItem(Lang.T("删除分类"));
            del.Click += delegate { DeleteCategory(cat); };

            menu.Items.Add(up);
            menu.Items.Add(down);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(rename);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(del);
            menu.Show(Cursor.Position);
        }

        private void OnTileClick(object sender, EventArgs e)
        {
            ConfigTile tile = sender as ConfigTile;
            if (tile == null || tile.Config == null) return;
            if (selSeq == tile.Config.Seq) return;
            SelectConfig(tile.Config.Seq, false);
        }

        private void OnTileDoubleClick(object sender, EventArgs e)
        {
            ConfigTile tile = sender as ConfigTile;
            if (tile == null || tile.Config == null) return;
            SelectConfig(tile.Config.Seq, false);
            LaunchSelected();
        }

        private void OnTileMouseUp(object sender, MouseEventArgs e)
        {
            ConfigTile tile = sender as ConfigTile;
            if (tile == null || tile.Config == null || e.Button != MouseButtons.Right) return;

            Category cat = CurrentCat;
            ProfileConfig cfg = tile.Config;
            SelectConfig(cfg.Seq, false);

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = Theme.Base;

            ToolStripMenuItem run = new ToolStripMenuItem(Lang.T("启动浏览器"));
            run.Click += delegate { LaunchSelected(); };
            ToolStripMenuItem close = new ToolStripMenuItem(Lang.T("关闭该配置的浏览器"));
            close.Click += delegate { CloseProfileBrowser(cfg); };
            ToolStripMenuItem rename = new ToolStripMenuItem(Lang.T("重命名"));
            rename.Click += delegate { RenameConfig(cat, cfg); };
            ToolStripMenuItem args = new ToolStripMenuItem(Lang.T("启动参数…"));
            args.Click += delegate { EditArgs(cfg); };
            ToolStripMenuItem folder = new ToolStripMenuItem(Lang.T("打开数据目录"));
            folder.Click += delegate { OpenFolder(cfg.Dir); };
            ToolStripMenuItem copy = new ToolStripMenuItem(Lang.T("复制启动命令"));
            copy.Click += delegate { CopySelectedCommand(); };
            ToolStripMenuItem del = new ToolStripMenuItem(Lang.T("删除配置"));
            del.Click += delegate { DeleteConfig(cat, cfg, true); };

            menu.Items.Add(run);
            menu.Items.Add(close);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(rename);
            menu.Items.Add(args);
            menu.Items.Add(folder);
            menu.Items.Add(copy);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(del);
            menu.Show(Cursor.Position);
        }

        /// <summary>编辑该配置的附加启动参数</summary>
        private void EditArgs(ProfileConfig cfg)
        {
            if (cfg == null) return;
            string exe = string.IsNullOrEmpty(data.BrowserPath) ? "chrome.exe" : data.BrowserPath;
            string head = BrowserFinder.IsFirefox(exe)
                ? string.Format("-profile \"{0}\" -no-remote", cfg.Dir)
                : string.Format("--user-data-dir=\"{0}\" --no-first-run --no-default-browser-check", cfg.Dir);
            using (ArgsDialog dlg = new ArgsDialog(cfg.Name, head, cfg.ExtraArgs))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                cfg.ExtraArgs = dlg.Args;
                Store.Save(data);
                UpdateDetail();
                ShowToast(cfg.ExtraArgs.Length == 0 ? Lang.T("已清空附加参数") : Lang.T("已保存启动参数"), false);
            }
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.N && e.Shift)
            {
                AddCategory();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.N)
            {
                AddConfig();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter && !e.Control && !e.Alt)
            {
                LaunchSelected();
                e.Handled = true;
            }
        }

        // ---------------- 分类增删改 ----------------

        private void AddCategory()
        {
            int idx = data.NextIndex();
            if (idx == 0)
            {
                ShowToast(Lang.T("分类已达上限（99 个），请先删除不需要的分类"), true);
                return;
            }
            string def = Lang.T("分类-") + idx.ToString("D2");
            string hint = string.Format(Lang.T("分类最多 99 个，编号自动分配为 {0}；其下配置编号将以 {0} 开头。"), idx.ToString("D2"));
            using (NameDialog dlg = new NameDialog(Lang.T("新建分类"), Lang.T("新建分类"), def, hint, Lang.T("创建")))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                Category c = new Category();
                c.Index = idx;
                c.Name = dlg.Value;
                data.Categories.Add(c);
                selCat = c.Index;
                selSeq = -1;
                Store.Save(data);
                RefreshAll();
                ShowToast(string.Format(Lang.T("已创建「{0}」（编号 {1}）"), c.Name, idx.ToString("D2")), false);
            }
        }

        private void RenameCategory(Category cat)
        {
            using (NameDialog dlg = new NameDialog(Lang.T("重命名分类"), Lang.T("重命名分类"), cat.Name,
                       string.Format(Lang.T("分类编号 {0} 保持不变。"), cat.Index.ToString("D2")), Lang.T("保存")))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                cat.Name = dlg.Value;
                Store.Save(data);
                RefreshAll();
                ShowToast(Lang.T("分类已重命名"), false);
            }
        }

        private void DeleteCategory(Category cat)
        {
            int n = cat.Configs.Count;
            string msg = string.Format(Lang.T("删除分类「{0}」及其 {1} 个配置。\n\n是：同时删除这 {1} 个配置的浏览器数据目录\n否：只从列表中删除，保留数据目录\n取消：返回"), cat.Name, n);
            DialogResult r = MessageBox.Show(this, msg, Lang.T("删除分类"), MessageBoxButtons.YesNoCancel,
                                             MessageBoxIcon.Warning, MessageBoxDefaultButton.Button3);
            if (r == DialogResult.Cancel) return;

            if (r == DialogResult.Yes)
            {
                for (int i = 0; i < cat.Configs.Count; i++)
                {
                    Store.DeleteProfileData(cat.Configs[i]);
                }
            }
            data.Categories.Remove(cat);
            selCat = -1;
            selSeq = -1;
            if (data.Categories.Count > 0) selCat = data.Categories[0].Index;
            Store.Save(data);
            RefreshAll();
            ShowToast(Lang.T("分类已删除"), false);
        }

        /// <summary>点「分类 ▾」弹出的下拉菜单</summary>
        private void ShowCategoryMenu()
        {
            ContextMenuStrip menu = BuildCategoryMenu();
            menu.Show(btnCatMenu, new Point(0, btnCatMenu.Height));
        }

        /// <summary>分类下拉菜单：跳转 + 调整顺序 + 重命名/删除</summary>
        internal ContextMenuStrip BuildCategoryMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = Theme.Base;

            for (int i = 0; i < data.Categories.Count; i++)
            {
                Category c = data.Categories[i];
                Category captured = c;
                ToolStripMenuItem item = new ToolStripMenuItem(
                    string.Format("{0}   {1}", c.Index.ToString("D2"), c.Name));
                item.Checked = (c.Index == selCat);
                item.Click += delegate { SelectCategory(captured.Index); };
                menu.Items.Add(item);
            }

            menu.Items.Add(new ToolStripSeparator());

            Category cur = CurrentCat;
            int pos = cur == null ? -1 : data.Categories.IndexOf(cur);
            ToolStripMenuItem up = new ToolStripMenuItem(Lang.T("当前分类上移"));
            up.Enabled = pos > 0;
            up.Click += delegate { MoveCategory(cur, -1); };
            ToolStripMenuItem down = new ToolStripMenuItem(Lang.T("当前分类下移"));
            down.Enabled = cur != null && pos < data.Categories.Count - 1;
            down.Click += delegate { MoveCategory(cur, 1); };
            menu.Items.Add(up);
            menu.Items.Add(down);

            menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem rename = new ToolStripMenuItem(Lang.T("重命名当前分类"));
            rename.Enabled = cur != null;
            rename.Click += delegate { if (cur != null) RenameCategory(cur); };
            ToolStripMenuItem del = new ToolStripMenuItem(Lang.T("删除当前分类"));
            del.Enabled = cur != null;
            del.Click += delegate { if (cur != null) DeleteCategory(cur); };
            menu.Items.Add(rename);
            menu.Items.Add(del);

            return menu;
        }

        /// <summary>调整分类显示顺序：编号与已有配置的数据目录都保持不变</summary>
        private void MoveCategory(Category cat, int delta)
        {
            if (cat == null) return;
            int i = data.Categories.IndexOf(cat);
            int j = i + delta;
            if (i < 0 || j < 0 || j >= data.Categories.Count) return;
            data.Categories.RemoveAt(i);
            data.Categories.Insert(j, cat);
            Store.Save(data);
            RefreshAll();
            ShowToast(string.Format(Lang.T("「{0}」已{1}"), cat.Name, delta < 0 ? Lang.T("上移") : Lang.T("下移")), false);
        }
        // ---------------- 配置增删改 ----------------

        private void AddConfig()
        {
            Category cat = CurrentCat;
            if (cat == null)
            {
                ShowToast(Lang.T("请先创建一个分类"), true);
                return;
            }
            int seq = cat.NextSeq();
            if (seq == 0)
            {
                ShowToast(Lang.T("当前分类的配置已达上限（999 个）"), true);
                return;
            }
            string number = Rules.Number(cat.Index, seq);
            string def = Lang.T("配置") + number;
            string hint = string.Format(Lang.T("编号自动分配为 {0}\n数据目录：{1}"), number,
                                        Rules.DirFor(data.Root, number));
            using (NameDialog dlg = new NameDialog(Lang.T("新建配置"), Lang.T("新建配置"), def, hint, Lang.T("添加")))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                ProfileConfig p = Store.CreateConfig(data, cat, dlg.Value);
                if (p == null)
                {
                    ShowToast(Lang.T("当前分类的配置已达上限（999 个）"), true);
                    return;
                }
                selSeq = p.Seq;
                Store.Save(data);
                RefreshAll();
                ShowToast(string.Format(Lang.T("已添加「{0}」（编号 {1}）"), p.Name, number), false);
            }
        }

        private void RenameConfig(Category cat, ProfileConfig p)
        {
            if (cat == null || p == null) return;
            using (NameDialog dlg = new NameDialog(Lang.T("重命名配置"), Lang.T("重命名配置"), p.Name,
                       string.Format(Lang.T("编号 {0} 与数据目录保持不变。"), cat.NumberOf(p)), Lang.T("保存")))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                p.Name = dlg.Value;
                Store.Save(data);
                RefreshAll();
                ShowToast(Lang.T("配置已重命名"), false);
            }
        }

        private void DeleteConfig(Category cat, ProfileConfig p, bool askData)
        {
            if (cat == null || p == null) return;
            bool removeData = false;
            if (askData)
            {
                string msg = string.Format(Lang.T("删除配置「{0}」（编号 {1}）。\n\n是：同时删除浏览器数据目录\n{2}\n否：只删除列表项"), 
                                           p.Name, cat.NumberOf(p), p.Dir);
                DialogResult r = MessageBox.Show(this, msg, Lang.T("删除配置"), MessageBoxButtons.YesNoCancel,
                                                 MessageBoxIcon.Warning, MessageBoxDefaultButton.Button3);
                if (r == DialogResult.Cancel) return;
                removeData = (r == DialogResult.Yes);
            }
            if (removeData) Store.DeleteProfileData(p);
            cat.Configs.Remove(p);
            if (selSeq == p.Seq) selSeq = -1;
            Store.Save(data);
            RefreshAll();
            ShowToast(removeData ? Lang.T("配置已删除（含数据目录）") : Lang.T("配置已删除"), false);
        }

        private void UninstallSelected()
        {
            Category cat = CurrentCat;
            ProfileConfig p = CurrentCfg;
            if (cat == null || p == null)
            {
                ShowToast(Lang.T("请先选择一个配置"), true);
                return;
            }
            string msg = string.Format(Lang.T("卸载「{0}」（编号 {1}）？\n\n将同时删除它的浏览器数据目录：\n{2}\n\n此操作不可恢复。"),
                        p.Name, cat.NumberOf(p), p.Dir);
            if (MessageBox.Show(this, msg, Lang.T("卸载配置"), MessageBoxButtons.OKCancel,
                                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.OK)
                return;
            Store.DeleteProfileData(p);
            cat.Configs.Remove(p);
            selSeq = -1;
            Store.Save(data);
            RefreshAll();
            ShowToast(string.Format(Lang.T("已卸载「{0}」"), p.Name), false);
        }

        // ---------------- 卸载 / 帮助 ----------------

        /// <summary>卸载本程序（可先备份数据）</summary>
        private void UninstallProgram()
        {
            using (UninstallDialog dlg = new UninstallDialog())
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                RunUninstall(dlg.DoBackup, dlg.BackupProfiles, dlg.DeleteData, dlg.BackupPath);
            }
        }

        private void RunUninstall(bool backup, bool backupProfiles, bool deleteData, string dest)
        {
            bool failed = false;
            using (ProgressForm pf = new ProgressForm(Lang.T("正在卸载…")))
            {
                pf.Show(this);
                Application.DoEvents();
                try
                {
                    if (backup)
                    {
                        pf.Status(Lang.T("正在备份配置…"));
                        Uninstaller.Backup(data, dest, backupProfiles,
                            delegate(string s) { pf.Status(s); });
                    }
                    pf.Status(Lang.T("正在清理快捷方式和卸载信息…"));
                    Uninstaller.RemoveShortcuts();
                    Uninstaller.RemoveRegistry();
                    if (deleteData)
                    {
                        pf.Status(Lang.T("正在删除本机数据…"));
                        Uninstaller.DeleteData(data);
                    }
                    pf.Status(Lang.T("正在删除程序文件…"));
                    Uninstaller.ScheduleSelfDelete();
                }
                catch (Exception ex)
                {
                    failed = true;
                    MessageBox.Show(this, Lang.T("卸载时出错：") + ex.Message, Lang.T("卸载本程序"),
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                finally
                {
                    if (!pf.IsDisposed) pf.Close();
                }
            }
            if (failed) return;

            string done = backup
                ? string.Format(Lang.T("已备份到 {0}，程序将退出并删除自身。"), dest)
                : Lang.T("程序将退出并删除自身文件。");
            MessageBox.Show(this, done, Lang.T("卸载本程序"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
            Application.Exit();
        }

        /// <summary>帮助说明</summary>
        private void ShowHelp()
        {
            using (HelpDialog dlg = new HelpDialog())
            {
                dlg.ShowDialog(this);
            }
        }
        // ---------------- 启动 ----------------

        private void LaunchSelected()
        {
            Category cat = CurrentCat;
            ProfileConfig p = CurrentCfg;
            if (cat == null || p == null)
            {
                ShowToast(Lang.T("请先选择一个配置"), true);
                return;
            }
            if (string.IsNullOrEmpty(data.BrowserPath) || !File.Exists(data.BrowserPath))
            {
                if (!ChooseBrowser()) return;
            }
            if (!PrepareLaunch(p, cat)) return;

            int pid;
            bool deElevated;
            string err = BrowserFinder.Launch(data.BrowserPath, p.Dir, p.ExtraArgs, out pid, out deElevated);
            if (err != null)
            {
                ShowToast(Lang.T("启动失败：") + err, true);
                return;
            }
            if (!deElevated && pid > 0)
            {
                p.LastPid = pid;
                p.LastPidStart = StartTicksOf(pid);
                Store.Save(data);
            }
            ShowToast(string.Format(Lang.T("已启动「{0}」 · 编号 {1}"), p.Name, cat.NumberOf(p)), false);
        }

        private static long StartTicksOf(int pid)
        {
            try
            {
                using (Process p = Process.GetProcessById(pid))
                {
                    return p.StartTime.ToUniversalTime().Ticks;
                }
            }
            catch { return 0; }
        }

        /// <summary>
        /// 启动前的进程处理。
        /// 默认只处理“本配置自己的”浏览器进程（命令行带本配置目录，或本程序记录过的 PID），
        /// 绝不按进程名一刀切；只有用户显式打开“关闭所有浏览器”才会动全部。
        /// </summary>
        private bool PrepareLaunch(ProfileConfig cfg, Category cat)
        {
            if (data.KillAllBeforeLaunch)
            {
                List<ProcInfo> all = ProcTools.FindBrowsers(null);
                if (all.Count == 0) return true;
                string msg = string.Format(Lang.T("检测到 {0} 个浏览器进程正在运行（包括你平时自己用的）。\n\n启动前全部关闭吗？未保存的网页会丢失。"), all.Count);
                if (MessageBox.Show(this, msg, Lang.T("启动前关闭浏览器"), MessageBoxButtons.YesNoCancel,
                                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return false;

                string err;
                int n = ProcTools.KillAll(all, out err);
                ShowToast(string.Format(Lang.T("已关闭 {0} 个浏览器进程"), n), err != null);
                return true;
            }

            if (!data.KillOwnBeforeLaunch) return true;

            List<ProcInfo> mine = ProcTools.FindForProfile(cfg);
            if (mine.Count == 0) return true;

            string m = string.Format(Lang.T("配置「{0}」（编号 {1}）的浏览器还在运行，共 {2} 个进程。\n\n要关闭它再重新启动吗？\n只关闭这个配置的进程，不影响你日常使用的浏览器。"),
                cfg.Name, cat.NumberOf(cfg), mine.Count);
            if (MessageBox.Show(this, m, Lang.T("该配置正在运行"), MessageBoxButtons.YesNo,
                                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return false;

            string err2;
            int killed = ProcTools.KillAll(mine, out err2);
            cfg.LastPid = 0;
            cfg.LastPidStart = 0;
            Store.Save(data);
            ShowToast(string.Format(Lang.T("已关闭该配置的 {0} 个浏览器进程"), killed), err2 != null);
            return true;
        }

        /// <summary>右键菜单：关闭该配置的浏览器</summary>
        private void CloseProfileBrowser(ProfileConfig cfg)
        {
            if (cfg == null) return;
            List<ProcInfo> mine = ProcTools.FindForProfile(cfg);
            if (mine.Count == 0)
            {
                ShowToast(Lang.T("该配置的浏览器没有在运行"), false);
                return;
            }
            string msg = string.Format(Lang.T("关闭配置「{0}」的 {1} 个浏览器进程？\n未保存的网页会丢失。"),
                                       cfg.Name, mine.Count);
            if (MessageBox.Show(this, msg, Lang.T("关闭该配置的浏览器"), MessageBoxButtons.OKCancel,
                                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.OK)
                return;
            string err;
            int n = ProcTools.KillAll(mine, out err);
            cfg.LastPid = 0;
            cfg.LastPidStart = 0;
            Store.Save(data);
            ShowToast(string.Format(Lang.T("已关闭 {0} 个进程"), n), err != null);
        }

        private void OpenSelectedFolder()
        {
            ProfileConfig p = CurrentCfg;
            if (p == null) return;
            OpenFolder(p.Dir);
        }

        private void OpenFolder(string dir)
        {
            try
            {
                if (string.IsNullOrEmpty(dir)) return;
                Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch (Exception ex)
            {
                ShowToast(Lang.T("打开目录失败：") + ex.Message, true);
            }
        }

        private void CopySelectedCommand()
        {
            Category cat = CurrentCat;
            ProfileConfig p = CurrentCfg;
            if (cat == null || p == null) return;
            string exe = string.IsNullOrEmpty(data.BrowserPath) ? "chrome.exe" : data.BrowserPath;
            string cmd = "\"" + exe + "\" " + BrowserFinder.ArgumentsFor(exe, p.Dir, p.ExtraArgs);
            try
            {
                Clipboard.SetText(cmd);
                ShowToast(Lang.T("启动命令已复制到剪贴板"), false);
            }
            catch (Exception ex)
            {
                ShowToast(Lang.T("复制失败：") + ex.Message, true);
            }
        }

        // ---------------- 浏览器 ----------------

        /// <summary>切换界面语言：保存后重建整个界面</summary>
        private void SetLanguage(string code)
        {
            data.Language = code;
            Lang.Current = code;
            Store.Save(data);
            RebuildUi();
            ShowToast(Lang.IsEnglish ? "Language: English" : "语言：中文", false);
        }

        private void RebuildUi()
        {
            SuspendLayout();
            Controls.Clear();
            if (card != null)
            {
                card.Dispose();
                card = null;
            }
            if (tips != null)
            {
                tips.Dispose();
                tips = null;
            }
            BuildUi();
            RefreshAll();
            ResumeLayout();
            LayoutAll();
        }

        private bool ChooseBrowser()
        {
            using (BrowserDialog dlg = new BrowserDialog(data.BrowserPath))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                data.BrowserPath = dlg.ChosenPath;
                Store.Save(data);
                UpdateBrowserCard();
                UpdateDetail();
                ShowToast(string.Format(Lang.T("已选择 {0}"), BrowserFinder.NameOf(data.BrowserPath)), false);
                return true;
            }
        }

        private void ShowSettingsMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = Theme.Base;

            // 语言切换（语言名本身不翻译）
            ToolStripMenuItem lang = new ToolStripMenuItem(Lang.IsEnglish ? "中文 (Chinese)" : "English");
            lang.Click += delegate { SetLanguage(Lang.IsEnglish ? Lang.Chinese : Lang.English); };
            menu.Items.Add(lang);
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem root = new ToolStripMenuItem(Lang.T("数据目录设置…"));
            root.Click += delegate
            {
                using (SettingsDialog dlg = new SettingsDialog(data.Root, data.KillOwnBeforeLaunch, data.KillAllBeforeLaunch))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    data.Root = dlg.RootPath;
                    data.KillOwnBeforeLaunch = dlg.KillOwn;
                    data.KillAllBeforeLaunch = dlg.KillAll;
                    Store.Save(data);
                    UpdateSubtitle();
                    ShowToast(Lang.T("设置已保存"), false);
                }
            };

            ToolStripMenuItem open = new ToolStripMenuItem(Lang.T("打开数据根目录"));
            open.Click += delegate { OpenFolder(data.Root); };

            ToolStripMenuItem detect = new ToolStripMenuItem(Lang.T("重新检测浏览器"));
            detect.Click += delegate { ChooseBrowser(); };

            ToolStripMenuItem about = new ToolStripMenuItem(Lang.T("关于"));
            about.Click += delegate
            {
                MessageBox.Show(this, string.Format(
                    Lang.T("多开浏览器配置管理器 {0}\n\n每个配置使用独立的 --user-data-dir 启动浏览器，\n实现同一台电脑上多个账号同时在线。\n\n编号规则：分类 01-99 + 配置 001-999\n例如第 1 个分类下第 1 个配置 = 01001\n\n数据文件：{1}"),
                    Application.ProductVersion, Store.DataFile),
                    Lang.T("关于"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            menu.Items.Add(root);
            menu.Items.Add(open);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(detect);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(about);
            menu.Show(btnSettings, new Point(0, btnSettings.Height));
        }

        // ---------------- 导入导出 ----------------

        private void DoExport()
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = Lang.T("导出配置");
                dlg.Filter = Lang.T("配置文件 (*.json)|*.json");
                dlg.FileName = Lang.T("多开浏览器配置_") + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".json";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dlg.FileName, Store.Serialize(data), new UTF8Encoding(false));
                    ShowToast(string.Format(Lang.T("已导出到 {0}"), Path.GetFileName(dlg.FileName)), false);
                }
                catch (Exception ex)
                {
                    ShowToast(Lang.T("导出失败：") + ex.Message, true);
                }
            }
        }

        private void DoImport()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = Lang.T("导入配置");
                dlg.Filter = Lang.T("配置文件 (*.json)|*.json|所有文件 (*.*)|*.*");
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                AppData imp = null;
                try
                {
                    imp = Store.Deserialize(File.ReadAllText(dlg.FileName, Encoding.UTF8));
                }
                catch (Exception ex)
                {
                    ShowToast(Lang.T("文件解析失败：") + ex.Message, true);
                    return;
                }
                if (imp == null || imp.Categories == null)
                {
                    ShowToast(Lang.T("文件内容不是有效的配置"), true);
                    return;
                }

                int addedCats = 0;
                int addedCfgs = 0;
                int skipped = 0;
                for (int i = 0; i < imp.Categories.Count; i++)
                {
                    Category src = imp.Categories[i];
                    if (src == null) continue;
                    Category target = data.FindByName((src.Name == null ? "" : src.Name).Trim());
                    if (target == null)
                    {
                        int idx = data.NextIndex();
                        if (idx == 0) { skipped += (src.Configs == null ? 0 : src.Configs.Count); continue; }
                        target = new Category();
                        target.Index = idx;
                        target.Name = string.IsNullOrEmpty(src.Name) ? (Lang.T("分类-") + idx.ToString("D2")) : src.Name.Trim();
                        data.Categories.Add(target);
                        addedCats++;
                    }
                    if (src.Configs == null) continue;
                    for (int k = 0; k < src.Configs.Count; k++)
                    {
                        ProfileConfig sp = src.Configs[k];
                        if (sp == null) continue;
                        string name = string.IsNullOrEmpty(sp.Name) ? Lang.T("导入配置") : sp.Name.Trim();
                        ProfileConfig np = Store.CreateConfig(data, target, name);
                        if (np == null) { skipped++; continue; }
                        addedCfgs++;
                    }
                }
                Store.Save(data);
                if (data.Find(selCat) == null && data.Categories.Count > 0) selCat = data.Categories[0].Index;
                RefreshAll();
                string msg = string.Format(Lang.T("导入完成：新增 {0} 个分类、{1} 个配置"), addedCats, addedCfgs);
                if (skipped > 0) msg += string.Format(Lang.T("，{0} 个因数量上限被跳过"), skipped);
                ShowToast(msg, false);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            Store.Save(data);
            base.OnFormClosing(e);
        }
    }
}

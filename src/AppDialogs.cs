using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MultiBrowser
{
    /// <summary>卸载本程序（含备份选项）</summary>
    internal class UninstallDialog : Form
    {
        private readonly CheckBox cbBackup;
        private readonly CheckBox cbBackupProfiles;
        private readonly CheckBox cbDeleteData;
        private readonly TextBox boxPath;

        public bool DoBackup { get { return cbBackup.Checked; } }
        public bool BackupProfiles { get { return cbBackupProfiles.Checked; } }
        public bool DeleteData { get { return cbDeleteData.Checked && !cbBackup.Checked; } }
        public string BackupPath { get { return boxPath.Text.Trim(); } }

        public UninstallDialog()
        {
            Text = Lang.T("卸载 - 多开浏览器配置管理器");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = Theme.Base;
            ClientSize = new Size(Theme.S(660), Theme.S(352));

            Label t = new Label();
            t.Text = Lang.T("卸载本程序");
            t.Font = Theme.H2;
            t.ForeColor = Theme.Text;
            t.SetBounds(Theme.S(24), Theme.S(16), Theme.S(600), Theme.S(28));

            Label d = new Label();
            d.Text = Lang.T("将删除程序文件、桌面与开始菜单快捷方式。\n配置清单和浏览器数据建议先备份，备份后仍保留在本机，可随时恢复。");
            d.Font = Theme.Small;
            d.ForeColor = Theme.Muted;
            d.SetBounds(Theme.S(24), Theme.S(48), Theme.S(612), Theme.S(42));

            cbBackup = new CheckBox();
            cbBackup.Text = Lang.T("卸载前先备份配置和浏览器数据到：");
            cbBackup.Font = Theme.Base;
            cbBackup.ForeColor = Theme.Text;
            cbBackup.Checked = true;
            cbBackup.SetBounds(Theme.S(24), Theme.S(100), Theme.S(600), Theme.S(24));
            cbBackup.CheckedChanged += delegate { Sync(); };

            boxPath = new TextBox();
            boxPath.Font = Theme.Base;
            boxPath.BorderStyle = BorderStyle.FixedSingle;
            boxPath.Text = Uninstaller.DefaultBackupDir();
            boxPath.SetBounds(Theme.S(44), Theme.S(128), Theme.S(504), Theme.S(26));

            FlatButton pick = new FlatButton();
            pick.Text = Lang.T("浏览…");
            pick.Style = BtnStyle.Outline;
            pick.SetBounds(Theme.S(556), Theme.S(127), Theme.S(80), Theme.S(29));
            pick.Click += delegate
            {
                using (FolderBrowserDialog fb = new FolderBrowserDialog())
                {
                    fb.Description = Lang.T("选择备份目录");
                    if (Directory.Exists(boxPath.Text)) fb.SelectedPath = boxPath.Text;
                    if (fb.ShowDialog(this) == DialogResult.OK) boxPath.Text = fb.SelectedPath;
                }
            };

            cbBackupProfiles = new CheckBox();
            cbBackupProfiles.Text = Lang.T("备份中包含浏览器数据目录（体积可能很大，几十 MB 到几 GB）");
            cbBackupProfiles.Font = Theme.Small;
            cbBackupProfiles.ForeColor = Theme.Muted;
            cbBackupProfiles.Checked = true;
            cbBackupProfiles.SetBounds(Theme.S(44), Theme.S(162), Theme.S(592), Theme.S(24));
            cbBackupProfiles.CheckedChanged += delegate { Sync(); };

            cbDeleteData = new CheckBox();
            cbDeleteData.Text = Lang.T("卸载时删除本机的配置和浏览器数据（不勾选则保留）");
            cbDeleteData.Font = Theme.Base;
            cbDeleteData.ForeColor = Theme.Danger;
            cbDeleteData.SetBounds(Theme.S(24), Theme.S(202), Theme.S(600), Theme.S(24));
            cbDeleteData.CheckedChanged += delegate { Sync(); };

            Label tip = new Label();
            tip.Text = Lang.T("注意：程序正在运行，卸载会在窗口关闭后删除自身文件。数据默认保留，方便以后恢复。");
            tip.Font = Theme.Tiny;
            tip.ForeColor = Theme.Faint;
            tip.SetBounds(Theme.S(24), Theme.S(238), Theme.S(612), Theme.S(34));

            Label warn = new Label();
            warn.Text = Lang.T("备份目录：") + Uninstaller.DefaultBackupDir();
            warn.Font = Theme.Tiny;
            warn.ForeColor = Theme.Faint;
            warn.SetBounds(Theme.S(24), Theme.S(272), Theme.S(612), Theme.S(20));
            warn.Visible = false;

            FlatButton cancel = new FlatButton();
            cancel.Text = Lang.T("取消");
            cancel.Style = BtnStyle.Outline;
            cancel.SetBounds(Theme.S(440), Theme.S(286), Theme.S(88), Theme.S(38));
            cancel.DialogResult = DialogResult.Cancel;

            FlatButton ok = new FlatButton();
            ok.Text = Lang.T("卸载本程序");
            ok.Style = BtnStyle.DangerSolid;
            ok.SetBounds(Theme.S(536), Theme.S(286), Theme.S(100), Theme.S(38));
            ok.Click += delegate
            {
                if (DoBackup && BackupPath.Length == 0)
                {
                    MessageBox.Show(this, Lang.T("请选择备份目录。"), Lang.T("提示"),
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.Add(t);
            Controls.Add(d);
            Controls.Add(cbBackup);
            Controls.Add(boxPath);
            Controls.Add(pick);
            Controls.Add(cbBackupProfiles);
            Controls.Add(cbDeleteData);
            Controls.Add(tip);
            Controls.Add(warn);
            Controls.Add(cancel);
            Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = cancel;

            Sync();
        }

        private void Sync()
        {
            bool on = cbBackup.Checked;
            boxPath.Enabled = on;
            cbBackupProfiles.Enabled = on;
            cbDeleteData.Enabled = !on;
            if (on) cbDeleteData.Checked = false;
        }
    }

    /// <summary>执行耗时操作时的小进度窗</summary>
    internal class ProgressForm : Form
    {
        private readonly Label label;
        private readonly ProgressBar bar;

        public ProgressForm(string title)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            ClientSize = new Size(Theme.S(460), Theme.S(110));
            Font = Theme.Base;
            ControlBox = false;

            label = new Label();
            label.Text = title;
            label.ForeColor = Theme.Text;
            label.SetBounds(Theme.S(20), Theme.S(18), Theme.S(420), Theme.S(22));

            bar = new ProgressBar();
            bar.Style = ProgressBarStyle.Marquee;
            bar.MarqueeAnimationSpeed = 25;
            bar.SetBounds(Theme.S(20), Theme.S(48), Theme.S(420), Theme.S(8));

            Controls.Add(label);
            Controls.Add(bar);
        }

        public void Status(string text)
        {
            label.Text = text;
            label.Refresh();
            bar.Refresh();
            Application.DoEvents();
        }
    }

    /// <summary>浅色圆角卡片，用来装帮助正文</summary>
    internal class SoftCard : Panel
    {
        public SoftCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRound(g, r, Theme.S(12), Color.FromArgb(248, 250, 253));
            Theme.StrokeRound(g, r, Theme.S(12), Theme.Border, 1f);
        }
    }

    /// <summary>帮助说明（用真实控件排版，避免 RichEdit 的样式怪问题）</summary>
    internal class HelpDialog : Form
    {
        private readonly Panel scroll;
        private readonly FlowLayoutPanel flow;
        private readonly SoftCard card;
        private bool built;

        public HelpDialog()
        {
            Text = Lang.T("帮助 - 多开浏览器配置管理器");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = Theme.Base;
            ClientSize = new Size(Theme.S(760), Theme.S(620));

            Label t = new Label();
            t.Text = Lang.T("怎么用这个程序");
            t.Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold);
            t.ForeColor = Theme.Text;
            t.SetBounds(Theme.S(28), Theme.S(18), Theme.S(560), Theme.S(32));

            Label sub = new Label();
            sub.Text = Lang.T("界面说明 · 三步上手 · 编号规则 · 右键功能 · 快捷键 · 数据备份");
            sub.Font = Theme.Small;
            sub.ForeColor = Theme.Muted;
            sub.SetBounds(Theme.S(30), Theme.S(52), Theme.S(620), Theme.S(20));

            Panel line = new Panel();
            line.BackColor = Theme.Border;
            line.SetBounds(Theme.S(28), Theme.S(78), ClientSize.Width - Theme.S(56), 1);

            card = new SoftCard();
            card.SetBounds(Theme.S(28), Theme.S(92), ClientSize.Width - Theme.S(56), ClientSize.Height - Theme.S(158));

            scroll = new Panel();
            scroll.BackColor = Color.FromArgb(248, 250, 253);
            scroll.AutoScroll = true;
            scroll.SetBounds(Theme.S(1), Theme.S(1), card.Width - 2, card.Height - 2);
            scroll.Resize += delegate { Relayout(); };
            card.Controls.Add(scroll);

            flow = new FlowLayoutPanel();
            flow.FlowDirection = FlowDirection.TopDown;
            flow.WrapContents = false;
            flow.AutoSize = true;
            flow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flow.BackColor = Color.FromArgb(248, 250, 253);
            flow.Location = new Point(Theme.S(16), Theme.S(12));
            scroll.Controls.Add(flow);

            BuildContent();

            FlatButton folder = new FlatButton();
            folder.Text = Lang.T("打开数据目录");
            folder.Style = BtnStyle.Outline;
            folder.SetBounds(Theme.S(28), ClientSize.Height - Theme.S(24) - Theme.S(38), Theme.S(120), Theme.S(38));
            folder.Click += delegate
            {
                try
                {
                    Directory.CreateDirectory(Store.DataDir);
                    System.Diagnostics.Process.Start("explorer.exe", "\"" + Store.DataDir + "\"");
                }
                catch { }
            };

            FlatButton close = new FlatButton();
            close.Text = Lang.T("关闭");
            close.Style = BtnStyle.Primary;
            close.SetBounds(ClientSize.Width - Theme.S(28) - Theme.S(96),
                            ClientSize.Height - Theme.S(24) - Theme.S(38), Theme.S(96), Theme.S(38));
            close.Click += delegate { Close(); };

            Controls.Add(t);
            Controls.Add(sub);
            Controls.Add(line);
            Controls.Add(card);
            Controls.Add(folder);
            Controls.Add(close);
            AcceptButton = close;
            CancelButton = close;
        }

        private void BuildContent()
        {
            flow.SuspendLayout();
            flow.Controls.Clear();
            string[] items = Lang.IsEnglish ? HelpEn() : HelpZh();
            for (int i = 0; i < items.Length; i++)
            {
                string line = items[i];
                if (string.IsNullOrEmpty(line)) continue;
                char kind = line[0];
                Label lb = new Label();
                lb.AutoSize = false;
                lb.UseMnemonic = false;
                lb.BackColor = Color.FromArgb(248, 250, 253);
                if (kind == 'H')
                {
                    lb.Font = new Font("Microsoft YaHei UI", 11.5F, FontStyle.Bold);
                    lb.ForeColor = Color.FromArgb(46, 74, 170);
                    lb.Margin = new Padding(0, Theme.S(16), 0, Theme.S(6));
                    lb.Text = line.Substring(2);
                }
                else if (kind == 'B')
                {
                    lb.Font = new Font("Microsoft YaHei UI", 9.5F);
                    lb.ForeColor = Color.FromArgb(68, 76, 94);
                    lb.Margin = new Padding(0, 0, 0, Theme.S(4));
                    lb.Text = line.Substring(2);
                }
                else
                {
                    lb.Font = new Font("Microsoft YaHei UI", 9.5F);
                    lb.ForeColor = Color.FromArgb(68, 76, 94);
                    lb.Margin = new Padding(Theme.S(14), 0, 0, Theme.S(3));
                    lb.Text = "· " + line.Substring(2);
                }
                flow.Controls.Add(lb);
            }
            flow.ResumeLayout();
            built = true;
            Relayout();
        }

        private void Relayout()
        {
            if (!built || scroll.ClientSize.Width <= 0) return;
            int w = scroll.ClientSize.Width - Theme.S(34);
            if (w < Theme.S(200)) return;
            for (int i = 0; i < flow.Controls.Count; i++)
            {
                Label lb = flow.Controls[i] as Label;
                if (lb == null) continue;
                int avail = w - lb.Margin.Left - lb.Margin.Right;
                Size sz = TextRenderer.MeasureText(lb.Text, lb.Font, new Size(avail, int.MaxValue),
                                                   TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                lb.Width = avail;
                lb.Height = Math.Max(sz.Height, lb.Font.Height) + Theme.S(2);
            }
        }
        private static string[] HelpZh()
        {
            return new string[]
            {
                "H|这是什么",
                "B|给每个账号一个独立的浏览器环境。每个配置对应一个独立的数据目录，程序用 --user-data-dir 启动浏览器，账号之间互不影响。",
                "H|界面说明",
                "L|顶部：分类标签 + 「分类 ▾」下拉（跳转 / 上移下移 / 重命名 / 删除）",
                "L|中部：头像卡片 = 一个配置，双击卡片直接启动浏览器",
                "L|详情卡：显示编号、数据目录、完整启动命令，可打开目录 / 复制命令 / 启动",
                "L|底部：卸载程序、选择浏览器、导入、导出、帮助（?）",
                "H|三步上手",
                "L|1. 点底部「选择浏览器」，选中 Edge / Chrome / Firefox",
                "L|2. 点「＋ 新建分类」，输入分类名 → 确定",
                "L|3. 点「＋ 新建配置」，输入配置名 → 确定，然后双击头像启动",
                "H|编号规则",
                "B|分类 01-99，配置 001-999；编号 = 分类号 × 1000 + 序号（五位）。",
                "B|例如：第 1 个分类下第 1 个配置 = 01001，第 2 个分类下第 1 个 = 02001。",
                "B|数据目录 = 数据根目录\\编号。",
                "H|右键功能",
                "L|头像卡片：启动 / 关闭该配置的浏览器 / 重命名 / 启动参数… / 打开数据目录 / 复制启动命令 / 删除配置",
                "L|分类标签：上移 / 下移 / 重命名 / 删除",
                "H|快捷键",
                "L|Enter = 启动选中配置　　Ctrl+N = 新建配置　　Ctrl+Shift+N = 新建分类",
                "L|鼠标滚轮：分类行 / 配置行可横向滚动",
                "H|数据与备份",
                "L|配置清单：%AppData%\\MultiBrowser\\data.json",
                "L|浏览器数据：默认 %LocalAppData%\\MultiBrowser\\Profiles\\<编号>",
                "L|「卸载程序」里可以把配置和浏览器数据备份到指定目录，再决定是否删除本机数据",
                "L|也可以随时用「导出」生成 JSON 备份",
                "H|常见问题",
                "L|启动时弹 UAC？程序需要写数据目录，点「是」即可",
                "L|提示「该配置正在运行」？说明这个配置的浏览器还开着，可选择先关掉再启动",
                "L|换电脑：复制 data.json + 各配置的数据目录，或直接用「导出 / 导入」"
            };
        }

        private static string[] HelpEn()
        {
            return new string[]
            {
                "H|What it is",
                "B|Each account gets its own browser environment. Every profile maps to an isolated data folder and the browser is launched with --user-data-dir.",
                "H|The window",
                "L|Top: category chips + \"Categories\" drop-down (jump / move / rename / delete)",
                "L|Middle: avatar cards = profiles; double-click a card to launch",
                "L|Detail card: number, data folder, full launch command; open / copy / launch",
                "L|Bottom: uninstall, choose browser, import, export, help (?)",
                "H|Three steps",
                "L|1. Click \"Choose browser\" and pick Edge / Chrome / Firefox",
                "L|2. Click \"New category\", type a name, confirm",
                "L|3. Click \"New profile\", type a name, confirm, double-click the avatar",
                "H|Numbering",
                "B|Categories 01-99, profiles 001-999; number = category * 1000 + sequence (5 digits).",
                "B|e.g. 1st profile of category 1 = 01001; 1st profile of category 2 = 02001.",
                "B|Data folder = data root \\ number.",
                "H|Right-click",
                "L|Avatar: launch / close this profile's browser / rename / launch args / open folder / copy command / delete profile",
                "L|Category chip: move up / move down / rename / delete",
                "H|Shortcuts",
                "L|Enter = launch selected    Ctrl+N = new profile    Ctrl+Shift+N = new category",
                "L|Mouse wheel scrolls the category row and the profile row",
                "H|Data & backup",
                "L|Profile list: %AppData%\\MultiBrowser\\data.json",
                "L|Browser data: %LocalAppData%\\MultiBrowser\\Profiles\\<number> by default",
                "L|\"Uninstall\" can back everything up to a folder before removing the program",
                "L|\"Export\" creates a JSON backup at any time",
                "H|FAQ",
                "L|UAC prompt on start? The app writes its data folder — click Yes",
                "L|\"This profile is running\"? That profile's browser is open; close it first or switch to it",
                "L|Moving to another PC: copy data.json + profile folders, or use Export / Import"
            };
        }
    }
}
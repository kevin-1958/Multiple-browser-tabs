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

    /// <summary>帮助说明</summary>
    internal class HelpDialog : Form
    {
        public HelpDialog()
        {
            Text = Lang.T("帮助 - 多开浏览器配置管理器");
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = Theme.Base;
            ClientSize = new Size(Theme.S(720), Theme.S(560));
            MinimumSize = new Size(Theme.S(560), Theme.S(400));

            Label t = new Label();
            t.Text = Lang.T("怎么用这个程序");
            t.Font = Theme.H2;
            t.ForeColor = Theme.Text;
            t.SetBounds(Theme.S(24), Theme.S(16), Theme.S(600), Theme.S(28));

            TextBox body = new TextBox();
            body.Multiline = true;
            body.ReadOnly = true;
            body.ScrollBars = ScrollBars.Vertical;
            body.BorderStyle = BorderStyle.FixedSingle;
            body.BackColor = Color.FromArgb(250, 251, 254);
            body.Font = new Font("Microsoft YaHei UI", 9.5F);
            body.Text = Lang.IsEnglish ? HelpTextEn() : HelpTextZh();
            body.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            body.SetBounds(Theme.S(24), Theme.S(52), ClientSize.Width - Theme.S(48), ClientSize.Height - Theme.S(118));

            FlatButton close = new FlatButton();
            close.Text = Lang.T("关闭");
            close.Style = BtnStyle.Primary;
            close.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            close.SetBounds(ClientSize.Width - Theme.S(24) - Theme.S(96),
                            ClientSize.Height - Theme.S(24) - Theme.S(38), Theme.S(96), Theme.S(38));
            close.Click += delegate { Close(); };

            FlatButton folder = new FlatButton();
            folder.Text = Lang.T("打开数据目录");
            folder.Style = BtnStyle.Outline;
            folder.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            folder.SetBounds(Theme.S(24), ClientSize.Height - Theme.S(24) - Theme.S(38), Theme.S(120), Theme.S(38));
            folder.Click += delegate
            {
                try
                {
                    Directory.CreateDirectory(Store.DataDir);
                    System.Diagnostics.Process.Start("explorer.exe", "\"" + Store.DataDir + "\"");
                }
                catch { }
            };

            Controls.Add(t);
            Controls.Add(body);
            Controls.Add(folder);
            Controls.Add(close);
            AcceptButton = close;
            CancelButton = close;
            body.Select(0, 0);
        }

        private static string HelpTextZh()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("【这是什么】");
            sb.AppendLine("给每个账号一个独立的浏览器环境。每个配置对应一个独立的数据目录，");
            sb.AppendLine("程序用 --user-data-dir 参数启动浏览器，账号之间互不影响。");
            sb.AppendLine();
            sb.AppendLine("【界面说明】");
            sb.AppendLine("· 顶部：分类标签 + 「分类 ▾」下拉（跳转 / 上移下移 / 重命名 / 删除）");
            sb.AppendLine("· 中部：头像卡片 = 一个配置；双击卡片直接启动浏览器");
            sb.AppendLine("· 详情卡：显示编号、数据目录、完整启动命令，可一键打开目录 / 复制命令 / 启动");
            sb.AppendLine("· 底部：卸载程序、选择浏览器、导入、导出、帮助（?）");
            sb.AppendLine();
            sb.AppendLine("【三步上手】");
            sb.AppendLine("1. 点底部「选择浏览器」，选中 Edge / Chrome / Firefox");
            sb.AppendLine("2. 点「＋ 新建分类」，输入分类名 → 确定");
            sb.AppendLine("3. 点「＋ 新建配置」，输入配置名 → 确定，然后双击头像启动");
            sb.AppendLine();
            sb.AppendLine("【编号规则】");
            sb.AppendLine("分类 01-99，配置 001-999；编号 = 分类号 × 1000 + 序号（五位）");
            sb.AppendLine("例如：第 1 个分类下第 1 个配置 = 01001，第 2 个分类下第 1 个 = 02001");
            sb.AppendLine("数据目录 = 数据根目录\\编号");
            sb.AppendLine();
            sb.AppendLine("【右键功能】");
            sb.AppendLine("头像卡片：启动 / 关闭该配置的浏览器 / 重命名 / 启动参数… / 打开数据目录 /");
            sb.AppendLine("          复制启动命令 / 删除配置（可选是否连数据一起删）");
            sb.AppendLine("分类标签：上移 / 下移 / 重命名 / 删除");
            sb.AppendLine();
            sb.AppendLine("【快捷键】");
            sb.AppendLine("Enter = 启动选中配置    Ctrl+N = 新建配置    Ctrl+Shift+N = 新建分类");
            sb.AppendLine("鼠标滚轮：分类行 / 配置行可横向滚动");
            sb.AppendLine();
            sb.AppendLine("【数据与备份】");
            sb.AppendLine("配置清单：%AppData%\\MultiBrowser\\data.json");
            sb.AppendLine("浏览器数据：默认 %LocalAppData%\\MultiBrowser\\Profiles\\<编号>");
            sb.AppendLine("「卸载程序」里可以把配置和浏览器数据备份到指定目录，再决定是否删除本机数据。");
            sb.AppendLine("也可以随时用「导出」生成 JSON 备份。");
            sb.AppendLine();
            sb.AppendLine("【常见问题】");
            sb.AppendLine("· 启动时弹 UAC？程序需要写数据目录，点「是」即可。");
            sb.AppendLine("· 提示「该配置正在运行」？说明这个配置的浏览器还开着，可选择先关掉再启动。");
            sb.AppendLine("· 启动后浏览器不是独立实例？确认选中的浏览器没被系统策略强制复用同一 profile。");
            sb.AppendLine("· 换电脑：复制 data.json + 各配置的数据目录，或直接用「导出 / 导入」。");
            return sb.ToString();
        }

        private static string HelpTextEn()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[What it is]");
            sb.AppendLine("Each account gets its own browser environment. Every profile maps to its own");
            sb.AppendLine("data folder and the browser is launched with --user-data-dir, fully isolated.");
            sb.AppendLine();
            sb.AppendLine("[UI]");
            sb.AppendLine("- Top: category chips + \"Categories\" drop-down (jump / move / rename / delete)");
            sb.AppendLine("- Middle: avatar cards = profiles; double-click a card to launch");
            sb.AppendLine("- Detail card: number, data folder, full launch command; open / copy / launch");
            sb.AppendLine("- Bottom: uninstall, choose browser, import, export, help (?)");
            sb.AppendLine();
            sb.AppendLine("[Three steps]");
            sb.AppendLine("1. Click \"Choose browser\" and pick Edge / Chrome / Firefox");
            sb.AppendLine("2. Click \"New category\", type a name, confirm");
            sb.AppendLine("3. Click \"New profile\", type a name, confirm, then double-click the avatar");
            sb.AppendLine();
            sb.AppendLine("[Numbering]");
            sb.AppendLine("Categories 01-99, profiles 001-999; number = category * 1000 + sequence (5 digits)");
            sb.AppendLine("e.g. 1st profile of category 1 = 01001; 1st profile of category 2 = 02001");
            sb.AppendLine("Data folder = data root \\ number");
            sb.AppendLine();
            sb.AppendLine("[Right-click]");
            sb.AppendLine("Avatar: launch / close this profile's browser / rename / launch args / open folder /");
            sb.AppendLine("        copy launch command / delete profile (optionally with its data)");
            sb.AppendLine("Category chip: move up / move down / rename / delete");
            sb.AppendLine();
            sb.AppendLine("[Shortcuts]");
            sb.AppendLine("Enter = launch selected   Ctrl+N = new profile   Ctrl+Shift+N = new category");
            sb.AppendLine("Mouse wheel scrolls the category row and the profile row");
            sb.AppendLine();
            sb.AppendLine("[Data & backup]");
            sb.AppendLine("Profile list: %AppData%\\MultiBrowser\\data.json");
            sb.AppendLine("Browser data: %LocalAppData%\\MultiBrowser\\Profiles\\<number> by default");
            sb.AppendLine("\"Uninstall\" can back everything up to a folder before removing the program.");
            sb.AppendLine("\"Export\" also creates a JSON backup at any time.");
            sb.AppendLine();
            sb.AppendLine("[FAQ]");
            sb.AppendLine("- UAC prompt on start: the app needs to write its data folder, click Yes.");
            sb.AppendLine("- \"This profile is running\": close it first, or switch to that window.");
            sb.AppendLine("- Moving to another PC: copy data.json + profile folders, or use Export / Import.");
            return sb.ToString();
        }
    }
}

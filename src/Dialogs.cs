using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace MultiBrowser
{
    /// <summary>输入名称的通用小弹窗</summary>
    internal class NameDialog : Form
    {
        private readonly TextBox box;
        private readonly Label hintLabel;
        private readonly string hintText;

        public string Value { get { return box.Text.Trim(); } }

        public NameDialog(string caption, string title, string initial, string hint, string okText)
        {
            Text = caption + Lang.T(" - 多开浏览器配置管理器");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = Theme.Base;
            ClientSize = new Size(Theme.S(440), Theme.S(232));
            hintText = hint;

            Label t = new Label();
            t.Text = title;
            t.Font = Theme.H2;
            t.ForeColor = Theme.Text;
            t.BackColor = Color.White;
            t.AutoSize = false;
            t.SetBounds(Theme.S(24), Theme.S(20), Theme.S(392), Theme.S(28));

            box = new TextBox();
            box.Font = new Font("Microsoft YaHei UI", 10.5F);
            box.BorderStyle = BorderStyle.FixedSingle;
            box.SetBounds(Theme.S(24), Theme.S(58), Theme.S(392), Theme.S(30));
            box.Text = initial;
            box.SelectAll();

            hintLabel = new Label();
            hintLabel.Text = hint;
            hintLabel.Font = Theme.Small;
            hintLabel.ForeColor = Theme.Muted;
            hintLabel.BackColor = Color.White;
            hintLabel.AutoSize = false;
            hintLabel.SetBounds(Theme.S(24), Theme.S(96), Theme.S(392), Theme.S(36));

            FlatButton cancel = new FlatButton();
            cancel.Text = Lang.T("取消");
            cancel.Style = BtnStyle.Outline;
            cancel.SetBounds(Theme.S(232), Theme.S(168), Theme.S(88), Theme.S(38));
            cancel.DialogResult = DialogResult.Cancel;

            FlatButton ok = new FlatButton();
            ok.Text = okText;
            ok.Style = BtnStyle.Primary;
            ok.SetBounds(Theme.S(328), Theme.S(168), Theme.S(88), Theme.S(38));
            ok.Click += delegate { Confirm(); };

            Controls.Add(t);
            Controls.Add(box);
            Controls.Add(hintLabel);
            Controls.Add(cancel);
            Controls.Add(ok);

            AcceptButton = ok;
            CancelButton = cancel;
            box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { Confirm(); e.SuppressKeyPress = true; }
            };
            box.MaxLength = 24;
        }

        private void Confirm()
        {
            if (Value.Length == 0)
            {
                hintLabel.Text = Lang.T("名称不能为空");
                hintLabel.ForeColor = Theme.Danger;
                box.Focus();
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            box.Focus();
            box.SelectAll();
        }
    }

    /// <summary>浏览器行</summary>
    internal class BrowserRow : Control
    {
        public BrowserInfo Info { get; set; }
        public bool Selected { get; set; }
        private bool hover;

        public BrowserRow()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Cursor = Cursors.Hand;
            Font = Theme.Base;
            Height = Theme.S(52);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRound(g, r, Theme.S(10), Selected ? Theme.AccentSoft : (hover ? Theme.Hover : Color.White));
            Theme.StrokeRound(g, r, Theme.S(10), Selected ? Color.FromArgb(178, 197, 250) : Theme.Border, 1f);

            int cx = Theme.S(16), cy = Height / 2 - Theme.S(8);
            int rad = Theme.S(8);
            using (Pen p = new Pen(Selected ? Theme.Accent : Theme.BorderStrong, 1.6f))
            {
                g.DrawEllipse(p, cx, cy, rad * 2, rad * 2);
            }
            if (Selected)
            {
                using (SolidBrush b = new SolidBrush(Theme.Accent))
                {
                    g.FillEllipse(b, cx + Theme.S(4), cy + Theme.S(4), rad * 2 - Theme.S(8), rad * 2 - Theme.S(8));
                }
            }

            int tx = cx + rad * 2 + Theme.S(14);
            Rectangle t1 = new Rectangle(tx, Theme.S(8), Width - tx - Theme.S(16), Theme.S(20));
            Theme.Draw(g, Info == null ? "" : Info.Name, Theme.Bold, Theme.Text, t1, Theme.LeftMid);
            Rectangle t2 = new Rectangle(tx, Theme.S(27), Width - tx - Theme.S(16), Theme.S(18));
            Theme.Draw(g, Info == null ? "" : Info.Path, Theme.Tiny, Theme.Muted, t2, Theme.LeftMid);
        }
    }

    /// <summary>选择浏览器</summary>
    internal class BrowserDialog : Form
    {
        private readonly List<BrowserRow> rows = new List<BrowserRow>();
        private readonly Panel list;
        private string chosenPath;

        public string ChosenPath { get { return chosenPath; } }

        public BrowserDialog(string current)
        {
            Text = Lang.T("选择浏览器 - 多开浏览器配置管理器");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = Theme.Base;
            ClientSize = new Size(Theme.S(540), Theme.S(430));

            Label t = new Label();
            t.Text = Lang.T("选择用于多开的浏览器");
            t.Font = Theme.H2;
            t.ForeColor = Theme.Text;
            t.BackColor = Color.White;
            t.SetBounds(Theme.S(24), Theme.S(18), Theme.S(460), Theme.S(28));

            Label st = new Label();
            st.Text = Lang.T("每个配置会以独立 --user-data-dir 启动，账号互不影响。");
            st.Font = Theme.Small;
            st.ForeColor = Theme.Muted;
            st.BackColor = Color.White;
            st.SetBounds(Theme.S(24), Theme.S(48), Theme.S(492), Theme.S(20));

            list = new Panel();
            list.BackColor = Color.White;
            list.AutoScroll = true;
            list.SetBounds(Theme.S(24), Theme.S(78), Theme.S(492), Theme.S(238));

            FlatButton browse = new FlatButton();
            browse.Text = Lang.T("浏览其他程序…");
            browse.Style = BtnStyle.Outline;
            browse.SetBounds(Theme.S(24), Theme.S(332), Theme.S(140), Theme.S(38));
            browse.Click += delegate { Browse(); };

            FlatButton cancel = new FlatButton();
            cancel.Text = Lang.T("取消");
            cancel.Style = BtnStyle.Outline;
            cancel.SetBounds(Theme.S(324), Theme.S(332), Theme.S(88), Theme.S(38));
            cancel.DialogResult = DialogResult.Cancel;

            FlatButton ok = new FlatButton();
            ok.Text = Lang.T("确定");
            ok.Style = BtnStyle.Primary;
            ok.SetBounds(Theme.S(420), Theme.S(332), Theme.S(96), Theme.S(38));
            ok.Click += delegate
            {
                if (string.IsNullOrEmpty(chosenPath))
                {
                    MessageBox.Show(this, Lang.T("请选择一个浏览器。"), Lang.T("提示"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.Add(t);
            Controls.Add(st);
            Controls.Add(list);
            Controls.Add(browse);
            Controls.Add(cancel);
            Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = cancel;

            LoadRows(current);
        }

        private void LoadRows(string current)
        {
            list.Controls.Clear();
            rows.Clear();
            List<BrowserInfo> found = BrowserFinder.Detect();
            if (found.Count == 0)
            {
                Label none = new Label();
                none.Text = Lang.T("没有自动检测到浏览器，请点击下方「浏览其他程序…」手动选择。");
                none.ForeColor = Theme.Muted;
                none.Font = Theme.Base;
                none.AutoSize = false;
                none.SetBounds(Theme.S(4), Theme.S(6), Theme.S(470), Theme.S(40));
                list.Controls.Add(none);
                return;
            }
            for (int i = 0; i < found.Count; i++)
            {
                BrowserRow row = new BrowserRow();
                row.Info = found[i];
                row.SetBounds(0, Theme.S(4) + i * Theme.S(58), list.ClientSize.Width - Theme.S(18), Theme.S(52));
                row.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
                row.Click += RowClick;
                row.DoubleClick += delegate(object s, EventArgs e) { RowClick(s, e); };
                bool isCur = !string.IsNullOrEmpty(current) &&
                             string.Equals(found[i].Path, current, StringComparison.OrdinalIgnoreCase);
                row.Selected = isCur;
                if (isCur) chosenPath = found[i].Path;
                rows.Add(row);
                list.Controls.Add(row);
            }
        }

        private void RowClick(object sender, EventArgs e)
        {
            BrowserRow r = sender as BrowserRow;
            if (r == null) return;
            chosenPath = r.Info.Path;
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].Selected = (rows[i] == r);
                rows[i].Invalidate();
            }
        }

        private void Browse()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = Lang.T("选择浏览器程序");
                dlg.Filter = Lang.T("可执行文件|*.exe|所有文件|*.*");
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    chosenPath = dlg.FileName;
                    DialogResult = DialogResult.OK;
                    Close();
                }
            }
        }
    }

    /// <summary>设置：数据目录 + 启动前进程处理</summary>
    internal class SettingsDialog : Form
    {
        private readonly TextBox box;
        private readonly CheckBox cbOwn;
        private readonly CheckBox cbAll;

        public string RootPath { get { return box.Text.Trim(); } }
        public bool KillOwn { get { return cbOwn.Checked; } }
        public bool KillAll { get { return cbAll.Checked; } }

        public SettingsDialog(string current, bool killOwn, bool killAll)
        {
            Text = Lang.T("设置 - 多开浏览器配置管理器");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = Theme.Base;
            ClientSize = new Size(Theme.S(620), Theme.S(384));

            Label t = new Label();
            t.Text = Lang.T("设置");
            t.Font = Theme.H2;
            t.ForeColor = Theme.Text;
            t.BackColor = Color.White;
            t.SetBounds(Theme.S(24), Theme.S(14), Theme.S(560), Theme.S(28));

            Label sec1 = new Label();
            sec1.Text = Lang.T("① 浏览器数据根目录（--user-data-dir 的父目录）");
            sec1.Font = Theme.Bold;
            sec1.ForeColor = Theme.Text;
            sec1.BackColor = Color.White;
            sec1.SetBounds(Theme.S(24), Theme.S(50), Theme.S(560), Theme.S(20));

            Label st = new Label();
            st.Text = Lang.T("每新建一个配置，会在该目录下按编号创建独立文件夹（如 01001）。修改后只影响之后新建的配置。");
            st.Font = Theme.Small;
            st.ForeColor = Theme.Muted;
            st.BackColor = Color.White;
            st.SetBounds(Theme.S(24), Theme.S(72), Theme.S(560), Theme.S(34));

            box = new TextBox();
            box.Font = Theme.Base;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Text = current;
            box.SetBounds(Theme.S(24), Theme.S(106), Theme.S(476), Theme.S(28));

            FlatButton pick = new FlatButton();
            pick.Text = Lang.T("浏览…");
            pick.Style = BtnStyle.Outline;
            pick.SetBounds(Theme.S(508), Theme.S(106), Theme.S(88), Theme.S(32));
            pick.Click += delegate
            {
                using (FolderBrowserDialog fb = new FolderBrowserDialog())
                {
                    fb.Description = Lang.T("选择浏览器数据根目录");
                    if (Directory.Exists(box.Text)) fb.SelectedPath = box.Text;
                    if (fb.ShowDialog(this) == DialogResult.OK) box.Text = fb.SelectedPath;
                }
            };

            Label sec2 = new Label();
            sec2.Text = Lang.T("② 程序数据文件（配置清单 data.json）");
            sec2.Font = Theme.Bold;
            sec2.ForeColor = Theme.Text;
            sec2.BackColor = Color.White;
            sec2.SetBounds(Theme.S(24), Theme.S(150), Theme.S(560), Theme.S(20));

            bool writable = Store.CanWrite(Store.DataDir);
            Label status = new Label();
            status.Text = Store.DataDir + "\n" + (writable ? Lang.T("状态：可写 ✓") : Lang.T("状态：不可写 ✗（请在下面换目录，或用管理员身份运行）"));
            status.Font = Theme.Tiny;
            status.ForeColor = writable ? Theme.Muted : Theme.Danger;
            status.BackColor = Color.White;
            // 宽度必须在「打开目录」按钮左边收住，否则标签的白色背景会盖住按钮左边框
            status.SetBounds(Theme.S(24), Theme.S(172), Theme.S(468), Theme.S(40));

            FlatButton openData = new FlatButton();
            openData.Text = Lang.T("打开目录");
            openData.Style = BtnStyle.Outline;
            openData.SetBounds(Theme.S(508), Theme.S(170), Theme.S(88), Theme.S(32));
            openData.BringToFront();
            openData.Click += delegate
            {
                try
                {
                    Directory.CreateDirectory(Store.DataDir);
                    System.Diagnostics.Process.Start("explorer.exe", "\"" + Store.DataDir + "\"");
                }
                catch { }
            };

            Label sec3 = new Label();
            sec3.Text = Lang.T("③ 启动前的进程处理");
            sec3.Font = Theme.Bold;
            sec3.ForeColor = Theme.Text;
            sec3.BackColor = Color.White;
            sec3.SetBounds(Theme.S(24), Theme.S(218), Theme.S(560), Theme.S(20));

            cbOwn = new CheckBox();
            cbOwn.Text = Lang.T("该配置的浏览器还在运行时，先关闭它再启动（只关这个配置自己的进程）");
            cbOwn.Font = Theme.Base;
            cbOwn.ForeColor = Theme.Text;
            cbOwn.BackColor = Color.White;
            cbOwn.AutoSize = false;
            cbOwn.SetBounds(Theme.S(24), Theme.S(242), Theme.S(570), Theme.S(24));
            cbOwn.Checked = killOwn;

            cbAll = new CheckBox();
            cbAll.Text = Lang.T("启动前关闭所有浏览器进程（含你日常使用的，慎用：会关掉正在浏览的网页）");
            cbAll.Font = Theme.Base;
            cbAll.ForeColor = Theme.Danger;
            cbAll.BackColor = Color.White;
            cbAll.AutoSize = false;
            cbAll.SetBounds(Theme.S(24), Theme.S(270), Theme.S(570), Theme.S(24));
            cbAll.Checked = killAll;

            Label tip = new Label();
            tip.Text = Lang.T("默认只关「本配置」的浏览器：按命令行里的 --user-data-dir 和上次启动的 PID 精确匹配，不会误杀日常浏览器。");
            tip.Font = Theme.Tiny;
            tip.ForeColor = Theme.Faint;
            tip.BackColor = Color.White;
            tip.SetBounds(Theme.S(42), Theme.S(294), Theme.S(554), Theme.S(34));

            FlatButton cancel = new FlatButton();
            cancel.Text = Lang.T("取消");
            cancel.Style = BtnStyle.Outline;
            cancel.SetBounds(Theme.S(404), Theme.S(330), Theme.S(88), Theme.S(38));
            cancel.DialogResult = DialogResult.Cancel;

            FlatButton ok = new FlatButton();
            ok.Text = Lang.T("保存");
            ok.Style = BtnStyle.Primary;
            ok.SetBounds(Theme.S(508), Theme.S(330), Theme.S(88), Theme.S(38));
            ok.Click += delegate
            {
                if (RootPath.Length == 0)
                {
                    MessageBox.Show(this, Lang.T("目录不能为空。"), Lang.T("提示"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (!Store.CanWrite(RootPath))
                {
                    if (MessageBox.Show(this, Lang.T("该目录当前无法写入：\n") + RootPath +
                                Lang.T("\n\n仍然保存吗？（之后启动浏览器可能因无权限失败）"),
                                Lang.T("目录不可写"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                        return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.Add(t);
            Controls.Add(sec1);
            Controls.Add(st);
            Controls.Add(box);
            Controls.Add(pick);
            Controls.Add(sec2);
            Controls.Add(status);
            Controls.Add(openData);
            Controls.Add(sec3);
            Controls.Add(cbOwn);
            Controls.Add(cbAll);
            Controls.Add(tip);
            Controls.Add(cancel);
            Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }

    /// <summary>编辑单个配置的附加启动参数</summary>
    internal class ArgsDialog : Form
    {
        private readonly TextBox box;

        public string Args { get { return box.Text.Trim(); } }

        public ArgsDialog(string profileName, string headArgs, string current)
        {
            Text = Lang.T("启动参数 - 多开浏览器配置管理器");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = Theme.Base;
            ClientSize = new Size(Theme.S(640), Theme.S(360));

            Label t = new Label();
            t.Text = Lang.T("启动参数 · ") + profileName;
            t.Font = Theme.H2;
            t.ForeColor = Theme.Text;
            t.BackColor = Color.White;
            t.SetBounds(Theme.S(24), Theme.S(14), Theme.S(580), Theme.S(28));

            Label d1 = new Label();
            d1.Text = Lang.T("下面这条是程序自动添加的基础参数，不要重复填：");
            d1.Font = Theme.Small;
            d1.ForeColor = Theme.Muted;
            d1.BackColor = Color.White;
            d1.SetBounds(Theme.S(24), Theme.S(46), Theme.S(580), Theme.S(20));

            Label head = new Label();
            head.Text = headArgs;
            head.Font = Theme.Mono;
            head.ForeColor = Theme.Text;
            head.BackColor = Color.FromArgb(247, 249, 252);
            head.AutoEllipsis = true;
            head.SetBounds(Theme.S(24), Theme.S(68), Theme.S(592), Theme.S(26));

            Label d2 = new Label();
            d2.Text = Lang.T("附加参数（只保存在这个配置里，每次启动都会带上）：");
            d2.Font = Theme.Small;
            d2.ForeColor = Theme.Muted;
            d2.BackColor = Color.White;
            d2.SetBounds(Theme.S(24), Theme.S(104), Theme.S(580), Theme.S(20));

            box = new TextBox();
            box.Font = new Font("Consolas", 9.5F);
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Multiline = true;
            box.ScrollBars = ScrollBars.Vertical;
            box.Text = current;
            box.SetBounds(Theme.S(24), Theme.S(126), Theme.S(592), Theme.S(96));

            Label tip = new Label();
            tip.Text = Lang.T("示例：--lang=zh-CN  --window-size=1280,800  --disable-features=Translate\r\n参数原样拼在命令行末尾；值里有空格就用英文双引号包起来。");
            tip.Font = Theme.Tiny;
            tip.ForeColor = Theme.Faint;
            tip.BackColor = Color.White;
            tip.SetBounds(Theme.S(24), Theme.S(228), Theme.S(592), Theme.S(38));

            FlatButton cancel = new FlatButton();
            cancel.Text = Lang.T("取消");
            cancel.Style = BtnStyle.Outline;
            cancel.SetBounds(Theme.S(428), Theme.S(300), Theme.S(88), Theme.S(38));
            cancel.DialogResult = DialogResult.Cancel;

            FlatButton ok = new FlatButton();
            ok.Text = Lang.T("保存");
            ok.Style = BtnStyle.Primary;
            ok.SetBounds(Theme.S(528), Theme.S(300), Theme.S(88), Theme.S(38));
            ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };

            Controls.Add(t);
            Controls.Add(d1);
            Controls.Add(head);
            Controls.Add(d2);
            Controls.Add(box);
            Controls.Add(tip);
            Controls.Add(cancel);
            Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }
}
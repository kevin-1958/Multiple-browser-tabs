using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MultiBrowser
{
    internal enum BtnStyle { Primary, Outline, Ghost, Danger, DangerSolid, Soft }

    /// <summary>自绘按钮</summary>
    internal class FlatButton : Control, IButtonControl
    {
        private bool hover;
        private bool down;

        public BtnStyle Style { get; set; }
        public int Radius { get; set; }
        public DialogResult DialogResult { get; set; }

        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Style = BtnStyle.Outline;
            Radius = 8;
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            Font = Theme.Base;
            Cursor = Cursors.Hand;
            Size = new Size(Theme.S(92), Theme.S(34));
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        public void NotifyDefault(bool value) { }

        public void PerformClick()
        {
            if (Enabled) OnClick(EventArgs.Empty);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (DialogResult != DialogResult.None)
            {
                Form f = FindForm();
                if (f != null) f.DialogResult = DialogResult;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            Rectangle r = new Rectangle(0, 0, Width, Height);
            Color bg = Color.Empty;
            Color fg = Theme.Text;
            Color bd = Color.Empty;
            bool on = Enabled;

            switch (Style)
            {
                case BtnStyle.Primary:
                    if (!on) { bg = Color.FromArgb(233, 236, 244); fg = Color.FromArgb(175, 182, 196); }
                    else
                    {
                        bg = (hover || down) ? Theme.AccentDark : Theme.Accent;
                        fg = Color.White;
                    }
                    break;
                case BtnStyle.Outline:
                    bg = (hover && on) ? Theme.Hover : Color.White;
                    bd = Theme.BorderStrong;
                    fg = on ? Theme.Text : Theme.Faint;
                    break;
                case BtnStyle.Ghost:
                    bg = (hover && on) ? Theme.Hover : BackColor;
                    fg = on ? (hover ? Theme.Text : Theme.Muted) : Theme.Faint;
                    break;
                case BtnStyle.Danger:
                    bg = (hover && on) ? Theme.DangerSoft : BackColor;
                    fg = on ? (hover ? Theme.Danger : Theme.Muted) : Theme.Faint;
                    break;
                case BtnStyle.DangerSolid:
                    bg = !on ? Color.FromArgb(232, 232, 236) : (hover ? Color.FromArgb(184, 44, 44) : Color.FromArgb(212, 62, 62));
                    fg = on ? Color.White : Color.FromArgb(170, 172, 180);
                    break;
                case BtnStyle.Soft:
                    bg = (hover && on) ? Color.FromArgb(224, 233, 255) : Theme.AccentSoft;
                    fg = on ? Theme.Accent : Theme.Faint;
                    break;
            }

            // 边框用“两次填充”画（外圈填充描边色、内圈填充底色），
            // 不用 Pen 描边：线条不会压在控件边界上被窗口裁掉，四角也不会缺
            int radius = Theme.S(Radius);
            int border = Theme.S(1);
            if (border < 1) border = 1;
            if (bd.A > 0)
            {
                Theme.FillRoundF(g, new RectangleF(0f, 0f, Width, Height), radius, bd);
                int w2 = Width - border * 2;
                int h2 = Height - border * 2;
                if (w2 > 2 && h2 > 2)
                {
                    float r2 = radius - border;
                    if (r2 < 1f) r2 = 1f;
                    Theme.FillRoundF(g, new RectangleF(border, border, w2, h2), r2, bg);
                }
            }
            else if (bg.A > 0)
            {
                Theme.FillRoundF(g, new RectangleF(0f, 0f, Width, Height), radius, bg);
            }

            Theme.Draw(g, Text, Font, fg, r, Theme.CenterMid);
        }
    }

    /// <summary>圆角卡片容器</summary>
    internal class RoundCard : Panel
    {
        public int Radius { get; set; }
        public Color CardColor { get; set; }
        public Color BorderColor { get; set; }

        public RoundCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Radius = 16;
            CardColor = Theme.Surface;
            BorderColor = Theme.Border;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRound(g, r, Theme.S(Radius), CardColor);
            Theme.StrokeRound(g, r, Theme.S(Radius), BorderColor, 1f);
        }
    }

    /// <summary>横向滚动条容器（滚轮 / 拖拽 / 位置指示条）</summary>
    internal class HStrip : Panel
    {
        public int Gap { get; set; }
        public int ItemHeight { get; set; }
        public int IndicatorSpace { get; set; }

        private readonly List<Control> items = new List<Control>();
        private int offset;
        private bool dragging;
        private int dragStartX;
        private int dragStartOffset;

        public HStrip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            Gap = Theme.S(10);
            ItemHeight = Theme.S(36);
            IndicatorSpace = Theme.S(16);
        }

        public int Count { get { return items.Count; } }

        public void SetItems(List<Control> newItems)
        {
            SuspendLayout();
            for (int i = 0; i < items.Count; i++)
            {
                Control old = items[i];
                Controls.Remove(old);
                DisposeLater(old);
            }
            items.Clear();
            offset = 0;
            for (int i = 0; i < newItems.Count; i++)
            {
                Control c = newItems[i];
                c.Height = ItemHeight;
                items.Add(c);
                Controls.Add(c);
            }
            Arrange();
            ResumeLayout();
            Invalidate();
        }

        /// <summary>
        /// 延迟释放旧控件：事件回调（点击/右键菜单）可能还在栈上，
        /// 立刻 Dispose 会抛出“无法访问已释放的对象”。
        /// </summary>
        private void DisposeLater(Control c)
        {
            if (c == null) return;
            if (!IsHandleCreated)
            {
                c.Dispose();
                return;
            }
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    try { if (!c.IsDisposed) c.Dispose(); }
                    catch { }
                });
            }
            catch
            {
                try { c.Dispose(); }
                catch { }
            }
        }

        public int ContentWidth
        {
            get
            {
                int w = 0;
                for (int i = 0; i < items.Count; i++) w += items[i].Width;
                if (items.Count > 1) w += Gap * (items.Count - 1);
                return w;
            }
        }

        public int MaxOffset
        {
            get
            {
                int m = ContentWidth - ClientSize.Width + Theme.S(2);
                return m > 0 ? m : 0;
            }
        }

        private void Arrange()
        {
            int x = -offset;
            for (int i = 0; i < items.Count; i++)
            {
                Control c = items[i];
                c.SetBounds(x, 0, c.Width, ItemHeight);
                x += c.Width + Gap;
            }
            Invalidate();
        }

        public void EnsureVisible(Control target)
        {
            if (target == null) return;
            int left = target.Left + offset;
            int right = left + target.Width;
            if (left < offset) offset = left;
            else if (right > offset + ClientSize.Width) offset = right - ClientSize.Width + Theme.S(8);
            Clamp();
            Arrange();
        }

        private void Clamp()
        {
            if (offset < 0) offset = 0;
            if (offset > MaxOffset) offset = MaxOffset;
        }

        public void DoWheel(int delta)
        {
            if (MaxOffset <= 0) return;
            offset -= delta;
            Clamp();
            Arrange();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            DoWheel(e.Delta);
            base.OnMouseWheel(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && MaxOffset > 0)
            {
                dragging = true;
                dragStartX = e.X;
                dragStartOffset = offset;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging)
            {
                offset = dragStartOffset - (e.X - dragStartX);
                Clamp();
                Arrange();
            }
            else if (MaxOffset > 0)
            {
                Cursor = Cursors.Hand;
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            base.OnMouseUp(e);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            Clamp();
            Arrange();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (items.Count == 0) return;

            int cw = ContentWidth;
            if (cw <= ClientSize.Width) return;

            // 底部提示：这一行可以用鼠标滚轮横向滚动（只在内容超出时显示）
            string hint = Lang.T("↔ 滚轮可横向滚动");
            int hintW = TextRenderer.MeasureText(g, hint, Theme.Tiny).Width;
            int trackW = ClientSize.Width - hintW - Theme.S(14);
            bool showHint = true;
            if (trackW < Theme.S(120))
            {
                showHint = false;
                trackW = ClientSize.Width;
            }

            int bandTop = ItemHeight;
            if (bandTop < 0 || bandTop > Height - Theme.S(10)) bandTop = Height - IndicatorSpace;

            int trackH = Math.Max(2, Theme.S(3));
            int trackY = Height - Theme.S(5);
            Theme.FillRound(g, new Rectangle(0, trackY, trackW, trackH), trackH, Color.FromArgb(236, 240, 246));

            float ratio = (float)ClientSize.Width / (float)cw;
            int thumbW = (int)(trackW * ratio);
            if (thumbW < Theme.S(24)) thumbW = Theme.S(24);
            int maxOff = MaxOffset;
            int thumbX = maxOff == 0 ? 0 : (int)((trackW - thumbW) * ((float)offset / (float)maxOff));
            Theme.FillRound(g, new Rectangle(thumbX, trackY, thumbW, trackH), trackH, Color.FromArgb(193, 203, 219));

            if (showHint)
            {
                TextFormatFlags flags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
                                        TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
                Rectangle hr = new Rectangle(ClientSize.Width - hintW - Theme.S(4), bandTop,
                                             hintW, Height - bandTop);
                Theme.Draw(g, hint, Theme.Tiny, Color.FromArgb(126, 137, 156), hr, flags);
            }        }
    }

    /// <summary>分类标签</summary>
    internal class CategoryChip : Control
    {
        public int CatIndex { get; set; }
        public bool Selected { get; set; }

        private bool hover;

        public CategoryChip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            Font = Theme.Base;
            Cursor = Cursors.Hand;
            Height = Theme.S(36);
        }

        public void Fit()
        {
            int w = TextRenderer.MeasureText(Text, Font).Width + Theme.S(30);
            if (w < Theme.S(58)) w = Theme.S(58);
            Width = w;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = Theme.S(9);
            if (Selected)
            {
                Theme.FillRound(g, r, radius, Theme.Accent);
                Theme.Draw(g, Text, Theme.Bold, Color.White, r, Theme.CenterMid);
            }
            else
            {
                Theme.FillRound(g, r, radius, hover ? Theme.Hover : Color.White);
                Theme.StrokeRound(g, r, radius, Theme.BorderStrong, 1f);
                Theme.Draw(g, Text, Font, hover ? Theme.Text : Color.FromArgb(70, 77, 92), r, Theme.CenterMid);
            }
        }
    }

    /// <summary>配置卡片（头像 + 名称 + 编号）</summary>
    internal class ConfigTile : Control
    {
        public ProfileConfig Config { get; set; }
        public string NumberText { get; set; }
        public bool Selected { get; set; }

        private bool hover;

        public ConfigTile()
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
            if (Selected)
            {
                Theme.FillRound(g, r, radius, Theme.AccentSoft);
                Theme.StrokeRound(g, r, radius, Color.FromArgb(178, 197, 250), 1.4f);
            }
            else if (hover)
            {
                Theme.FillRound(g, r, radius, Color.FromArgb(246, 248, 252));
            }

            int d = Theme.S(52);
            int cx = (Width - d) / 2;
            int cy = Theme.S(9);
            Color av = Theme.AvatarColor(Config == null ? 0 : Config.Seq);
            using (SolidBrush b = new SolidBrush(av))
            {
                g.FillEllipse(b, cx, cy, d, d);
            }
            string initial = Rules.Initial(Config == null ? "?" : Config.Name);
            Theme.Draw(g, initial, Theme.AvatarFont, Color.White,
                       new Rectangle(cx, cy, d, d), TextFormatFlags.HorizontalCenter |
                       TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            Rectangle nameRect = new Rectangle(Theme.S(4), Theme.S(66), Width - Theme.S(8), Theme.S(22));
            Theme.Draw(g, Config == null ? "" : Config.Name, Theme.NameFont,
                       Selected ? Theme.Accent : Theme.Text, nameRect, Theme.CenterMid);

            Rectangle numRect = new Rectangle(Theme.S(4), Theme.S(88), Width - Theme.S(8), Theme.S(18));
            Theme.Draw(g, NumberText, Theme.Tiny, Theme.Muted, numRect, Theme.CenterMid);
        }
    }

    /// <summary>底部“选择浏览器”卡片</summary>
    internal class BrowserCard : Control
    {
        public string BrowserName { get; set; }
        public string BrowserVersion { get; set; }

        private bool hover;

        public BrowserCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            Cursor = Cursors.Hand;
            BrowserName = Lang.T("未选择");
            BrowserVersion = "";
            Size = new Size(Theme.S(300), Theme.S(48));
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRound(g, r, Theme.S(10), hover ? Color.FromArgb(246, 249, 255) : Theme.Soft);
            Theme.StrokeRound(g, r, Theme.S(10), hover ? Color.FromArgb(184, 202, 248) : Theme.Border, 1f);

            int d = Theme.S(28);
            int x = Theme.S(10);
            int y = (Height - d) / 2;
            Color c = Theme.Accent;
            string letter = "?";
            string n = BrowserName == null ? "" : BrowserName;
            if (n.IndexOf("Edge", StringComparison.OrdinalIgnoreCase) >= 0) { c = Color.FromArgb(0, 120, 212); letter = "e"; }
            else if (n.IndexOf("Chrome", StringComparison.OrdinalIgnoreCase) >= 0) { c = Color.FromArgb(52, 168, 83); letter = "C"; }
            else if (n.IndexOf("Firefox", StringComparison.OrdinalIgnoreCase) >= 0) { c = Color.FromArgb(232, 96, 28); letter = "F"; }
            else if (n.IndexOf("Brave", StringComparison.OrdinalIgnoreCase) >= 0) { c = Color.FromArgb(251, 84, 43); letter = "B"; }
            else c = Theme.Faint;
            Theme.FillRound(g, new Rectangle(x, y, d, d), Theme.S(8), Color.FromArgb(240, 244, 252));
            Theme.Draw(g, letter, Theme.Bold, c, new Rectangle(x, y, d, d), Theme.CenterMid);

            Rectangle t1 = new Rectangle(x + d + Theme.S(10), Theme.S(6), Width - (x + d + Theme.S(18)), Theme.S(20));
            Theme.Draw(g, Lang.T("选择浏览器"), Theme.NameFont, Theme.Text, t1, Theme.LeftMid);

            string sub = string.IsNullOrEmpty(BrowserVersion) ? (Lang.T("默认：") + n) : (Lang.T("默认：") + n + "  " + BrowserVersion);
            Rectangle t2 = new Rectangle(x + d + Theme.S(10), Theme.S(25), Width - (x + d + Theme.S(18)), Theme.S(16));
            Theme.Draw(g, sub, Theme.Tiny, Theme.Muted, t2, Theme.LeftMid);
        }
    }

    /// <summary>轻提示</summary>
    internal class Toast : Control
    {
        private readonly Timer timer;
        private bool isError;

        public Toast()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            Visible = false;
            Font = Theme.Small;
            timer = new Timer();
            timer.Interval = 2600;
            timer.Tick += delegate { timer.Stop(); Visible = false; };
        }

        public void Show(string text, bool error)
        {
            isError = error;
            Text = text;
            Font = Theme.Small;
            int w = TextRenderer.MeasureText(text, Font).Width + Theme.S(34);
            Height = Theme.S(32);
            Width = w;
            Visible = true;
            BringToFront();
            timer.Stop();
            timer.Start();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color bg = isError ? Color.FromArgb(253, 240, 240) : Color.FromArgb(236, 246, 240);
            Color bd = isError ? Color.FromArgb(246, 198, 198) : Color.FromArgb(198, 232, 213);
            Theme.FillRound(g, r, Theme.S(9), bg);
            Theme.StrokeRound(g, r, Theme.S(9), bd, 1f);
            Theme.Draw(g, Text, Font, isError ? Theme.Danger : Theme.Good, r, Theme.CenterMid);
        }
    }

    /// <summary>配置详情卡片</summary>
    internal class DetailCard : Panel
    {
        public ProfileConfig Config { get; set; }
        public Category Owner { get; set; }
        public string NumberText { get; set; }
        public string BrowserName { get; set; }
        public string BrowserPath { get; set; }
        public string ExtraArgs { get; set; }

        public readonly FlatButton BtnLaunch;
        public readonly FlatButton BtnFolder;
        public readonly FlatButton BtnCopy;

        public DetailCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Soft;
            NumberText = "";

            BtnLaunch = new FlatButton();
            BtnLaunch.Text = Lang.T("启动浏览器");
            BtnLaunch.Style = BtnStyle.Primary;
            BtnLaunch.BackColor = Theme.Soft;
            BtnLaunch.Font = Theme.Bold;

            BtnFolder = new FlatButton();
            BtnFolder.Text = Lang.T("打开目录");
            BtnFolder.Style = BtnStyle.Outline;
            BtnFolder.BackColor = Theme.Soft;

            BtnCopy = new FlatButton();
            BtnCopy.Text = Lang.T("复制命令");
            BtnCopy.Style = BtnStyle.Outline;
            BtnCopy.BackColor = Theme.Soft;

            Controls.Add(BtnLaunch);
            Controls.Add(BtnFolder);
            Controls.Add(BtnCopy);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            int h = Theme.S(38);
            int y = Height - Theme.S(18) - h;
            if (y < Theme.S(70)) y = Theme.S(70);
            BtnLaunch.SetBounds(Width - Theme.S(20) - Theme.S(120), y, Theme.S(120), h);
            BtnCopy.SetBounds(BtnLaunch.Left - Theme.S(10) - Theme.S(88), y, Theme.S(88), h);
            BtnFolder.SetBounds(BtnCopy.Left - Theme.S(10) - Theme.S(88), y, Theme.S(88), h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRound(g, r, Theme.S(13), Theme.Soft);
            Theme.StrokeRound(g, r, Theme.S(13), Theme.Border, 1f);

            if (Config == null)
            {
                Rectangle hint = new Rectangle(0, Height / 2 - Theme.S(34), Width, Theme.S(22));
                Theme.Draw(g, Lang.T("还没有选择配置"), Theme.H2, Color.FromArgb(178, 185, 198), hint, Theme.CenterMid);
                Rectangle hint2 = new Rectangle(0, Height / 2 - Theme.S(6), Width, Theme.S(20));
                Theme.Draw(g, Lang.T("点击上方「新建配置」创建独立的浏览器环境，双击头像即可启动"),
                           Theme.Small, Theme.Faint, hint2, Theme.CenterMid);

                string[] steps = new string[] { Lang.T("① 选择浏览器"), Lang.T("② 新建分类"), Lang.T("③ 新建配置"), Lang.T("④ 双击头像启动") };
                int gap = Theme.S(8);
                int[] ws = new int[steps.Length];
                int total = 0;
                for (int i = 0; i < steps.Length; i++)
                {
                    ws[i] = TextRenderer.MeasureText(g, steps[i], Theme.Tiny).Width + Theme.S(22);
                    total += ws[i];
                    if (i > 0) total += gap;
                }
                int x = (Width - total) / 2;
                int py = Height / 2 + Theme.S(24);
                int ph = Theme.S(28);
                if (py + ph > Height - Theme.S(12)) py = Height - Theme.S(12) - ph;
                for (int i = 0; i < steps.Length; i++)
                {
                    Rectangle pr = new Rectangle(x, py, ws[i], ph);
                    Theme.FillRound(g, pr, Theme.S(14), Color.White);
                    Theme.StrokeRound(g, pr, Theme.S(14), Theme.Border, 1f);
                    Theme.Draw(g, steps[i], Theme.Tiny, Theme.Muted, pr, Theme.CenterMid);
                    x += ws[i] + gap;
                }
                return;
            }

            int padX = Theme.S(20);
            int padY = Theme.S(16);
            int d = Theme.S(44);

            Color av = Theme.AvatarColor(Config.Seq);
            using (SolidBrush b = new SolidBrush(av))
            {
                g.FillEllipse(b, padX, padY, d, d);
            }
            Theme.Draw(g, Rules.Initial(Config.Name), Theme.AvatarFont, Color.White,
                       new Rectangle(padX, padY, d, d), Theme.CenterMid);

            int textX = padX + d + Theme.S(14);
            int nameW = Width - textX - Theme.S(200);
            if (nameW < Theme.S(80)) nameW = Theme.S(80);
            Rectangle nameRect = new Rectangle(textX, padY + Theme.S(2), nameW, Theme.S(26));
            Theme.Draw(g, Config.Name, Theme.H2, Theme.Text, nameRect, Theme.LeftMid);

            int namePxW = TextRenderer.MeasureText(g, Config.Name, Theme.H2).Width;
            int badgeX = textX + namePxW + Theme.S(12);
            string badge = Lang.T("编号 ") + NumberText;
            int badgeW = TextRenderer.MeasureText(g, badge, Theme.Tiny).Width + Theme.S(18);
            if (badgeX + badgeW < Width - Theme.S(24))
            {
                Rectangle br = new Rectangle(badgeX, padY + Theme.S(7), badgeW, Theme.S(20));
                Theme.FillRound(g, br, Theme.S(6), Color.White);
                Theme.StrokeRound(g, br, Theme.S(6), Theme.Border, 1f);
                Theme.Draw(g, badge, Theme.Tiny, Theme.Muted, br, Theme.CenterMid);
            }

            int rowY = padY + d + Theme.S(16);
            Rectangle lbl1 = new Rectangle(padX, rowY, Theme.S(56), Theme.S(18));
            Theme.Draw(g, Lang.T("数据目录"), Theme.Tiny, Theme.Muted, lbl1, Theme.LeftMid);
            Rectangle val1 = new Rectangle(padX + Theme.S(58), rowY, Width - padX * 2 - Theme.S(58), Theme.S(18));
            Theme.Draw(g, Config.Dir, Theme.Small, Theme.Text, val1, Theme.LeftMid);

            Rectangle lbl2 = new Rectangle(padX, rowY + Theme.S(24), Theme.S(56), Theme.S(18));
            Theme.Draw(g, Lang.T("启动命令"), Theme.Tiny, Theme.Muted, lbl2, Theme.LeftMid);
            Rectangle val2 = new Rectangle(padX + Theme.S(58), rowY + Theme.S(24),
                                           Width - padX * 2 - Theme.S(58), Theme.S(18));
            string exe = string.IsNullOrEmpty(BrowserPath) ? "chrome.exe" : BrowserPath;
            string cmd = "\"" + exe + "\"  " + BrowserFinder.ArgumentsFor(exe, Config.Dir, ExtraArgs);
            Theme.Draw(g, cmd, Theme.Mono, Theme.Muted, val2, Theme.LeftMid);

            int tipW = Width - padX * 2 - Theme.S(400);
            if (tipW < Theme.S(60)) tipW = Theme.S(60);
            Rectangle tip = new Rectangle(padX, Height - Theme.S(34), tipW, Theme.S(20));
            Theme.Draw(g, Lang.T("双击头像可直接启动 · 右键查看更多操作"), Theme.Tiny, Theme.Faint, tip, Theme.LeftMid);
        }
    }
}

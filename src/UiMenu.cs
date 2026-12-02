using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MultiBrowser
{
    /// <summary>统一风格的右键菜单（白底圆角、悬浮高亮、细分隔线）</summary>
    internal static class UiMenu
    {
        public static ContextMenuStrip Create(bool checkMargin)
        {
            ContextMenuStrip m = new ContextMenuStrip();
            m.Renderer = new MenuRenderer();
            m.BackColor = Color.White;
            m.ForeColor = Theme.Text;
            m.Font = Theme.Base;
            m.ShowImageMargin = checkMargin;
            m.ShowCheckMargin = checkMargin;
            m.DropShadowEnabled = true;
            m.Padding = new Padding(Theme.S(3), Theme.S(5), Theme.S(3), Theme.S(5));
            m.Opened += delegate
            {
                StyleItems(m);
                RoundRegion(m);
            };
            m.SizeChanged += delegate { RoundRegion(m); };
            return m;
        }

        private static void StyleItems(ContextMenuStrip m)
        {
            for (int i = 0; i < m.Items.Count; i++)
            {
                ToolStripItem it = m.Items[i];
                if (it is ToolStripSeparator)
                {
                    it.AutoSize = false;
                    it.Height = Theme.S(9);
                    continue;
                }
                it.Font = Theme.Base;
                it.Padding = new Padding(Theme.S(10), Theme.S(5), Theme.S(24), Theme.S(5));
            }
        }

        private static void RoundRegion(Control c)
        {
            if (c.Width <= 2 || c.Height <= 2) return;
            try
            {
                using (GraphicsPath p = Theme.Round(new Rectangle(0, 0, c.Width, c.Height), Theme.S(8)))
                {
                    Region old = c.Region;
                    c.Region = new Region(p);
                    if (old != null) old.Dispose();
                }
            }
            catch { }
        }
    }

    internal class MenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Color.White; } }
        public override Color ImageMarginGradientBegin { get { return Color.White; } }
        public override Color ImageMarginGradientMiddle { get { return Color.White; } }
        public override Color ImageMarginGradientEnd { get { return Color.White; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color MenuItemBorder { get { return Color.Transparent; } }
        public override Color MenuItemSelected { get { return Theme.AccentSoft; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.AccentSoft; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.AccentSoft; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Color.White; } }
        public override Color CheckBackground { get { return Color.Transparent; } }
        public override Color CheckSelectedBackground { get { return Color.Transparent; } }
        public override Color CheckPressedBackground { get { return Color.Transparent; } }
    }

    internal class MenuRenderer : ToolStripProfessionalRenderer
    {
        public MenuRenderer() : base(new MenuColors())
        {
            RoundedEdges = true;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Color.White);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            using (GraphicsPath p = Theme.Round(r, Theme.S(8)))
            using (Pen pen = new Pen(Theme.BorderStrong, 1f))
            {
                g.DrawPath(pen, p);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            ToolStripItem item = e.Item;
            if (!item.Selected || !item.Enabled) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(Theme.S(4), 0, item.Width - Theme.S(8), item.Height);
            Theme.FillRound(g, r, Theme.S(6), Theme.AccentSoft);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (!e.Item.Enabled) e.TextColor = Theme.Faint;
            else if (e.Item.Selected) e.TextColor = Theme.Accent;
            else e.TextColor = Theme.Text;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle b = e.Item.Bounds;
            int y = b.Height / 2;
            using (Pen pen = new Pen(Theme.Border, 1f))
            {
                g.DrawLine(pen, b.Left + Theme.S(10), y, b.Right - Theme.S(10), y);
            }
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = e.ImageRectangle;
            using (Pen pen = new Pen(Theme.Accent, Math.Max(1.6f, Theme.S(1.6f))))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float cx = r.Left + r.Width / 2f;
                float cy = r.Top + r.Height / 2f;
                float s = Theme.S(5f);
                g.DrawLines(pen, new PointF[]
                {
                    new PointF(cx - s, cy),
                    new PointF(cx - s * 0.25f, cy + s * 0.75f),
                    new PointF(cx + s, cy - s * 0.8f)
                });
            }
        }
    }
}

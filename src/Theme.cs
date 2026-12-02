using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MultiBrowser
{
    internal static class Theme
    {
        /// <summary>DPI 缩放系数（96dpi = 1.0）</summary>
        public static float Scale = 1f;

        public static readonly Color Bg = Color.FromArgb(243, 245, 249);
        public static readonly Color Surface = Color.White;
        public static readonly Color Soft = Color.FromArgb(248, 250, 253);
        public static readonly Color Border = Color.FromArgb(229, 233, 241);
        public static readonly Color BorderStrong = Color.FromArgb(209, 215, 227);
        public static readonly Color Text = Color.FromArgb(28, 32, 42);
        public static readonly Color Muted = Color.FromArgb(130, 138, 154);
        public static readonly Color Faint = Color.FromArgb(163, 170, 184);
        public static readonly Color Accent = Color.FromArgb(56, 103, 240);
        public static readonly Color AccentDark = Color.FromArgb(33, 76, 206);
        public static readonly Color AccentSoft = Color.FromArgb(235, 241, 255);
        public static readonly Color Danger = Color.FromArgb(214, 62, 62);
        public static readonly Color DangerSoft = Color.FromArgb(253, 240, 240);
        public static readonly Color Good = Color.FromArgb(28, 156, 100);
        public static readonly Color Hover = Color.FromArgb(240, 244, 250);

        public static readonly Font Base = new Font("Microsoft YaHei UI", 9F);
        public static readonly Font Small = new Font("Microsoft YaHei UI", 8F);
        public static readonly Font Tiny = new Font("Microsoft YaHei UI", 7.5F);
        public static readonly Font Bold = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        public static readonly Font NameFont = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
        public static readonly Font H2 = new Font("Microsoft YaHei UI", 12.5F, FontStyle.Bold);
        public static readonly Font H1 = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
        public static readonly Font AvatarFont = new Font("Microsoft YaHei UI", 14.5F, FontStyle.Bold);
        public static readonly Font Mono = new Font("Consolas", 8.5F);
        public static readonly Font Glyph = new Font("Segoe MDL2 Assets", 10F);

        public static readonly Color[] Avatars = new Color[]
        {
            Color.FromArgb(72, 118, 245),
            Color.FromArgb(123, 91, 246),
            Color.FromArgb(14, 165, 160),
            Color.FromArgb(56, 168, 108),
            Color.FromArgb(230, 145, 45),
            Color.FromArgb(224, 91, 140),
            Color.FromArgb(64, 145, 214),
            Color.FromArgb(150, 118, 74)
        };

        public static int S(float v)
        {
            return (int)Math.Round(v * Scale);
        }

        public static Color AvatarColor(int seed)
        {
            int i = seed % Avatars.Length;
            if (i < 0) i += Avatars.Length;
            return Avatars[i];
        }

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) { p.AddRectangle(r); return p; }
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 1) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static GraphicsPath RoundF(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) { p.AddRectangle(r); return p; }
            float d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 1) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>浮点矩形填充：边缘不被控件边界裁掉，圆角才完整</summary>
        public static void FillRoundF(Graphics g, RectangleF r, float radius, Color c)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = RoundF(r, radius))
            using (SolidBrush b = new SolidBrush(c))
            {
                g.FillPath(b, p);
            }
        }

        public static void StrokeRoundF(Graphics g, RectangleF r, float radius, Color c, float w)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = RoundF(r, radius))
            using (Pen pen = new Pen(c, w))
            {
                g.DrawPath(pen, p);
            }
        }
        public static void FillRound(Graphics g, Rectangle r, int radius, Color c)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = Round(r, radius))
            using (SolidBrush b = new SolidBrush(c))
            {
                g.FillPath(b, p);
            }
        }

        public static void StrokeRound(Graphics g, Rectangle r, int radius, Color c, float w)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            // 内缩 1px：描边不压在控件边界上，右边和下边不会被窗口裁掉
            Rectangle rr = new Rectangle(r.X + 1, r.Y + 1, Math.Max(1, r.Width - 2), Math.Max(1, r.Height - 2));
            using (GraphicsPath p = Round(rr, radius))
            using (Pen pen = new Pen(c, w))
            {
                g.DrawPath(pen, p);
            }
        }

        public static void Draw(Graphics g, string text, Font f, Color c, Rectangle r, TextFormatFlags flags)
        {
            if (string.IsNullOrEmpty(text)) return;
            TextRenderer.DrawText(g, text, f, r, c, flags | TextFormatFlags.NoPadding);
        }

        public const TextFormatFlags LeftMid =
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;

        public const TextFormatFlags CenterMid =
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;

        public static string Ellipsize(Graphics g, string text, Font f, int maxWidth)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (TextRenderer.MeasureText(g, text, f).Width <= maxWidth) return text;
            string s = text;
            while (s.Length > 1)
            {
                s = s.Substring(0, s.Length - 1);
                if (TextRenderer.MeasureText(g, s + "…", f).Width <= maxWidth) return s + "…";
            }
            return "…";
        }

        public static void ApplyDpi()
        {
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    Scale = g.DpiX / 96f;
                }
            }
            catch { Scale = 1f; }
            if (Scale < 0.75f) Scale = 0.75f;
            if (Scale > 3f) Scale = 3f;
        }
    }
}

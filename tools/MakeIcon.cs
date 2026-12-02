using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class MakeIcon
{
    private static GraphicsPath Round(float x, float y, float w, float h, float r)
    {
        GraphicsPath p = new GraphicsPath();
        float d = r * 2;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static byte[] RenderPng(int s)
    {
        using (Bitmap bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // 底：圆角方块 + 蓝紫渐变
            using (GraphicsPath bg = Round(0, 0, s, s, s * 0.26f))
            using (LinearGradientBrush lb = new LinearGradientBrush(
                       new Point(0, 0), new Point(s, s),
                       Color.FromArgb(255, 105, 134, 255), Color.FromArgb(255, 46, 70, 200)))
            {
                g.FillPath(lb, bg);
            }

            // 后面那张窗口（半透明，制造“多开”的层叠感）
            using (GraphicsPath back = Round(s * 0.315f, s * 0.155f, s * 0.44f, s * 0.40f, s * 0.075f))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(118, 255, 255, 255)))
            {
                g.FillPath(b, back);
            }

            // 前面那张窗口
            using (GraphicsPath front = Round(s * 0.145f, s * 0.335f, s * 0.50f, s * 0.44f, s * 0.075f))
            using (SolidBrush b = new SolidBrush(Color.White))
            {
                g.FillPath(b, front);
            }

            // 标题栏三个点
            using (SolidBrush dot = new SolidBrush(Color.FromArgb(255, 66, 104, 226)))
            {
                float r = Math.Max(1f, s * 0.026f);
                for (int k = 0; k < 3; k++)
                {
                    float cx = s * 0.225f + k * (s * 0.079f);
                    float cy = s * 0.428f;
                    g.FillEllipse(dot, cx - r, cy - r, r * 2, r * 2);
                }
            }

            // 内容两条短线
            using (SolidBrush line = new SolidBrush(Color.FromArgb(120, 86, 118, 225)))
            {
                float h = Math.Max(1f, s * 0.035f);
                g.FillRectangle(line, s * 0.235f, s * 0.535f, s * 0.32f, h);
                g.FillRectangle(line, s * 0.235f, s * 0.635f, s * 0.20f, h);
            }

            // 右下角小徽章：代表“另一个账号”
            float bd = s * 0.30f;
            float bx = s * 0.60f;
            float by = s * 0.60f;
            using (SolidBrush ring = new SolidBrush(Color.White))
            {
                g.FillEllipse(ring, bx - s * 0.018f, by - s * 0.018f, bd + s * 0.036f, bd + s * 0.036f);
            }
            using (LinearGradientBrush badge = new LinearGradientBrush(
                       new PointF(bx, by), new PointF(bx + bd, by + bd),
                       Color.FromArgb(255, 46, 196, 168), Color.FromArgb(255, 12, 158, 150)))
            {
                g.FillEllipse(badge, bx, by, bd, bd);
            }
            using (SolidBrush head = new SolidBrush(Color.White))
            {
                float hr = bd * 0.17f;
                g.FillEllipse(head, bx + bd * 0.5f - hr, by + bd * 0.24f, hr * 2, hr * 2);
                g.FillEllipse(head, bx + bd * 0.5f - bd * 0.26f, by + bd * 0.52f, bd * 0.52f, bd * 0.42f);
            }

            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }
    }
    private static void Main(string[] args)
    {
        string root = args.Length > 0 ? args[0] : ".";
        int[] sizes = new int[] { 256, 64, 48, 32, 16 };
        List<byte[]> pngs = new List<byte[]>();
        for (int i = 0; i < sizes.Length; i++) pngs.Add(RenderPng(sizes[i]));

        string preview = Path.Combine(root, "shots", "icon-preview.png");
        File.WriteAllBytes(preview, RenderPng(256));

        string ico = Path.Combine(root, "src", "app.ico");
        using (FileStream fs = new FileStream(ico, FileMode.Create, FileAccess.Write))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0);
            bw.Write((ushort)1);
            bw.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                bw.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                bw.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)pngs[i].Length);
                bw.Write((uint)offset);
                offset += pngs[i].Length;
            }
            for (int i = 0; i < pngs.Count; i++) bw.Write(pngs[i]);
        }
        Console.WriteLine("icon written " + ico + " " + new FileInfo(ico).Length + " bytes");
    }
}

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

            using (GraphicsPath bg = Round(0, 0, s, s, s * 0.24f))
            using (LinearGradientBrush lb = new LinearGradientBrush(
                       new Point(0, 0), new Point(s, s),
                       Color.FromArgb(255, 92, 132, 250), Color.FromArgb(255, 38, 78, 214)))
            {
                g.FillPath(lb, bg);
            }

            using (GraphicsPath back = Round(s * 0.30f, s * 0.20f, s * 0.44f, s * 0.44f, s * 0.07f))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
            {
                g.FillPath(b, back);
            }

            using (GraphicsPath front = Round(s * 0.17f, s * 0.35f, s * 0.50f, s * 0.43f, s * 0.07f))
            using (SolidBrush b = new SolidBrush(Color.White))
            {
                g.FillPath(b, front);
            }

            using (SolidBrush dot = new SolidBrush(Color.FromArgb(255, 62, 102, 228)))
            {
                float r = Math.Max(1f, s * 0.025f);
                for (int i = 0; i < 3; i++)
                {
                    float cx = s * 0.255f + i * (s * 0.078f);
                    float cy = s * 0.445f;
                    g.FillEllipse(dot, cx - r, cy - r, r * 2, r * 2);
                }
            }

            float lw = Math.Max(1f, s * 0.02f);
            using (Pen pen = new Pen(Color.FromArgb(70, 62, 102, 228), lw))
            {
                g.DrawLine(pen, s * 0.21f, s * 0.505f, s * 0.63f, s * 0.505f);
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

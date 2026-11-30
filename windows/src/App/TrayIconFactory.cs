using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace BirdcageApp
{
    public static class TrayIconFactory
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public static Icon CreateBirdIcon(bool isCaged, bool passActive)
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                Color accent = isCaged
                    ? Color.FromArgb(255, 34, 197, 94)    // Green when caged
                    : (passActive ? Color.FromArgb(255, 245, 158, 11) : Color.FromArgb(255, 239, 68, 68));

                // Draw cute stylized bird silhouette in center
                using (Brush bodyBrush = new SolidBrush(isCaged ? Color.FromArgb(225, 244, 244, 246) : accent))
                {
                    // Bird body
                    g.FillEllipse(bodyBrush, 9, 13, 13, 10);
                    // Bird head
                    g.FillEllipse(bodyBrush, 16, 8, 8, 8);
                    // Tail wing
                    PointF[] tail = new PointF[]
                    {
                        new PointF(10, 17),
                        new PointF(5, 13),
                        new PointF(7, 20)
                    };
                    g.FillPolygon(bodyBrush, tail);
                }

                // Beak
                using (Brush beakBrush = new SolidBrush(Color.FromArgb(255, 250, 204, 21)))
                {
                    PointF[] beak = new PointF[]
                    {
                        new PointF(23, 10.5f),
                        new PointF(27, 12.0f),
                        new PointF(23, 13.5f)
                    };
                    g.FillPolygon(beakBrush, beak);
                }

                // Eye
                using (Brush eyeBrush = new SolidBrush(Color.FromArgb(255, 18, 18, 22)))
                {
                    g.FillEllipse(eyeBrush, 19.5f, 10.2f, 2.0f, 2.0f);
                }

                if (isCaged)
                {
                    // Draw crisp domed birdcage bars around the bird!
                    using (Pen cagePen = new Pen(Color.FromArgb(255, 34, 197, 94), 2.1f))
                    {
                        cagePen.StartCap = LineCap.Round;
                        cagePen.EndCap = LineCap.Round;
                        cagePen.LineJoin = LineJoin.Round;

                        // Top hanging ring
                        g.DrawEllipse(cagePen, 13.5f, 1.5f, 5f, 3.8f);

                        // Dome + left/right walls + base
                        GraphicsPath path = new GraphicsPath();
                        path.AddArc(4.5f, 5.5f, 23f, 20f, 180f, 180f);
                        path.AddLine(27.5f, 15.5f, 27.5f, 28f);
                        path.AddLine(27.5f, 28f, 4.5f, 28f);
                        path.AddLine(4.5f, 28f, 4.5f, 15.5f);
                        g.DrawPath(cagePen, path);
                    }

                    using (Pen barPen = new Pen(Color.FromArgb(230, 34, 197, 94), 1.6f))
                    {
                        g.DrawLine(barPen, 10.5f, 7.2f, 10.5f, 28f);
                        g.DrawLine(barPen, 16.0f, 5.5f, 16.0f, 28f);
                        g.DrawLine(barPen, 21.5f, 7.2f, 21.5f, 28f);
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                Icon temp = Icon.FromHandle(hIcon);
                Icon cloned = (Icon)temp.Clone();
                DestroyIcon(hIcon);
                return cloned;
            }
        }
    }
}


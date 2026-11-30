// PhotoMoon.cs - drawing helpers for the photo (original) LiveMoon wallpaper:
// a sky that follows the local time, a star field with a faint Milky Way, earthshine on
// the moon's dark side, a soft glow, and an info panel. C# 5 (Windows PowerShell 5.1).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace PhotoMoon
{
    public static class Photo
    {
        static double Smooth(double e0, double e1, double x) { double t = (x - e0) / (e1 - e0); t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }
        static double Gauss(double x, double mu, double s) { double d = (x - mu) / s; return Math.Exp(-d * d); }
        static double Lerp(double a, double b, double t) { return a + (b - a) * t; }
        static int Clamp255(double v) { return v < 0 ? 0 : v > 255 ? 255 : (int)v; }

        static double Hash(int x, int y, int s)
        {
            unchecked { uint h = (uint)(x * 374761393) + (uint)(y * 668265263) + (uint)(s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFFFF) / 16777216.0; }
        }
        static double Noise(double x, double y, int s)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y); double xf = x - xi, yf = y - yi;
            double u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            double a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }
        static double Fbm(double x, double y, int s)
        {
            double sum = 0, amp = 0.5, norm = 0;
            for (int i = 0; i < 5; i++) { sum += amp * Noise(x, y, s + i * 17); norm += amp; x *= 2.03; y *= 2.03; amp *= 0.5; }
            return sum / norm;
        }

        /// <summary>How "daytime" (0..1) and "twilight" (0..1) the local hour is.</summary>
        public static void SkyPhase(double hour, out double day, out double twilight)
        {
            day = Smooth(6.5, 8.5, hour) * (1 - Smooth(16.5, 18.5, hour));
            twilight = Math.Max(Gauss(hour, 6.3, 0.9), Gauss(hour, 18.2, 0.9)) * (1 - day * 0.6);
        }

        /// <summary>Sky gradient + stars + Milky Way. skyByTime=false gives a plain night sky.</summary>
        public static Bitmap Background(int w, int h, double localHour, int seed, bool skyByTime, bool stars, double starAmount)
        {
            double day = 0, tw = 0;
            if (skyByTime) SkyPhase(localHour, out day, out tw);
            // top / bottom colours: night, day, twilight
            double[] nT = { 2, 3, 9 }, nB = { 8, 11, 26 };
            double[] dT = { 18, 40, 92 }, dB = { 70, 112, 170 };
            double[] tT = { 14, 18, 52 }, tB = { 168, 92, 110 };
            double[] top = new double[3], bot = new double[3];
            for (int i = 0; i < 3; i++)
            {
                top[i] = Lerp(Lerp(nT[i], dT[i], day), tT[i], tw);
                bot[i] = Lerp(Lerp(nB[i], dB[i], day), tB[i], tw);
            }
            int[] px = new int[w * h];
            Random rnd = new Random(seed);
            for (int y = 0; y < h; y++)
            {
                double t = Math.Pow(y / (double)(h - 1), 1.6);
                for (int x = 0; x < w; x++)
                {
                    double n = (Hash(x, y, 7) - 0.5) * 1.6;          // tiny noise: no visible banding
                    px[y * w + x] = unchecked((int)0xFF000000) | (Clamp255(Lerp(top[0], bot[0], t) + n) << 16)
                                  | (Clamp255(Lerp(top[1], bot[1], t) + n) << 8) | Clamp255(Lerp(top[2], bot[2], t) + n);
                }
            }

            double vis = (1 - day) * (1 - 0.55 * tw);               // stars fade out by day / at twilight
            if (stars && vis > 0.03)
            {
                // Milky Way: a soft diagonal band of light with dense faint stars
                for (int y = 0; y < h; y += 1)
                    for (int x = 0; x < w; x += 1)
                    {
                        double bx = x / (double)w, by = y / (double)h;
                        double d = Math.Abs((by - 0.15) - (bx - 0.1) * 0.55) / 0.16;
                        double e = Math.Exp(-d * d);
                        if (e < 0.04) continue;                       // outside the band: skip the noise maths
                        double band = e * Fbm(x / 160.0, y / 160.0, seed) * Fbm(x / 40.0, y / 40.0, seed + 9);
                        if (band < 0.02) continue;
                        int add = (int)(band * 55 * vis);
                        int c = px[y * w + x];
                        px[y * w + x] = unchecked((int)0xFF000000) | (Clamp255(((c >> 16) & 255) + add * 0.9) << 16)
                                      | (Clamp255(((c >> 8) & 255) + add * 0.92) << 8) | Clamp255((c & 255) + add);
                        if (rnd.NextDouble() < band * 0.05 * starAmount) Star(px, w, h, x, y, 0.25 + rnd.NextDouble() * 0.35 * vis, rnd, false);
                    }
                int count = (int)(w * h / 700.0 * starAmount);
                for (int i = 0; i < count; i++)
                {
                    double b = Math.Pow(rnd.NextDouble(), 5.5);
                    Star(px, w, h, rnd.Next(w), rnd.Next(h), (0.18 + 0.82 * b) * vis, rnd, b > 0.55);
                }
            }

            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < h; y++) Marshal.Copy(px, y * w, new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride), w);
            bmp.UnlockBits(bd);
            return bmp;
        }

        static void Star(int[] px, int w, int h, int x, int y, double a, Random r, bool big)
        {
            double tint = r.NextDouble();
            int sr = tint < 0.2 ? 255 : tint < 0.8 ? 235 : 200, sg = tint < 0.2 ? 236 : 240, sb = tint < 0.2 ? 210 : 255;
            Add(px, w, h, x, y, sr, sg, sb, a);
            if (big)
            {
                double s = a * 0.35;
                Add(px, w, h, x - 1, y, sr, sg, sb, s); Add(px, w, h, x + 1, y, sr, sg, sb, s);
                Add(px, w, h, x, y - 1, sr, sg, sb, s); Add(px, w, h, x, y + 1, sr, sg, sb, s);
            }
        }

        static void Add(int[] px, int w, int h, int x, int y, int r, int g, int b, double a)
        {
            if (x < 0 || y < 0 || x >= w || y >= h || a <= 0) return;
            int c = px[y * w + x];
            int cr = (c >> 16) & 255, cg = (c >> 8) & 255, cb = c & 255;
            px[y * w + x] = unchecked((int)0xFF000000) | (Clamp255(cr + (r - cr) * a) << 16) | (Clamp255(cg + (g - cg) * a) << 8) | Clamp255(cb + (b - cb) * a);
        }

        /// <summary>Soft glow behind the moon, brighter the more of the moon is lit.</summary>
        public static void Glow(Graphics g, float cx, float cy, float r, double lit, double strength)
        {
            float gr = r * 1.55f;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(cx - gr, cy - gr, gr * 2, gr * 2);
                using (PathGradientBrush br = new PathGradientBrush(path))
                {
                    int a = Clamp255((25 + 70 * lit) * strength);
                    br.CenterColor = Color.FromArgb(a, 200, 210, 255);
                    br.SurroundColors = new Color[] { Color.FromArgb(0, 200, 210, 255) };
                    br.FocusScales = new PointF(0.55f, 0.55f);
                    g.FillEllipse(br, cx - gr, cy - gr, gr * 2, gr * 2);
                }
            }
        }

        /// <summary>Blend this hour's moon (a) into the next (b) by t, add earthshine from a
        /// full-moon picture onto the dark side, and paint the disc over the sky at (ox, oy).
        /// a, b, full: same size, moon centred, black outside the disc. rDisc: disc radius in px.</summary>
        public static void Moon(Bitmap canvas, Bitmap a, Bitmap b, Bitmap full, double t, int ox, int oy, double rDisc, double earthshine)
        {
            int n = a.Width;
            int[] pa = Pixels(a), pb = Pixels(b), pf = full != null ? Pixels(full) : null;
            Rectangle area = Rectangle.Intersect(new Rectangle(ox, oy, n, n), new Rectangle(0, 0, canvas.Width, canvas.Height));
            BitmapData cd = canvas.LockBits(area, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int[] row = new int[area.Width];
            double c0 = (n - 1) / 2.0;
            for (int y = 0; y < area.Height; y++)
            {
                IntPtr rp = new IntPtr(cd.Scan0.ToInt64() + (long)y * cd.Stride);
                Marshal.Copy(rp, row, 0, area.Width);
                int sy = area.Y + y - oy;
                for (int x = 0; x < area.Width; x++)
                {
                    int sx = area.X + x - ox;
                    double d = Math.Sqrt((sx - c0) * (sx - c0) + (sy - c0) * (sy - c0));
                    double cover = rDisc - d + 0.5;                  // anti-aliased disc edge
                    if (cover <= 0) continue;
                    if (cover > 1) cover = 1;
                    int i = sy * n + sx, ca = pa[i], cb = pb[i];
                    double r = Lerp((ca >> 16) & 255, (cb >> 16) & 255, t);
                    double g = Lerp((ca >> 8) & 255, (cb >> 8) & 255, t);
                    double bl = Lerp(ca & 255, cb & 255, t);
                    if (pf != null && earthshine > 0)
                    {
                        // earthshine: faint bluish copy of the full moon, only where the moon is unlit
                        double lum = (r + g + bl) / (3 * 255.0);
                        double k = earthshine * Math.Max(0, 1 - lum * 4);
                        int cf = pf[i];
                        r += ((cf >> 16) & 255) * k * 0.80; g += ((cf >> 8) & 255) * k * 0.88; bl += (cf & 255) * k * 1.05;
                        // the unlit disc still hides the sky: never fully transparent
                        r = Math.Max(r, 6); g = Math.Max(g, 7); bl = Math.Max(bl, 11);
                    }
                    int bg = row[x];
                    row[x] = unchecked((int)0xFF000000)
                           | (Clamp255(Lerp((bg >> 16) & 255, r, cover)) << 16)
                           | (Clamp255(Lerp((bg >> 8) & 255, g, cover)) << 8)
                           | Clamp255(Lerp(bg & 255, bl, cover));
                }
                Marshal.Copy(row, 0, rp, area.Width);
            }
            canvas.UnlockBits(cd);
        }

        static int[] Pixels(Bitmap b)
        {
            int[] p = new int[b.Width * b.Height];
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < b.Height; y++) Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), p, y * b.Width, b.Width);
            b.UnlockBits(d);
            return p;
        }

        /// <summary>Info panel, bottom-right: a title line and smaller detail lines, with a soft shadow.</summary>
        public static void Info(Graphics g, int w, int h, string title, string[] lines, string eventLine)
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = h / 1080f;
            using (Font ft = new Font("Segoe UI Light", 30 * scale, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font fl = new Font("Segoe UI", 17 * scale, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font fe = new Font("Segoe UI Semibold", 18 * scale, FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Far;
                float right = w - 48 * scale, y = h - 120 * scale - lines.Length * 24 * scale - (eventLine != null ? 30 * scale : 0);
                Text(g, title, ft, right, y, sf, Color.FromArgb(235, 236, 240, 255)); y += 42 * scale;
                foreach (string l in lines) { Text(g, l, fl, right, y, sf, Color.FromArgb(200, 214, 220, 240)); y += 24 * scale; }
                if (eventLine != null) Text(g, eventLine, fe, right, y + 4 * scale, sf, Color.FromArgb(240, 255, 214, 160));
            }
        }

        static void Text(Graphics g, string s, Font f, float right, float y, StringFormat sf, Color c)
        {
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(c.A / 2, 0, 0, 0)))
                g.DrawString(s, f, sh, new RectangleF(0, y + 2, right + 2, 200), sf);
            using (SolidBrush b = new SolidBrush(c))
                g.DrawString(s, f, b, new RectangleF(0, y, right, 200), sf);
        }
    }
}

// Tiles.cs - draws the pixel-moon icon frames (glassy night tile, glowing outline,
// clouds, sparkle, crescent) and places a moon-toned version of each app logo inside.
// Art grid is 30x30: at the desktop's 60 px icon size every art pixel is exactly 2x2.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace MoonIcons
{
    public static class Tiles
    {
        public const int G = 30;

        static int C(int rgb) { return unchecked((int)0xFF000000) | rgb; }
        static int A(int rgb, double a) { return ((int)(Math.Max(0, Math.Min(1, a)) * 255) << 24) | (rgb & 0xFFFFFF); }

        static readonly int[] B4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static double Bayer(int x, int y) { return (B4[(y & 3) * 4 + (x & 3)] + 0.5) / 16.0; }
        static int Dither(double v, int n, int x, int y)
        {
            int i = (int)(v * (n - 1) + Bayer(x, y));
            return i < 0 ? 0 : (i >= n ? n - 1 : i);
        }

        // palette sampled from the reference sheets
        static readonly int[] FILL = { C(0x0e0b2c), C(0x130f38), C(0x181344), C(0x1e1852), C(0x261e62) };   // glass, top -> bottom
        static readonly int[] CLOUD = { C(0x3b2d84), C(0x5a45a8), C(0x8064c8), C(0xb193e2), C(0xd9b6ec) };
        const int OUT_HI = 0xffd2ec, OUT_PINK = 0xe8a6e6, OUT_MID = 0xb08cf0, OUT_LO = 0x7d5fd6;
        const int INNER_LINE = 0x2e2272, GLOW = 0x8a6ae0, CREAM = 0xffeccc, SPARK_ARM = 0xd9c2ff, DUST = 0x7f72c4;

        // ------------------------------------------------------------ shapes
        // Each shape answers "is the art pixel (x,y) inside?" using coordinates u,v in about [-1,1].
        public static bool Inside(string shape, int x, int y)
        {
            double u = (x + 0.5 - G / 2.0) / (G / 2.0 - 1.5), v = (y + 0.5 - G / 2.0) / (G / 2.0 - 1.5);
            switch (shape)
            {
                case "circle": return u * u + v * v <= 1.0;
                // all shapes are tuned to roughly the same area (~3.2 units) so no frame
                // looks bigger or smaller than its neighbours on the desktop
                case "octagon": return Math.Abs(u) <= 0.98 && Math.Abs(v) <= 0.98 && Math.Abs(u) + Math.Abs(v) <= 1.42;
                case "hexagon": return Math.Abs(v) <= 0.96 && Math.Abs(u) + 0.5 * Math.Abs(v) <= 1.08;
                case "diamond":
                    {
                        double p = (u + v) / Math.Sqrt(2), q = (u - v) / Math.Sqrt(2);
                        return RoundRect(p, q, 0.80, 0.80, 0.24);
                    }
                case "cloud":
                    {
                        double[][] c = {
                            new double[] { 0, 0.05, 0.62 }, new double[] { 0, -0.48, 0.46 }, new double[] { -0.52, -0.2, 0.44 },
                            new double[] { 0.52, -0.2, 0.44 }, new double[] { -0.5, 0.42, 0.46 }, new double[] { 0.5, 0.42, 0.46 },
                            new double[] { 0, 0.55, 0.42 } };
                        foreach (double[] k in c) if ((u - k[0]) * (u - k[0]) + (v - k[1]) * (v - k[1]) <= k[2] * k[2]) return true;
                        return false;
                    }
                case "folder":
                    {
                        if (RoundRect(u, v - 0.08, 0.95, 0.80, 0.22)) return true;               // body
                        return v >= -0.95 && v <= -0.5 && u >= -0.95 && u <= -0.05 + (v + 0.95) * 0.4 && !(u < -0.8 && v < -0.8);  // tab
                    }
                default: return RoundRect(u, v, 0.91, 0.91, 0.32);                                // "roundsq"
            }
        }

        static bool RoundRect(double u, double v, double hw, double hh, double r)
        {
            double ax = Math.Abs(u), ay = Math.Abs(v);
            if (ax > hw || ay > hh) return false;
            double cx = ax - (hw - r), cy = ay - (hh - r);
            if (cx > 0 && cy > 0) return cx * cx + cy * cy <= r * r;
            return true;
        }

        public static bool HasClouds(string shape) { return shape != "cloud"; }

        // ------------------------------------------------------------ logo recolouring
        /// <summary>Keep the brand's hue but pull it into creamy pastel moon tones:
        /// lower saturation, lifted brightness, cream highlights, lavender shadows.</summary>
        public static int MoonTone(int r, int g, int b)
        {
            double R = r / 255.0, Gc = g / 255.0, B = b / 255.0;
            double max = Math.Max(R, Math.Max(Gc, B)), min = Math.Min(R, Math.Min(Gc, B));
            double h = 0, s = max == 0 ? 0 : (max - min) / max, val = max;
            if (max != min)
            {
                double d = max - min;
                if (max == R) h = ((Gc - B) / d + (Gc < B ? 6 : 0)) / 6;
                else if (max == Gc) h = ((B - R) / d + 2) / 6;
                else h = ((R - Gc) / d + 4) / 6;
            }
            s *= 0.68;                          // softer colours
            val = 0.30 + 0.70 * val;            // never pitch black
            double[] rgb = Hsv(h, s, val);
            // split-tone: cream into the lights, lavender into the darks
            double lt = Math.Max(0, (val - 0.6) / 0.4) * 0.30;
            double dk = Math.Max(0, (0.55 - val) / 0.25) * 0.45;
            double[] cream = { 1.0, 0.93, 0.83 }, lav = { 0.22, 0.17, 0.45 };
            for (int i = 0; i < 3; i++) { rgb[i] = rgb[i] * (1 - lt) + cream[i] * lt; rgb[i] = rgb[i] * (1 - dk) + lav[i] * dk; }
            return C(((int)(rgb[0] * 255) << 16) | ((int)(rgb[1] * 255) << 8) | (int)(rgb[2] * 255));
        }

        static double[] Hsv(double h, double s, double v)
        {
            int i = (int)Math.Floor(h * 6) % 6; double f = h * 6 - Math.Floor(h * 6);
            double p = v * (1 - s), q = v * (1 - f * s), t = v * (1 - (1 - f) * s);
            switch (i)
            {
                case 0: return new double[] { v, t, p };
                case 1: return new double[] { q, v, p };
                case 2: return new double[] { p, v, t };
                case 3: return new double[] { p, q, v };
                case 4: return new double[] { t, p, v };
                default: return new double[] { v, p, q };
            }
        }

        /// <summary>Shrink a 256 px icon to an n x n pixel-art logo (alpha-weighted averages,
        /// hard edges), cropped to its visible part and centred.</summary>
        public static int[] PixelLogo(Bitmap src, int n) { return PixelLogo(src, n, false); }

        /// <summary>removePlate: drop a white/near-white background tile that some app icons
        /// come with (flood-filled from the edges); a dark mark left behind is turned cream.</summary>
        public static int[] PixelLogo(Bitmap src, int n, bool removePlate) { return PixelLogo(src, n, removePlate, true); }

        /// <summary>Zoom (0.3..1): how much of the icon to keep, from the centre. Picture-like
        /// icons (a character on a background) read better zoomed in.</summary>
        public static double Zoom = 1.0;

        public static int[] PixelLogo(Bitmap src, int n, bool removePlate, bool tone)
        {
            int w = src.Width, h = src.Height;
            int[] s = new int[w * h];
            BitmapData d = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < h; y++) Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), s, y * w, w);
            src.UnlockBits(d);
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                    if (((s[y * w + x] >> 24) & 255) > 40) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            int[] o = new int[n * n];
            int[] raw = new int[n * n];
            if (x1 < 0) return o;
            double side = Math.Max(x1 - x0 + 1, y1 - y0 + 1) * Math.Max(0.3, Math.Min(1.0, Zoom)), cx = (x0 + x1 + 1) / 2.0, cy = (y0 + y1 + 1) / 2.0;
            double cell = side / n;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    double sx0 = cx - side / 2 + i * cell, sy0 = cy - side / 2 + j * cell;
                    double ar = 0, ag = 0, ab = 0, aa = 0; int cnt = 0;
                    for (double yy = sy0; yy < sy0 + cell; yy += Math.Max(1, cell / 6))
                        for (double xx = sx0; xx < sx0 + cell; xx += Math.Max(1, cell / 6))
                        {
                            int ix = (int)xx, iy = (int)yy; cnt++;
                            if (ix < 0 || iy < 0 || ix >= w || iy >= h) continue;
                            int c = s[iy * w + ix]; double a = ((c >> 24) & 255) / 255.0;
                            ar += ((c >> 16) & 255) * a; ag += ((c >> 8) & 255) * a; ab += (c & 255) * a; aa += a;
                        }
                    double cov = cnt > 0 ? aa / cnt : 0;
                    if (cov < 0.45 || aa <= 0) continue;
                    raw[j * n + i] = C(((int)(ar / aa) << 16) | ((int)(ag / aa) << 8) | (int)(ab / aa));
                }

            if (removePlate)
            {
                Func<int, bool> light = c =>
                {
                    int r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255;
                    int mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b));
                    return mx > 236 && mx - mn < 18;      // near-pure white only: pastel artwork is kept
                };
                Queue<int> q = new Queue<int>();
                for (int k = 0; k < n; k++) { q.Enqueue(k); q.Enqueue((n - 1) * n + k); q.Enqueue(k * n); q.Enqueue(k * n + n - 1); }
                bool[] seen = new bool[n * n];
                while (q.Count > 0)
                {
                    int p = q.Dequeue();
                    if (seen[p]) continue; seen[p] = true;
                    if (raw[p] != 0 && !light(raw[p])) continue;
                    raw[p] = 0;
                    int px0 = p % n, py0 = p / n;
                    if (px0 > 0) q.Enqueue(p - 1); if (px0 < n - 1) q.Enqueue(p + 1);
                    if (py0 > 0) q.Enqueue(p - n); if (py0 < n - 1) q.Enqueue(p + n);
                }
                // what's left: if it's a dark mark, show it in cream so it reads on the night glass
                double sum = 0; int cnt2 = 0;
                foreach (int c in raw) if (c != 0) { sum += Math.Max((c >> 16) & 255, Math.Max((c >> 8) & 255, c & 255)); cnt2++; }
                if (cnt2 > 0 && sum / cnt2 < 110)
                    for (int k = 0; k < raw.Length; k++)
                        if (raw[k] != 0)
                        {
                            int v = Math.Max((raw[k] >> 16) & 255, Math.Max((raw[k] >> 8) & 255, raw[k] & 255));
                            int lv = 255 - v / 2;
                            raw[k] = C((lv << 16) | ((lv * 236 / 255) << 8) | (lv * 214 / 255));
                        }
            }

            if (!tone) return raw;
            for (int k = 0; k < raw.Length; k++)
                if (raw[k] != 0) o[k] = MoonTone((raw[k] >> 16) & 255, (raw[k] >> 8) & 255, raw[k] & 255);
            return o;
        }

        // ------------------------------------------------------------ "pack" style: frameless pastel pixel icons
        // One shared muted palette + dark plum outline makes every logo look like part of one set.
        public static readonly int[] PACK = {
            0x3a2850, 0x5a4180, 0x7d63a8, 0xa58ad0, 0xcdb8ec, 0xf1e6fb,   // plum -> lilac white
            0xa8577f, 0xdc86a6, 0xf6bfd0,                                 // rose, pink, blush
            0xd96f66, 0xf0a08a,                                           // coral, peach
            0xe9bd5e, 0xf7dc95, 0xfff3d6,                                 // amber, butter, cream
            0x5f9a6e, 0x93c48a, 0x4f8f9a, 0x7fc6c0, 0xc0eadf,             // sage, light sage, teal, mint, pale mint
            0x4e6bbd, 0x7d9fe6, 0xb4cdf5 };                               // blue, light blue, pale blue
        public const int PACK_OUTLINE = 0x2b1d3d;

        /// <summary>Nearest palette colour (perceptually weighted RGB).</summary>
        public static int PackColor(int c)
        {
            int r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255;
            // soften first so pure brand colours land on the pastel entries
            int mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b));
            if (mx < 45) return C(PACK_OUTLINE);
            int best = PACK[0]; double bd = double.MaxValue;
            foreach (int p in PACK)
            {
                int pr = (p >> 16) & 255, pg = (p >> 8) & 255, pb = p & 255;
                double rm = (r + pr) / 2.0, dr = r - pr, dg = g - pg, db = b - pb;
                double d = (2 + rm / 256) * dr * dr + 4 * dg * dg + (2 + (255 - rm) / 256) * db * db;
                // keep hue families apart: penalise matching a colourful pixel to a grey-ish entry
                int pmx = Math.Max(pr, Math.Max(pg, pb)), pmn = Math.Min(pr, Math.Min(pg, pb));
                if (mx - mn > 70 && pmx - pmn < 40) d *= 1.6;
                if (d < bd) { bd = d; best = p; }
            }
            return C(best);
        }

        public static int[] RenderPack(Bitmap logoSrc, bool removePlate, int logoSize)
        {
            int[] px = new int[G * G];
            int n = logoSize;
            int[] raw = PixelLogo(logoSrc, n, removePlate, false);
            int[] mapped = PackLogo(raw);
            int ox = (G - n) / 2, oy = (G - n) / 2 - 1;
            bool[] on = new bool[G * G];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    if (raw[j * n + i] != 0) { int p = (oy + j) * G + ox + i; px[p] = mapped[j * n + i]; on[p] = true; }

            // light catches the top-left edge: one palette-step lighter (keeps it flat but not dull)
            for (int y = 1; y < G; y++)
                for (int x = 1; x < G; x++)
                {
                    int p = y * G + x;
                    if (!on[p] || (on[p - G] && on[p - 1])) continue;
                    px[p] = Lighter(px[p]);
                }

            // 1 px dark plum outline around the whole shape
            bool[] outline = new bool[G * G];
            for (int y = 0; y < G; y++)
                for (int x = 0; x < G; x++)
                {
                    int p = y * G + x;
                    if (on[p]) continue;
                    bool nb = (x > 0 && on[p - 1]) || (x < G - 1 && on[p + 1]) || (y > 0 && on[p - G]) || (y < G - 1 && on[p + G]);
                    if (nb) { px[p] = C(PACK_OUTLINE); outline[p] = true; }
                }

            // soft shadow 1 px down-right so it lifts off the wallpaper
            for (int y = G - 1; y >= 1; y--)
                for (int x = G - 1; x >= 1; x--)
                {
                    int p = y * G + x;
                    if (px[p] != 0) continue;
                    int q = (y - 1) * G + (x - 1);
                    if (on[q] || outline[q]) px[p] = A(0x140c22, 0.55);
                }
            return px;
        }

        /// <summary>Soften a brand colour toward pastel (less saturated, lighter) but leave
        /// near-black alone so dark marks still read as outline.</summary>
        static int Pastel(int c)
        {
            int r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255;
            int mx = Math.Max(r, Math.Max(g, b));
            if (mx < 45) return c;
            double[] hsv = ToHsv(r, g, b);
            double[] o = Hsv(hsv[0], hsv[1] * 0.72, 0.30 + 0.72 * hsv[2]);
            return C(((int)Math.Min(255, o[0] * 255) << 16) | ((int)Math.Min(255, o[1] * 255) << 8) | (int)Math.Min(255, o[2] * 255));
        }

        static double[] ToHsv(int r, int g, int b)
        {
            double R = r / 255.0, Gc = g / 255.0, B = b / 255.0;
            double max = Math.Max(R, Math.Max(Gc, B)), min = Math.Min(R, Math.Min(Gc, B)), h = 0;
            if (max != min)
            {
                double d = max - min;
                if (max == R) h = ((Gc - B) / d + (Gc < B ? 6 : 0)) / 6;
                else if (max == Gc) h = ((B - R) / d + 2) / 6;
                else h = ((R - Gc) / d + 4) / 6;
            }
            return new double[] { h, max == 0 ? 0 : (max - min) / max, max };
        }

        /// <summary>Colour mapping for a whole logo: normal logos are softened to pastel first;
        /// logos that are already pale get their contrast stretched instead, so details survive.</summary>
        static int[] PackLogo(int[] raw)
        {
            double sum = 0, lo = 1, hi = 0; int cnt = 0;
            foreach (int c in raw)
            {
                if (c == 0) continue;
                double l = (0.299 * ((c >> 16) & 255) + 0.587 * ((c >> 8) & 255) + 0.114 * (c & 255)) / 255.0;
                sum += l; cnt++; if (l < lo) lo = l; if (l > hi) hi = l;
            }
            int[] o = new int[raw.Length];
            if (cnt == 0) return o;
            bool pale = sum / cnt > 0.68;
            for (int i = 0; i < raw.Length; i++)
            {
                int c = raw[i]; if (c == 0) continue;
                if (pale && hi - lo > 0.05)
                {
                    // stretch lightness from [lo,hi] to [0.18,1] keeping each pixel's hue
                    double l = (0.299 * ((c >> 16) & 255) + 0.587 * ((c >> 8) & 255) + 0.114 * (c & 255)) / 255.0;
                    double t = 0.10 + 0.90 * Math.Pow((l - lo) / (hi - lo), 1.7), k = l > 0.001 ? t / l : 1;   // darker mid-tones bring details out
                    int r = (int)Math.Min(255, ((c >> 16) & 255) * k), g = (int)Math.Min(255, ((c >> 8) & 255) * k), b = (int)Math.Min(255, (c & 255) * k);
                    o[i] = PackColor(C((r << 16) | (g << 8) | b));
                }
                else o[i] = PackColor(Pastel(c));
            }
            return o;
        }

        static int Lighter(int c)
        {
            int rgb = c & 0xFFFFFF;
            int[][] fam = {
                new int[] { 0x3a2850, 0x5a4180, 0x7d63a8, 0xa58ad0, 0xcdb8ec, 0xf1e6fb },
                new int[] { 0xa8577f, 0xdc86a6, 0xf6bfd0 }, new int[] { 0xd96f66, 0xf0a08a },
                new int[] { 0xe9bd5e, 0xf7dc95, 0xfff3d6 }, new int[] { 0x5f9a6e, 0x93c48a },
                new int[] { 0x4f8f9a, 0x7fc6c0, 0xc0eadf }, new int[] { 0x4e6bbd, 0x7d9fe6, 0xb4cdf5 } };
            foreach (int[] f in fam)
                for (int i = 0; i < f.Length - 1; i++)
                    if (f[i] == rgb) return C(f[i + 1]);
            return c;
        }

        // ------------------------------------------------------------ the tile
        public static int[] Render(string shape, Bitmap logoSrc, int seed) { return Render(shape, logoSrc, seed, false); }

        public static int[] Render(string shape, Bitmap logoSrc, int seed, bool removePlate) { return Render(shape, logoSrc, seed, removePlate, false); }

        /// <summary>packLogo = "mix" style: glowing frame + twinkles, with the frameless-pack
        /// version of the logo (pastel palette, plum outline) inside, a bit bigger.</summary>
        public static int[] Render(string shape, Bitmap logoSrc, int seed, bool removePlate, bool packLogo)
        {
            int[] px = new int[G * G];
            bool[] ins = new bool[G * G];
            for (int y = 0; y < G; y++) for (int x = 0; x < G; x++) ins[y * G + x] = Inside(shape, x, y);
            Func<int, int, bool> IN = (x, y) => x >= 0 && y >= 0 && x < G && y < G && ins[y * G + x];

            // distance to the outside (in rings), for outline + inner line + glow
            int[] ring = new int[G * G];
            for (int y = 0; y < G; y++)
                for (int x = 0; x < G; x++)
                {
                    if (!IN(x, y)) continue;
                    int r = 0;
                    while (r < 4 && IN(x - r - 1, y) && IN(x + r + 1, y) && IN(x, y - r - 1) && IN(x, y + r + 1)) r++;
                    ring[y * G + x] = r;      // 0 = outline pixel
                }

            int top = G, bottom = -1;
            for (int y = 0; y < G; y++) for (int x = 0; x < G; x++) if (ins[y * G + x]) { if (y < top) top = y; if (y > bottom) bottom = y; }
            double hgt = Math.Max(1, bottom - top);

            // glass fill: dark night sky, a little lighter towards the bottom
            for (int y = 0; y < G; y++)
                for (int x = 0; x < G; x++)
                {
                    if (!ins[y * G + x]) continue;
                    double t = (y - top) / hgt;
                    px[y * G + x] = FILL[Dither(t * 0.9, FILL.Length, x, y)];
                }

            // glass sheen: faint diagonal light band near the top-left
            for (int y = 0; y < G; y++)
                for (int x = 0; x < G; x++)
                {
                    if (!ins[y * G + x] || ring[y * G + x] < 2) continue;
                    double dd = (x + y) - (top + 9);
                    if (dd > -1.5 && dd < 1.5 && Bayer(x, y) < 0.5) px[y * G + x] = C(0x2b2270);
                }

            // dust stars
            Random rnd = new Random(seed);
            for (int k = 0; k < 4; k++)
            {
                int x = rnd.Next(4, G - 4), y = rnd.Next(top + 3, top + (int)(hgt * 0.55));
                if (IN(x, y) && ring[y * G + x] >= 2) px[y * G + x] = C(DUST);
            }

            // clouds along the bottom inside (sky -> clouds, like the wallpaper);
            // remembered so they can be laid back over the logo afterwards
            int[] cloudPx = new int[G * G];
            if (HasClouds(shape))
            {
                int baseY = bottom - 1;
                double[][] puffs = {
                    new double[] { 4, baseY - 1, 3.2 }, new double[] { 9, baseY - 2, 3.6 }, new double[] { 15, baseY, 3.0 },
                    new double[] { 21, baseY - 2, 3.8 }, new double[] { 26, baseY - 1, 3.0 } };
                foreach (double[] p in puffs)
                    for (int y = (int)(p[1] - p[2]) - 1; y <= p[1] + p[2] + 1; y++)
                        for (int x = (int)(p[0] - p[2]) - 1; x <= p[0] + p[2] + 1; x++)
                        {
                            if (!IN(x, y) || ring[y * G + x] < 1) continue;
                            double dx = (x + 0.5 - p[0]) / p[2], dy = (y + 0.5 - p[1]) / p[2];
                            if (dx * dx + dy * dy > 1) continue;
                            double lam = Math.Max(0, -0.4 * dx - 0.8 * dy + 0.45 * Math.Sqrt(Math.Max(0, 1 - dx * dx - dy * dy)));
                            px[y * G + x] = CLOUD[Dither(0.1 + 0.9 * lam, CLOUD.Length, x, y)];
                            cloudPx[y * G + x] = px[y * G + x];
                        }
            }

            // faint inner highlight along the top-left only (glass edge catching the light)
            for (int y = 0; y < G; y++)
                for (int x = 0; x < G; x++)
                {
                    if (!ins[y * G + x] || ring[y * G + x] != 1) continue;
                    bool tl = !IN(x - 2, y) || !IN(x, y - 2);
                    if (tl && (x + y) < G * 0.75 && Bayer(x, y) < 0.6) px[y * G + x] = C(0x3c2f86);
                }

            // glowing outline: pink-peach highlight top-left, lavender, deeper violet bottom-right
            for (int y = 0; y < G; y++)
                for (int x = 0; x < G; x++)
                {
                    if (!ins[y * G + x] || ring[y * G + x] != 0) continue;
                    double t = (x + y) / (2.0 * G);          // 0 top-left .. 1 bottom-right
                    int col = t < 0.28 ? OUT_HI : t < 0.42 ? OUT_PINK : t < 0.7 ? OUT_MID : OUT_LO;
                    if (t >= 0.28 && t < 0.42 && Bayer(x, y) < 0.5) col = OUT_MID;
                    px[y * G + x] = C(col);
                }

            // soft outer glow (two rings) so the tile separates from the wallpaper
            for (int y = 0; y < G; y++)
                for (int x = 0; x < G; x++)
                {
                    if (ins[y * G + x]) continue;
                    bool n1 = IN(x - 1, y) || IN(x + 1, y) || IN(x, y - 1) || IN(x, y + 1);
                    if (n1) px[y * G + x] = A(GLOW, 0.35);
                }

            bool[] logoMask = new bool[G * G];
            if (!packLogo)
            {
                // logo: moon-toned, centred, with a 1 px shadow; kept modest so the glass shows
                int n = (shape == "diamond" || shape == "cloud") ? 12 : shape == "roundsq" ? 14 : 13;
                int[] logo = PixelLogo(logoSrc, n, removePlate);
                int lx = (G - n) / 2, ly = (G - n) / 2 - (HasClouds(shape) ? 2 : 0);
                if (shape == "folder") ly += 1;
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        if (logo[j * n + i] == 0) continue;
                        int sx = lx + i + 1, sy = ly + j + 1;
                        if (IN(sx, sy) && (j + 1 >= n || i + 1 >= n || logo[(j + 1) * n + i + 1] == 0)) px[sy * G + sx] = C(0x0a0822);
                    }
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                        if (logo[j * n + i] != 0) { px[(ly + j) * G + lx + i] = logo[j * n + i]; logoMask[(ly + j) * G + lx + i] = true; }
            }
            else
            {
                // mix: pastel-pack logo with its own plum outline, filling the frame up to its border.
                // Every logo gets the same visual area: a square logo (Docs) fills its box, a round
                // one (Chrome) ~80%, a thin one (TikTok) ~40% - so thin/round ones are drawn larger.
                int baseN = shape == "diamond" ? 17 : shape == "cloud" ? 18 : 20;
                int[] probe = PixelLogo(logoSrc, baseN, removePlate, false);
                int filled = 0; foreach (int c0 in probe) if (c0 != 0) filled++;
                double cov = Math.Max(0.2, filled / (double)(baseN * baseN));
                int n = (int)Math.Round(baseN * Math.Sqrt(0.72 / cov));
                n = Math.Max(baseN - 3, Math.Min(baseN + 3, n));
                n = Math.Min(n, shape == "diamond" ? 19 : 23);
                int[] raw = PixelLogo(logoSrc, n, removePlate, false);
                int[] mapped = PackLogo(raw);
                int lx = (G - n) / 2, ly = (G - n) / 2 - (HasClouds(shape) ? 2 : 0);
                if (shape == "folder") ly += 1;
                bool[] on = new bool[G * G];
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                        if (raw[j * n + i] != 0)
                        {
                            int p = (ly + j) * G + lx + i;
                            px[p] = mapped[j * n + i]; on[p] = true;
                        }
                for (int y = 1; y < G; y++)
                    for (int x = 1; x < G; x++)
                    {
                        int p = y * G + x;
                        if (on[p] && (!on[p - G] || !on[p - 1])) px[p] = Lighter(px[p]);
                    }
                for (int y = 1; y < G - 1; y++)
                    for (int x = 1; x < G - 1; x++)
                    {
                        int p = y * G + x;
                        if (on[p] || !ins[p] || ring[p] == 0) continue;
                        if (on[p - 1] || on[p + 1] || on[p - G] || on[p + G]) { px[p] = C(PACK_OUTLINE); logoMask[p] = true; }
                    }
                for (int p = 0; p < on.Length; p++) if (on[p]) logoMask[p] = true;

                // clouds float in front of the logo: re-lay them on top, with a plum line
                // along their upper edge where they cut across the logo so the two separate
                for (int y = 1; y < G; y++)
                    for (int x = 0; x < G; x++)
                    {
                        int p = y * G + x;
                        if (cloudPx[p] == 0 || !logoMask[p]) continue;
                        px[p] = cloudPx[p];
                        int above = p - G;
                        if (cloudPx[above] == 0 && logoMask[above] && ring[above] > 0) px[above] = C(PACK_OUTLINE);
                    }
            }

            // decorations go around the logo, never on top of it
            Sparkle(px, ins, ring, shape, logoMask);
            Crescent(px, ins, ring, shape, logoMask);
            if (packLogo)
            {
                Twinkles(px, ins, ring, logoMask, seed);
                CornerTwinkle(px, ins, ring);
            }
            return px;
        }

        static void Put(int[] px, bool[] ins, int x, int y, int col) { Put(px, ins, x, y, col, null); }

        static void Put(int[] px, bool[] ins, int x, int y, int col, bool[] avoid)
        {
            if (x < 0 || y < 0 || x >= G || y >= G || !ins[y * G + x]) return;
            if (avoid != null && avoid[y * G + x]) return;
            px[y * G + x] = col;
        }

        /// <summary>Two tiny + shaped twinkles in free spots of the glass.</summary>
        static void Twinkles(int[] px, bool[] ins, int[] ring, bool[] logoMask, int seed)
        {
            Random r = new Random(seed * 7 + 3);
            int placed = 0;
            for (int tries = 0; tries < 200 && placed < 2; tries++)
            {
                int x = r.Next(3, G - 3), y = r.Next(3, G - 8);
                bool ok = true;
                for (int dy = -2; dy <= 2 && ok; dy++)
                    for (int dx = -2; dx <= 2 && ok; dx++)
                    {
                        int p = (y + dy) * G + x + dx;
                        if (!ins[p] || ring[p] < 2 || logoMask[p] || ((px[p] >> 16) & 255) > 0x60) ok = false;
                    }
                if (!ok) continue;
                px[y * G + x] = C(CREAM);
                px[y * G + x - 1] = C(SPARK_ARM); px[y * G + x + 1] = C(SPARK_ARM);
                px[(y - 1) * G + x] = C(SPARK_ARM); px[(y + 1) * G + x] = C(SPARK_ARM);
                placed++;
            }
        }

        /// <summary>A big four-point twinkle sitting on the frame's top-left edge,
        /// poking outside it (like the reference sheet).</summary>
        static void CornerTwinkle(int[] px, bool[] ins, int[] ring)
        {
            int bx = -1, by = -1, best = int.MaxValue;
            for (int y = 0; y < G; y++)
                for (int x = 0; x < G; x++)
                    if (ins[y * G + x] && ring[y * G + x] == 0 && x + y < best) { best = x + y; bx = x; by = y; }
            if (bx < 0) return;
            bx += 1; by += 1;                                  // sit right on the line
            int[] arm = { CREAM, 0xffd6ec, 0xe4b6f2, 0xb592ee };
            for (int k = 0; k < arm.Length; k++)
            {
                int c = C(arm[k]);
                foreach (int[] d in new int[][] { new int[] { k, 0 }, new int[] { -k, 0 }, new int[] { 0, k }, new int[] { 0, -k } })
                {
                    int x = bx + d[0], y = by + d[1];
                    if (x >= 0 && y >= 0 && x < G && y < G) px[y * G + x] = c;
                }
            }
            foreach (int[] d in new int[][] { new int[] { 1, 1 }, new int[] { -1, -1 }, new int[] { 1, -1 }, new int[] { -1, 1 } })
            {
                int x = bx + d[0], y = by + d[1];
                if (x >= 0 && y >= 0 && x < G && y < G) px[y * G + x] = C(0xf3d2f4);
            }
        }

        static void Sparkle(int[] px, bool[] ins, int[] ring, string shape, bool[] avoid)
        {
            int sx = 6, sy = 6;
            if (shape == "circle" || shape == "cloud" || shape == "diamond") { sx = 8; sy = 7; }
            if (shape == "hexagon") { sx = 9; sy = 5; }
            if (shape == "folder") { sx = 6; sy = 9; }
            Put(px, ins, sx, sy, C(CREAM), avoid);
            Put(px, ins, sx - 1, sy, C(SPARK_ARM), avoid); Put(px, ins, sx + 1, sy, C(SPARK_ARM), avoid);
            Put(px, ins, sx, sy - 1, C(SPARK_ARM), avoid); Put(px, ins, sx, sy + 1, C(SPARK_ARM), avoid);
        }

        static void Crescent(int[] px, bool[] ins, int[] ring, string shape, bool[] avoid)
        {
            int cx = 23, cy = 6;
            if (shape == "circle" || shape == "cloud") { cx = 21; cy = 7; }
            if (shape == "diamond") { cx = 20; cy = 8; }
            if (shape == "hexagon") { cx = 21; cy = 5; }
            if (shape == "folder") { cx = 23; cy = 9; }
            for (int y = -3; y <= 3; y++)
                for (int x = -3; x <= 3; x++)
                {
                    double a = (x + 0.5) * (x + 0.5) + (y + 0.5) * (y + 0.5), b = (x + 1.6) * (x + 1.6) + (y - 0.6) * (y - 0.6);
                    if (a <= 6.2 && b > 4.0) Put(px, ins, cx + x, cy + y, C(CREAM), avoid);
                }
        }

        // ------------------------------------------------------------ output
        public static Bitmap ToBitmap(int[] px, int scale)
        {
            Bitmap b = new Bitmap(G * scale, G * scale, PixelFormat.Format32bppArgb);
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            int[] row = new int[b.Width];
            for (int y = 0; y < b.Height; y++)
            {
                for (int x = 0; x < b.Width; x++) row[x] = px[(y / scale) * G + x / scale];
                Marshal.Copy(row, 0, new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), row.Length);
            }
            b.UnlockBits(d);
            return b;
        }

        /// <summary>Exact pixel-multiple image centred on a size x size canvas.</summary>
        public static Bitmap Canvas(int[] px, int scale, int size)
        {
            Bitmap art = ToBitmap(px, scale);
            Bitmap c = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(c))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                int o = (size - art.Width) / 2;
                g.DrawImage(art, o, o, art.Width, art.Height);
            }
            art.Dispose();
            return c;
        }

        /// <summary>Smooth downscale for the small list/taskbar sizes.</summary>
        public static Bitmap Small(int[] px, int size)
        {
            Bitmap art = ToBitmap(px, 4);
            Bitmap c = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(c))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(art, 0, 0, size, size);
            }
            art.Dispose();
            return c;
        }
    }
}

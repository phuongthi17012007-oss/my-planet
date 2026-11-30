// PixelMoon.cs - pixel-art live moon wallpaper engine (compiled by LiveMoonPixel.ps1).
// Written for the C# 5 compiler that ships with Windows PowerShell 5.1.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PixelMoon
{
    public static class Native
    {
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr after, string c, string n);
        [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint timeout, out IntPtr result);
        public delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")] public static extern IntPtr SetParent(IntPtr child, IntPtr parent);
        [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint f);
        [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte a, uint f);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder sb, int n);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] public static extern int SetStretchBltMode(IntPtr dc, int mode);
        [DllImport("gdi32.dll")] public static extern int StretchDIBits(IntPtr dc, int xd, int yd, int wd, int hd, int xs, int ys, int ws, int hs, int[] bits, ref BITMAPINFOHEADER bmi, uint usage, uint rop);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int SystemParametersInfo(int a, int b, string c, int d);

        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight; public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)] struct POWER_STATUS { public byte AC, BatteryFlag, Percent, SystemStatus; public int a, b; }
        [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out POWER_STATUS s);
        /// <summary>true when unplugged or Battery Saver is on</summary>
        public static bool SavingPower()
        {
            POWER_STATUS s;
            if (!GetSystemPowerStatus(out s)) return false;
            return s.AC == 0 || s.SystemStatus == 1;
        }

        [StructLayout(LayoutKind.Sequential)] struct THROTTLE { public uint Version, ControlMask, StateMask; }
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr h, int cls, ref THROTTLE t, int size);
        /// <summary>Windows 11 "Efficiency mode" (EcoQoS)</summary>
        public static void EfficiencyMode() { SetEfficiency(true); }
        public static void SetEfficiency(bool on)
        {
            THROTTLE t = new THROTTLE(); t.Version = 1; t.ControlMask = 1; t.StateMask = on ? 1u : 0u;
            SetProcessInformation(GetCurrentProcess(), 4, ref t, Marshal.SizeOf(typeof(THROTTLE)));
        }

        /// <summary>Blocks until the desktop compositor's next screen refresh.</summary>
        [DllImport("dwmapi.dll")] public static extern int DwmFlush();

        public static string ClassOf(IntPtr h)
        {
            StringBuilder sb = new StringBuilder(64); GetClassName(h, sb, 64); return sb.ToString();
        }
    }

    // ------------------------------------------------------------------ helpers
    public static class Px
    {
        public static int C(int rgb) { return unchecked((int)0xFF000000) | rgb; }

        public static int Lerp(int a, int b, double t)
        {
            if (t <= 0) return a;
            if (t >= 1) return b | unchecked((int)0xFF000000);
            int ar = (a >> 16) & 255, ag = (a >> 8) & 255, ab = a & 255;
            int br = (b >> 16) & 255, bg = (b >> 8) & 255, bb = b & 255;
            int r = ar + (int)((br - ar) * t), g = ag + (int)((bg - ag) * t), bl = ab + (int)((bb - ab) * t);
            return unchecked((int)0xFF000000) | (r << 16) | (g << 8) | bl;
        }

        static readonly int[] B4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        public static double Bayer(int x, int y) { return (B4[(y & 3) * 4 + (x & 3)] + 0.5) / 16.0; }

        /// <summary>Ordered-dither a 0..1 value into one of n palette slots.</summary>
        public static int Dither(double v, int n, int x, int y)
        {
            int i = (int)(v * (n - 1) + Bayer(x, y));
            return i < 0 ? 0 : (i >= n ? n - 1 : i);
        }

        public static double Smooth(double e0, double e1, double x)
        {
            double t = (x - e0) / (e1 - e0); t = t < 0 ? 0 : (t > 1 ? 1 : t);
            return t * t * (3 - 2 * t);
        }

        static double Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393) + (uint)(y * 668265263) + (uint)(s * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216.0;
            }
        }

        static double Noise(double x, double y, int s)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            double xf = x - xi, yf = y - yi;
            double u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            double a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }

        public static double Fbm(double x, double y, int s, int oct)
        {
            double sum = 0, amp = 0.5, norm = 0;
            for (int i = 0; i < oct; i++) { sum += amp * Noise(x, y, s + i * 17); norm += amp; x *= 2.03; y *= 2.03; amp *= 0.5; }
            return sum / norm;
        }
    }

    public class MoonSprite { public int[] Pixels; public int S; public double Lit; }

    /// <summary>Small status log (cache\pixel.log) so problems can be diagnosed.</summary>
    public static class Log
    {
        public static string PathName;
        static readonly object gate = new object();
        public static void Write(string msg)
        {
            if (PathName == null) return;
            try
            {
                lock (gate)
                {
                    FileInfo fi = new FileInfo(PathName);
                    if (fi.Exists && fi.Length > 200000) fi.Delete();
                    File.AppendAllText(PathName, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + Environment.NewLine);
                }
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------ scene
    public class Scene
    {
        public int W, H, Seed = 7;
        public bool Clouds = true, Planets = true;
        public double MoonFrac = 0.52;
        public Settings S = new Settings();
        public Theme T;
        public int MoonCx, MoonCy, MoonR;
        public int[] Frame;
        public volatile MoonSprite Moon;

        int[] bg;
        int[] cloudBack, cloudFront; int cloudPad = 12, cloudW;
        Random rnd;

        class Twinkle { public int X, Y, Arm, Col; public double Period, Phase; }
        class Shooter { public double X0, Y0, DX, DY, Speed, Born, Life; public int Len; }
        List<Twinkle> twinkles = new List<Twinkle>();
        List<Shooter> shooters = new List<Shooter>();
        double nextShoot = 1.5, satStart = 25, satDur = 50; int satY = 30; bool satLtr = true;

        /// <summary>(Re)build everything from S (settings) - safe to call again after a settings change.</summary>
        public void Build()
        {
            T = Theme.Make(S);
            Seed = S.Seed; MoonFrac = S.MoonSize;
            Clouds = S.Clouds.Enabled; Planets = S.Planets.Enabled;
            int[] SKY = T.Sky, NEB = T.Nebula;
            twinkles.Clear(); shooters.Clear();
            rnd = new Random(Seed);
            bg = new int[W * H]; Frame = new int[W * H];
            MoonR = (int)(H * MoonFrac / 2); MoonCx = W / 2; MoonCy = (int)(H * 0.45);

            // sky gradient + nebula
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    double v = (double)y / H;
                    double side = Math.Abs(x - W / 2.0) / (W / 2.0);
                    v = v * 0.85 + 0.1 * side * side;
                    int col = SKY[Px.Dither(v, SKY.Length, x, y)];

                    double mask = Band(x, y, W * 0.55, -H * 0.10, W * 1.08, H * 0.62, W * 0.13)
                                + 0.60 * Band(x, y, -W * 0.05, H * 0.36, W * 0.36, H * 0.50, W * 0.07)
                                + 0.40 * Band(x, y, W * 0.02, H * 0.04, W * 0.30, H * -0.02, W * 0.05);
                    if (mask > 0.02 && S.Nebula.Enabled)
                    {
                        double cl = Px.Fbm(x / 46.0, y / 46.0, Seed, 5) * 0.7 + Px.Fbm(x / 13.0, y / 13.0, Seed + 50, 3) * 0.3;
                        double dens = Math.Min(1, Math.Min(1, mask) * Px.Smooth(0.40, 0.72, cl) * S.Nebula.Amount);
                        int ni = Px.Dither(dens, NEB.Length + 1, x, y);
                        if (ni > 0) col = NEB[ni - 1];
                        if (dens > 0.3 && rnd.NextDouble() < dens * 0.05)
                            col = rnd.NextDouble() < 0.6 ? T.Dust : T.StarField[3];
                    }
                    bg[y * W + x] = col;
                }

            // static background stars
            int nStars = S.Stars.Enabled ? (int)(W * H / 300 * S.Stars.Amount) : 0;
            for (int i = 0; i < nStars; i++)
            {
                int x = rnd.Next(W), y = rnd.Next(H);
                double r = rnd.NextDouble();
                int col = r < 0.55 ? T.StarField[0] : r < 0.82 ? T.StarField[1] : r < 0.96 ? T.StarField[2] : T.StarField[3];
                bg[y * W + x] = col;
                int halo = Px.Lerp(T.StarField[0], T.StarField[1], 0.3);
                if (r >= 0.96) { Put(bg, x - 1, y, halo); Put(bg, x + 1, y, halo); Put(bg, x, y - 1, halo); Put(bg, x, y + 1, halo); }
            }

            if (Planets)
            {
                if (S.Body != "saturn") RingPlanet((int)(W * 0.13), (int)(H * 0.21), Math.Max(5, H / 38));
                SmallPlanet((int)(W * 0.335), (int)(H * 0.10), Math.Max(2, H / 85));
            }

            cloudW = W + 2 * cloudPad;
            if (Clouds) { cloudBack = BuildClouds(true); cloudFront = BuildClouds(false); }

            // twinkling sparkle stars, kept away from the moon, clouds and each other
            int want = S.Twinkles.Enabled ? (int)(Math.Max(14, W * H / 6500) * S.Twinkles.Amount) : 0, tries = 0;
            while (twinkles.Count < want && tries++ < 5000)
            {
                int x = rnd.Next(4, W - 4), y = rnd.Next(4, (int)(H * 0.82));
                double dm = Math.Sqrt((x - MoonCx) * (x - MoonCx) + (y - MoonCy) * (y - MoonCy));
                if (dm < MoonR * 1.55) continue;
                if (Clouds && (cloudFront[y * cloudW + x + cloudPad] != 0 || cloudBack[y * cloudW + x + cloudPad] != 0 || (y + 6 < H && cloudBack[(y + 6) * cloudW + x + cloudPad] != 0))) continue;
                bool near = false;
                foreach (Twinkle o in twinkles) if (Math.Abs(o.X - x) + Math.Abs(o.Y - y) < 22) { near = true; break; }
                if (near) continue;
                Twinkle t = new Twinkle();
                t.X = x; t.Y = y; t.Arm = rnd.NextDouble() < 0.35 ? 4 + rnd.Next(3) : 2 + rnd.Next(2);
                t.Period = (2.5 + rnd.NextDouble() * 4.5) / S.Twinkles.Speed; t.Phase = rnd.NextDouble() * Math.PI * 2;
                t.Col = rnd.NextDouble() < 0.7 ? T.StarBright : T.StarSoft;
                twinkles.Add(t);
            }
        }

        static double Band(double x, double y, double x1, double y1, double x2, double y2, double width)
        {
            double dx = x2 - x1, dy = y2 - y1;
            double t = ((x - x1) * dx + (y - y1) * dy) / (dx * dx + dy * dy);
            t = t < -0.1 ? -0.1 : (t > 1.1 ? 1.1 : t);
            double px = x1 + t * dx, py = y1 + t * dy;
            double d = Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py)) / width;
            return Math.Exp(-d * d);
        }

        void Put(int[] buf, int x, int y, int col) { if (x >= 0 && y >= 0 && x < W && y < H) buf[y * W + x] = col; }

        void Blend(int x, int y, int col, double a)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || a <= 0) return;
            int i = y * W + x; Frame[i] = Px.Lerp(Frame[i], col, a);
        }

        void RingPlanet(int cx, int cy, int r)
        {
            int[] body = T.PlanetBody;
            int[] ring = T.PlanetRing;
            double tilt = -0.38, ca = Math.Cos(tilt), sa = Math.Sin(tilt);
            double ra = r * 2.15, rb = r * 0.62;
            int ext = (int)ra + 2;
            for (int pass = 0; pass < 3; pass++)
                for (int dy = -ext; dy <= ext; dy++)
                    for (int dx = -ext; dx <= ext; dx++)
                    {
                        int x = cx + dx, y = cy + dy;
                        double rx = dx * ca + dy * sa, ry = -dx * sa + dy * ca;
                        double e = rx * rx / (ra * ra) + ry * ry / (rb * rb);
                        bool inRing = e <= 1 && e >= 0.42;
                        bool inBody = dx * dx + dy * dy <= r * r + r;
                        int rc = ring[e < 0.6 ? 2 : (e < 0.78 ? 1 : (e < 0.88 ? 2 : 0))];
                        if (pass == 0 && inRing && ry < 0) Put(bg, x, y, rc);
                        else if (pass == 1 && inBody)
                        {
                            double nx = dx / (double)r, ny = dy / (double)r, nz = Math.Sqrt(Math.Max(0, 1 - nx * nx - ny * ny));
                            double lam = Math.Max(0, -0.45 * nx - 0.55 * ny + 0.70 * nz);
                            double bands = 0.10 * Math.Sin(ry * 1.6);
                            double v = Math.Max(0, Math.Min(1, lam * 0.95 + bands));
                            Put(bg, x, y, body[Px.Dither(v, body.Length, x, y)]);
                        }
                        else if (pass == 2 && inRing && ry >= 0) Put(bg, x, y, rc);
                    }
        }

        void SmallPlanet(int cx, int cy, int r)
        {
            int[] pal = T.SmallPlanet;
            for (int dy = -r - 1; dy <= r + 1; dy++)
                for (int dx = -r - 1; dx <= r + 1; dx++)
                {
                    if (dx * dx + dy * dy > r * r + r) continue;
                    double nx = dx / (double)r, ny = dy / (double)r, nz = Math.Sqrt(Math.Max(0, 1 - nx * nx - ny * ny));
                    double lam = Math.Max(0, -0.5 * nx - 0.5 * ny + 0.7 * nz);
                    Put(bg, cx + dx, cy + dy, pal[Px.Dither(lam, pal.Length, cx + dx, cy + dy)]);
                }
        }

        int[] BuildClouds(bool back)
        {
            int[] layer = new int[cloudW * H];
            Random cr = new Random(Seed + (back ? 101 : 202));
            List<double[]> puffs = new List<double[]>();
            for (int side = 0; side < 2; side++)
            {
                // a few big cumulus heads, each with smaller bumps on its shoulders
                int n = 6;
                for (int k = 0; k < n; k++)
                {
                    double f = (k + cr.NextDouble() * 0.6) / n;
                    double edgeX = side == 0 ? -0.04 : 1.04, innerX = side == 0 ? 0.30 : 0.70;
                    double x = (edgeX + (innerX - edgeX) * f) * W;
                    double top = (back ? 0.60 + 0.26 * f : 0.71 + 0.21 * f) * H + (side == 1 ? H * 0.025 : 0);
                    top = H - (H - top) * S.Clouds.Amount;                           // cloud height setting
                    double r = (back ? 0.11 - 0.05 * f : 0.10 - 0.05 * f) * H * (0.7 + 0.6 * cr.NextDouble());
                    puffs.Add(new double[] { x + cloudPad, top + r, r });
                    int bumps = 2 + cr.Next(2);
                    for (int bI = 0; bI < bumps; bI++)
                    {
                        double ang = Math.PI * (0.15 + 0.7 * cr.NextDouble());         // on the upper half
                        double br = r * (0.35 + 0.3 * cr.NextDouble());
                        puffs.Add(new double[] { x + cloudPad - Math.Cos(ang) * r * 0.85, top + r - Math.Sin(ang) * r * 0.55 + br * 0.4, br });
                    }
                    puffs.Add(new double[] { x + cloudPad + (cr.NextDouble() - 0.5) * W * 0.06, top + r * 2.4, r * 1.4 });   // body below
                }
            }
            puffs.Sort(delegate(double[] a, double[] b) { return a[1].CompareTo(b[1]); });

            int[] pal = back ? T.CloudBack : T.CloudFront;
            double lx = -0.35, ly = -0.85, lz = 0.40, ln = Math.Sqrt(lx * lx + ly * ly + lz * lz); lx /= ln; ly /= ln; lz /= ln;
            foreach (double[] p in puffs)
            {
                double cx = p[0], cy = p[1], r = p[2];
                for (int y = (int)(cy - r) - 1; y <= cy + r + 1; y++)
                {
                    if (y < 0 || y >= H) continue;
                    for (int x = (int)(cx - r) - 1; x <= cx + r + 1; x++)
                    {
                        if (x < 0 || x >= cloudW) continue;
                        double dx = (x + 0.5 - cx) / r, dy = (y + 0.5 - cy) / r, d2 = dx * dx + dy * dy;
                        if (d2 > 1) continue;
                        double nz = Math.Sqrt(1 - d2);
                        double lam = Math.Max(0, dx * lx + dy * ly + nz * lz);
                        double v = 0.06 + 0.94 * lam;
                        if (d2 > 0.86 && dy > 0.1) v *= 0.8;   // darker lower rim separates puffs
                        layer[y * cloudW + x] = pal[Px.Dither(v, pal.Length, x, y)];
                    }
                }
            }
            return layer;
        }

        // ---------------------------------------------------------- per frame
        public void Render(double t)
        {
            Array.Copy(bg, Frame, bg.Length);
            if (S.Satellite.Enabled) DrawSatellite(t);
            if (S.ShootingStars.Enabled) DrawShooters(t);
            DrawMoon();
            DrawTwinkles(t);
            if (Clouds)
            {
                double sw = S.Clouds.Speed;
                DrawCloudLayer(cloudBack, (int)Math.Round(Math.Sin(t * 2 * Math.PI * sw / 95.0) * cloudPad * 0.7));
                DrawCloudLayer(cloudFront, (int)Math.Round(Math.Sin(t * 2 * Math.PI * sw / 70.0 + 1.3) * cloudPad * 0.9));
            }
        }

        void DrawCloudLayer(int[] layer, int off)
        {
            for (int y = 0; y < H; y++)
            {
                int row = y * cloudW + cloudPad + off, fr = y * W;
                for (int x = 0; x < W; x++)
                {
                    int c = layer[row + x];
                    if (c != 0) Frame[fr + x] = c;
                }
            }
        }

        void DrawMoon()
        {
            MoonSprite m = Moon;
            if (m == null) return;
            int ox = MoonCx - m.S / 2, oy = MoonCy - m.S / 2;
            for (int y = 0; y < m.S; y++)
            {
                int fy = oy + y; if (fy < 0 || fy >= H) continue;
                for (int x = 0; x < m.S; x++)
                {
                    int fx = ox + x; if (fx < 0 || fx >= W) continue;
                    int c = m.Pixels[y * m.S + x];
                    int a = (c >> 24) & 255;
                    if (a == 0) continue;
                    int i = fy * W + fx;
                    Frame[i] = a == 255 ? c : Px.Lerp(Frame[i], c, a / 255.0);
                }
            }
        }

        void DrawTwinkles(double t)
        {
            foreach (Twinkle s in twinkles)
            {
                double w = 0.5 + 0.5 * Math.Sin(t * 2 * Math.PI / s.Period + s.Phase);
                double b = 0.2 + 0.8 * w * w;
                int L = (int)Math.Round(s.Arm * b);
                Blend(s.X, s.Y, s.Col, 0.55 + 0.45 * b);
                for (int k = 1; k <= L; k++)
                {
                    double a = b * (1 - (k - 0.6) / (L + 0.4));
                    int col = k == 1 ? s.Col : T.TwinkleArm;
                    Blend(s.X + k, s.Y, col, a); Blend(s.X - k, s.Y, col, a);
                    Blend(s.X, s.Y + k, col, a); Blend(s.X, s.Y - k, col, a);
                }
                if (b > 0.75)
                {
                    double a = (b - 0.75) * 1.6;
                    Blend(s.X + 1, s.Y + 1, T.TwinkleDiag, a); Blend(s.X - 1, s.Y - 1, T.TwinkleDiag, a);
                    Blend(s.X + 1, s.Y - 1, T.TwinkleDiag, a); Blend(s.X - 1, s.Y + 1, T.TwinkleDiag, a);
                }
            }
        }

        void DrawShooters(double t)
        {
            if (t >= nextShoot)
            {
                for (int attempt = 0; attempt < 8; attempt++)
                {
                    Shooter s = new Shooter();
                    s.X0 = W * (0.15 + rnd.NextDouble() * 0.95); s.Y0 = H * (-0.05 + rnd.NextDouble() * 0.55);
                    double ang = Math.PI - (0.33 + rnd.NextDouble() * 0.18);     // heading down-left
                    s.DX = Math.Cos(ang); s.DY = Math.Sin(ang);
                    s.Speed = W * (0.20 + rnd.NextDouble() * 0.12) * S.ShootingStars.Speed;
                    s.Life = (0.9 + rnd.NextDouble() * 0.7) / Math.Sqrt(S.ShootingStars.Speed); s.Born = t;
                    s.Len = (int)(W * (0.04 + rnd.NextDouble() * 0.04));
                    // keep the streak's path clear of the moon so it is actually seen
                    bool hits = false;
                    for (double p = 0; p <= 1.0; p += 0.25)
                    {
                        double hx = s.X0 + s.DX * s.Speed * s.Life * p, hy = s.Y0 + s.DY * s.Speed * s.Life * p;
                        if ((hx - MoonCx) * (hx - MoonCx) + (hy - MoonCy) * (hy - MoonCy) < MoonR * MoonR * 1.6 * 1.6) { hits = true; break; }
                    }
                    if (!hits) { shooters.Add(s); break; }
                }
                nextShoot = t + (1.5 + rnd.NextDouble() * 4.0) / Math.Max(0.05, S.ShootingStars.Amount);
            }
            for (int k = shooters.Count - 1; k >= 0; k--)
            {
                Shooter s = shooters[k];
                double age = t - s.Born;
                if (age > s.Life || age < 0) { shooters.RemoveAt(k); continue; }
                double env = Math.Sin(Math.PI * age / s.Life);
                double hx = s.X0 + s.DX * s.Speed * age, hy = s.Y0 + s.DY * s.Speed * age;
                for (int i = s.Len; i >= 1; i--)
                {
                    double f = i / (double)s.Len;
                    int x = (int)Math.Round(hx - s.DX * i), y = (int)Math.Round(hy - s.DY * i);
                    if (Px.Bayer(x, y) > (1 - f) * 1.5) continue;              // dithered fade-out of the tail
                    int tc = T.Tail[Math.Min(T.Tail.Length - 1, (int)(f * T.Tail.Length))];
                    Blend(x, y, tc, env * (1 - f * 0.7));
                    if (f < 0.45) Blend(x, y + 1, tc, env * (0.55 - f));               // thicker, glowing front

                }
                int ix = (int)Math.Round(hx), iy = (int)Math.Round(hy);
                Blend(ix, iy, T.Tail[0], env); Blend(ix + 1, iy, T.Tail[0], env * 0.8);
                Blend(ix, iy + 1, T.Tail[1], env * 0.6); Blend(ix + 1, iy + 1, T.Tail[2], env * 0.5);
            }
        }

        void DrawSatellite(double t)
        {
            if (t > satStart + satDur)
            {
                satStart = t + (80 + rnd.NextDouble() * 100) / Math.Max(0.05, S.Satellite.Amount);
                satDur = (40 + rnd.NextDouble() * 25) / S.Satellite.Speed;
                satY = (int)(H * (0.05 + rnd.NextDouble() * 0.22)); satLtr = rnd.NextDouble() < 0.5;
            }
            if (t < satStart) return;
            double p = (t - satStart) / satDur;
            int x = (int)(satLtr ? -2 + p * (W + 4) : W + 2 - p * (W + 4));
            int y = satY + (int)(p * H * 0.05);
            Blend(x, y, Px.C(0xc4c0ec), 0.85);
            if (((int)(t * 1.25)) % 2 == 0) Blend(x + (satLtr ? -1 : 1), y, Px.C(0xff6b7d), 0.9);
        }

        public Bitmap ToBitmap(int scale)
        {
            Bitmap lo = new Bitmap(W, H, PixelFormat.Format32bppRgb);
            BitmapData d = lo.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            for (int y = 0; y < H; y++) Marshal.Copy(Frame, y * W, d.Scan0 + y * d.Stride, W);
            lo.UnlockBits(d);
            Bitmap hi = new Bitmap(W * scale, H * scale, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(hi))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(lo, 0, 0, W * scale, H * scale);
            }
            lo.Dispose();
            return hi;
        }
    }

    // ------------------------------------------------------------------ live NASA moon -> pixel sprite
    public class MoonUpdater
    {
        Scene sc; string dir; bool south;
        Thread th; AutoResetEvent wake = new AutoResetEvent(false);
        class MoonData { public float[] Lum; public int Size; public double Diam; }
        Dictionary<string, MoonData> cache = new Dictionary<string, MoonData>();
        string lastKey = "";
        public string LastError = "";

        // NASA frames: 730 px, moon centred; radius 346 px when apparent diameter is 1986.2"
        const double REF_R = 346.0, REF_DIAM = 1986.2;
        static readonly DateTime FULL_MOON = new DateTime(2026, 11, 24, 14, 0, 0, DateTimeKind.Utc);
        volatile bool forceRefresh;
        /// <summary>Rebuild the moon sprite now (after a theme or size change).</summary>
        public void Refresh() { forceRefresh = true; wake.Set(); }

        public MoonUpdater(Scene s, string cacheDir, bool southern) { sc = s; dir = cacheDir; south = southern; }

        public void Start()
        {
            th = new Thread(Loop); th.IsBackground = true; th.Priority = ThreadPriority.BelowNormal; th.Start();
        }

        void Loop()
        {
            while (true)
            {
                // planets turn smoothly: redraw every 5 s (a pixel planet takes ~4 ms);
                // the Moon only changes when its hourly fade step changes (~every 14 s)
                int wait = Planets.IsPlanet(sc.S.Body) ? 5000 : 15000;
                try { UpdateOnce(); LastError = ""; }
                catch (Exception ex) { LastError = ex.Message; wait = 60000; Log.Write("moon update failed: " + ex); }
                wake.WaitOne(wait);
            }
        }

        // ---- planets (settings "body": mercury ... neptune) ----
        Texture pTex, pRing, pClouds; string pTexFor;
        void UpdatePlanet()
        {
            PlanetInfo p = Planets.Get(sc.S.Body);
            if (pTexFor != p.Key)
            {
                string td = Path.Combine(Path.GetDirectoryName(dir.TrimEnd('\\')), "textures");
                pTex = Planets.Load(Path.Combine(td, p.Texture), 512);
                pRing = p.HasRing ? Planets.Load(Path.Combine(td, "2k_saturn_ring_alpha.png"), 512) : null;
                pClouds = p.CloudTexture != null ? Planets.Load(Path.Combine(td, p.CloudTexture), 512) : null;
                pTexFor = p.Key;
                Log.Write("showing " + p.Name);
            }
            PlanetGeo g = Planets.Geometry(p, DateTime.UtcNow, dir);
            int R = Math.Max(8, (int)(sc.MoonR * p.DisplayScale));
            bool first = sc.Moon == null;
            sc.Moon = Planets.Render(p, pTex, pRing, pClouds, g, R, true, sc.T.Glow, sc.S.MoonGlow.Enabled ? sc.S.MoonGlow.Amount : 0, sc.T);
            forceRefresh = false;
            if (first) Log.Write(p.Name + " ready (" + g.Illum.ToString("0", CultureInfo.InvariantCulture) + "% lit)");
        }

        public void UpdateOnce()
        {
            if (Planets.IsPlanet(sc.S.Body)) { UpdatePlanet(); return; }
            DateTime now = DateTime.UtcNow;
            DateTime hour = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Utc);
            int alpha = (int)Math.Round((now - hour).TotalSeconds / 3600.0 * 255);
            string key = hour.ToString("yyyy-MM-dd'T'HH", CultureInfo.InvariantCulture) + "|" + alpha + "|" + sc.MoonR;
            if (key == lastKey && !forceRefresh) return;          // picture would look identical: skip
            forceRefresh = false;
            MoonData a = Get(hour), b = Get(hour.AddHours(1)), f = Get(FULL_MOON);
            bool first = sc.Moon == null;
            sc.Moon = Build(a, b, f, alpha / 255.0);
            lastKey = key;
            if (first) Log.Write("moon ready (" + key + ")");
            List<string> drop = new List<string>();
            foreach (string k in cache.Keys) if (cache[k] != a && cache[k] != b && cache[k] != f) drop.Add(k);
            foreach (string k in drop) cache.Remove(k);
        }

        static string Curl(string url, string outFile)
        {
            ProcessStartInfo psi = new ProcessStartInfo("curl.exe",
                "-s -f -m 60 " + (outFile != null ? "-o \"" + outFile + "\" " : "") + "\"" + url + "\"");
            psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.RedirectStandardOutput = true;
            using (Process p = Process.Start(psi))
            {
                string o = p.StandardOutput.ReadToEnd(); p.WaitForExit();
                if (p.ExitCode != 0) throw new Exception("download failed (curl exit " + p.ExitCode + "): " + url);
                return o;
            }
        }

        /// <summary>Keep the cache small: NASA moon files older than 3 days are deleted
        /// (except the full-moon picture used for earthshine).</summary>
        public static void PruneCache(string dir)
        {
            try
            {
                string keep = FULL_MOON.ToString("yyyy-MM-dd'T'HH", CultureInfo.InvariantCulture);
                foreach (string f in Directory.GetFiles(dir, "moon_*"))
                    if (f.IndexOf(keep, StringComparison.Ordinal) < 0 && File.GetLastWriteTimeUtc(f) < DateTime.UtcNow.AddDays(-3))
                        File.Delete(f);
            }
            catch { }
        }

        static string Find(string json, string pattern)
        {
            Match m = Regex.Match(json, pattern);
            if (!m.Success) throw new Exception("unexpected NASA response");
            return m.Groups[1].Value;
        }

        MoonData Get(DateTime h)
        {
            string stamp = h.ToString("yyyy-MM-dd'T'HH", CultureInfo.InvariantCulture);
            string k = stamp + (south ? "_s" : "");
            MoonData md;
            if (cache.TryGetValue(k, out md)) return md;

            string jpg = Path.Combine(dir, "moon_" + k + ".jpg"), js = Path.Combine(dir, "moon_" + k + ".json");
            string json = File.Exists(js) ? File.ReadAllText(js) : null;
            if (json == null)
            {
                json = Curl("https://svs.gsfc.nasa.gov/api/dialamoon/" + stamp + ":00", null);
                File.WriteAllText(js, json);
            }
            if (!File.Exists(jpg))
            {
                string url = Find(json, (south ? "\"su_image\"" : "\"image\"") + "\\s*:\\s*\\{[^}]*?\"url\"\\s*:\\s*\"([^\"]+)\"");
                if (url.StartsWith("http:")) url = "https:" + url.Substring(5);
                string part = jpg + ".part";
                Curl(url, part);
                if (File.Exists(jpg)) File.Delete(jpg);
                File.Move(part, jpg);
                PruneCache(dir);
            }

            md = new MoonData();
            md.Diam = double.Parse(Find(json, "\"diameter\"\\s*:\\s*([0-9.]+)"), CultureInfo.InvariantCulture);
            using (Bitmap bm = new Bitmap(jpg))
            {
                int w = bm.Width, hh = bm.Height;
                BitmapData d = bm.LockBits(new Rectangle(0, 0, w, hh), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                byte[] raw = new byte[d.Stride * hh];
                Marshal.Copy(d.Scan0, raw, 0, raw.Length);
                int stride = d.Stride;
                bm.UnlockBits(d);
                md.Size = w; md.Lum = new float[w * hh];
                for (int y = 0; y < hh; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int o = y * stride + x * 3;
                        md.Lum[y * w + x] = (0.114f * raw[o] + 0.587f * raw[o + 1] + 0.299f * raw[o + 2]) / 255f;
                    }
            }
            cache[k] = md;
            return md;
        }

        static double Sample(MoonData m, double u, double v, double rSrc, int R)
        {
            double c = (m.Size - 1) / 2.0, step = rSrc / R, sum = 0; int n = 0;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int ix = (int)(c + u * rSrc + i * step / 3), iy = (int)(c + v * rSrc + j * step / 3);
                    if (ix < 0 || iy < 0 || ix >= m.Size || iy >= m.Size) continue;
                    sum += m.Lum[iy * m.Size + ix]; n++;
                }
            return n > 0 ? sum / n : 0;
        }

        MoonSprite Build(MoonData a, MoonData b, MoonData f, double t)
        {
            int[] MOON = sc.T.Moon; int RIM = sc.T.MoonRim, GLOW = sc.T.Glow & 0xFFFFFF;
            Element glowSet = sc.S.MoonGlow;
            int R = sc.MoonR, S = (int)(R * 2 * 1.5) + 2, c = S / 2;
            int[] px = new int[S * S];
            double rA = REF_R * a.Diam / REF_DIAM, rB = REF_R * b.Diam / REF_DIAM, rF = REF_R * f.Diam / REF_DIAM;
            int lit = 0, tot = 0;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    double u = (x + 0.5 - c) / R, v = (y + 0.5 - c) / R, d = Math.Sqrt(u * u + v * v);
                    if (d > 1) continue;
                    double lum = Sample(a, u, v, rA, R) * (1 - t) + Sample(b, u, v, rB, R) * t;
                    double darkV = 0.03 + Sample(f, u, v, rF, R) * 0.30;
                    double litV = lum < 0.05 ? 0 : 0.38 + 0.62 * Math.Pow(Math.Min(1, (lum - 0.05) / 0.7), 0.8);
                    int idx = Px.Dither(Math.Max(darkV, litV), MOON.Length, x, y);
                    int col = MOON[idx];
                    if (d > 1 - 1.3 / R && idx < 4) col = RIM;
                    px[y * S + x] = col;
                    tot++; if (litV > 0) lit++;
                }
            double litFrac = (double)lit / Math.Max(1, tot);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    double u = (x + 0.5 - c) / R, v = (y + 0.5 - c) / R, d = Math.Sqrt(u * u + v * v);
                    if (d <= 1 || d >= 1.45 || !glowSet.Enabled) continue;
                    double g = 1 - (d - 1) / 0.45; g = Math.Min(1, g * g * (0.3 + 0.7 * litFrac) * glowSet.Amount);
                    int q = Px.Dither(g, 5, x, y);
                    if (q > 0) px[y * S + x] = ((int)(q / 4.0 * 0.5 * 255) << 24) | GLOW;
                }
            MoonSprite ms = new MoonSprite(); ms.Pixels = px; ms.S = S; ms.Lit = litFrac;
            return ms;
        }
    }

    // ------------------------------------------------------------------ window behind the desktop icons
    public class WallForm : Form
    {
        Scene sc; int scale; string cacheDir;
        System.Windows.Forms.Timer check = new System.Windows.Forms.Timer();
        System.Windows.Forms.Timer nudge = new System.Windows.Forms.Timer();
        Stopwatch clock = Stopwatch.StartNew();
        Native.BITMAPINFOHEADER bmi;
        IntPtr desktopParent, hwnd;
        readonly object frameLock = new object();
        Thread renderThread;
        volatile bool running, active;
        volatile int targetFps = 30;
        AutoResetEvent wake = new AutoResetEvent(false);
        bool locked; int flip, nudgeCount, efficiency = -1;
        public int Fps = 30, BatteryFps = 15;
        public bool ExplorerLost, SaveStillOnStart;
        bool closingOnPurpose;
        public string Mode = "";
        double statStart = -1, statWorst; int statFrames; bool statLogged;

        public WallForm(Scene s, int pixelScale, Rectangle screen, string cache)
        {
            sc = s; scale = pixelScale; cacheDir = cache;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual; Bounds = screen; BackColor = Color.Black;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque, true);
            bmi = new Native.BITMAPINFOHEADER();
            bmi.biSize = Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
            bmi.biWidth = sc.W; bmi.biHeight = -sc.H; bmi.biPlanes = 1; bmi.biBitCount = 32;
            check.Interval = 1000; check.Tick += delegate { CheckState(); };
            nudge.Interval = 5000; nudge.Tick += delegate { NudgeTick(); };
            reload.Interval = 700; reload.Tick += delegate { reload.Stop(); ReloadSettings(); };
            SystemEvents.SessionSwitch += OnSession;
        }

        // ---------------------------------------------------------- live settings reload
        public MoonUpdater Updater;
        public string SettingsPath;
        public bool RestartRequested;
        FileSystemWatcher watcher;
        System.Windows.Forms.Timer reload = new System.Windows.Forms.Timer();

        void WatchSettings()
        {
            if (string.IsNullOrEmpty(SettingsPath)) return;
            watcher = new FileSystemWatcher(Path.GetDirectoryName(SettingsPath), Path.GetFileName(SettingsPath));
            watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName;
            FileSystemEventHandler h = delegate { try { BeginInvoke((MethodInvoker)delegate { reload.Stop(); reload.Start(); }); } catch { } };
            watcher.Changed += h; watcher.Created += h;
            watcher.Renamed += delegate { try { BeginInvoke((MethodInvoker)delegate { reload.Stop(); reload.Start(); }); } catch { } };
            watcher.EnableRaisingEvents = true;
        }

        void ReloadSettings()
        {
            Settings ns = Settings.Load(SettingsPath);
            Settings old = sc.S;
            if (ns.PixelSize != old.PixelSize || ns.SouthernHemisphere != old.SouthernHemisphere || ns.Body != old.Body)
            {
                // these change the pixel grid / data source: restart the whole wallpaper
                Log.Write("settings changed (needs restart) - restarting wallpaper");
                RestartRequested = true; ExplorerLost = false; closingOnPurpose = true;
                running = false; wake.Set(); check.Stop(); nudge.Stop();
                Application.ExitThread();
                return;
            }
            lock (frameLock)
            {
                sc.S = ns;
                sc.Build();
                sc.Render(clock.Elapsed.TotalSeconds);
                BlitLocked();
            }
            Fps = ns.Fps; BatteryFps = ns.BatteryFps;
            if (Updater != null) Updater.Refresh();
            efficiency = -1; CheckState();
            Log.Write("settings reloaded (theme " + ns.Theme + ")");
        }

        protected override void WndProc(ref Message m)
        {
            // WM_DESTROY we didn't ask for = Windows rebuilt the wallpaper layer (theme or
            // wallpaper change, Explorer restart). Flag it so the launcher re-attaches.
            if (m.Msg == 0x0002)
            {
                running = false; wake.Set();
                if (!closingOnPurpose && !ExplorerLost)
                {
                    ExplorerLost = true;
                    Log.Write("desktop layer was rebuilt by Windows - re-attaching");
                }
            }
            base.WndProc(ref m);
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x80 | 0x08000000; return cp; }   // toolwindow, no-activate
        }

        void OnSession(object o, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock) locked = true;
            if (e.Reason == SessionSwitchReason.SessionUnlock) { locked = false; Nudge(); }
            CheckState();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            hwnd = Handle;
            if (SaveStillOnStart)
            {
                // Setting the normal wallpaper makes Windows rebuild its wallpaper layer,
                // so do it once, before attaching to that layer.
                sc.Render(0);
                SaveStillWallpaper();
                Thread.Sleep(1500);
            }
            Attach();
            Log.Write("attached to desktop, mode=" + Mode + ", parent=" + Native.ClassOf(desktopParent));
            if (Native.GetParent(hwnd) != desktopParent)
            {
                Log.Write("attach failed - exiting");
                closingOnPurpose = true;
                // never leave a full-screen window sitting on top of the user's apps
                Mode = "attach-failed"; Close(); return;
            }
            lock (frameLock) { sc.Render(0); BlitLocked(); }

            running = true;
            renderThread = new Thread(RenderLoop);
            renderThread.IsBackground = true; renderThread.Name = "PixelMoon render";
            renderThread.Start();
            CheckState(); check.Start(); nudge.Start();
            WatchSettings();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SystemEvents.SessionSwitch -= OnSession;
            running = false; wake.Set();
            check.Stop(); nudge.Stop(); reload.Stop();
            if (watcher != null) { watcher.EnableRaisingEvents = false; watcher.Dispose(); }
            if (renderThread != null) renderThread.Join(1000);
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e) { Blit(); }

        void Blit() { lock (frameLock) BlitLocked(); }

        void BlitLocked()
        {
            IntPtr dc = Native.GetDC(hwnd);
            if (dc == IntPtr.Zero) return;
            Native.SetStretchBltMode(dc, 3);   // COLORONCOLOR = crisp nearest-neighbour pixels
            Native.StretchDIBits(dc, 0, 0, sc.W * scale, sc.H * scale, 0, 0, sc.W, sc.H, sc.Frame, ref bmi, 0, 0x00CC0020);
            Native.ReleaseDC(hwnd, dc);
        }

        // ---------------------------------------------------------- smooth frame pacing
        // Frames are lined up with the screen's own refresh (DwmFlush waits for it), so every
        // frame is shown for the same length of time -> even, smooth motion. Between frames the
        // thread sleeps; it only wakes for the last refresh or two before a frame is due.
        void RenderLoop()
        {
            double last = clock.Elapsed.TotalMilliseconds;
            while (running)
            {
                if (!active) { wake.WaitOne(1000); last = clock.Elapsed.TotalMilliseconds; continue; }
                double frameMs = 1000.0 / Math.Max(1, targetFps);
                while (running && active)
                {
                    double since = clock.Elapsed.TotalMilliseconds - last;
                    if (since >= frameMs - 6) break;                     // due (6 ms = within half a 60 Hz refresh)
                    double remain = frameMs - since;
                    if (remain > 22) { wake.WaitOne((int)(remain - 20)); continue; }   // coarse sleep, keep a refresh of margin
                    double t0 = clock.Elapsed.TotalMilliseconds;
                    int hr = Native.DwmFlush();                           // wait for the next screen refresh
                    if (hr != 0 || clock.Elapsed.TotalMilliseconds - t0 < 1.0)
                        Thread.Sleep(Math.Max(1, (int)remain));          // no compositor: plain timing
                }
                if (!running || !active) continue;
                double now = clock.Elapsed.TotalMilliseconds;
                Stats(now - last, now);
                last = now;
                lock (frameLock)
                {
                    sc.Render(now / 1000.0);
                    BlitLocked();
                }
            }
        }

        void Stats(double gap, double now)
        {
            if (statLogged) return;
            if (statStart < 0) { statStart = now; return; }
            statFrames++; if (gap > statWorst) statWorst = gap;
            if (now - statStart >= 20000)
            {
                statLogged = true;
                Log.Write(string.Format(CultureInfo.InvariantCulture, "animation: {0:0.0} fps average (target {1}), slowest frame {2:0} ms",
                    statFrames * 1000.0 / (now - statStart), targetFps, statWorst));
            }
        }

        // ---------------------------------------------------------- staying visible on the desktop
        /// <summary>A real 1-pixel size change makes the desktop compositor pick the window up
        /// again. The changed row is at the very bottom, behind the taskbar, so it's not seen.</summary>
        void Nudge()
        {
            if (Mode != "24H2" || hwnd == IntPtr.Zero) return;
            int w = sc.W * scale, h = sc.H * scale;
            Native.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, w, h - 1, 0x0004 | 0x0010);
            Native.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, w, h, 0x0004 | 0x0010 | 0x0040);
            Blit();
        }

        void NudgeTick()
        {
            if (Mode != "24H2") { nudge.Stop(); return; }
            // Windows may have swapped its wallpaper layer while starting up
            IntPtr wk = Native.FindWindowEx(progmanWnd, IntPtr.Zero, "WorkerW", null);
            if (wk != IntPtr.Zero && wk != desktopParent) { Place24H2(wk); desktopParent = wk; Log.Write("moved to new wallpaper layer"); }
            Nudge();
            // after login Windows keeps rearranging the desktop for a while: every 5 s for the
            // first 3 minutes, then once a minute as a safety net
            if (++nudgeCount == 36) nudge.Interval = 60000;
        }

        void Attach()
        {
            IntPtr progman = Native.FindWindow("Progman", null), r;
            Native.SendMessageTimeout(progman, 0x052C, new IntPtr(0xD), new IntPtr(1), 0, 1000, out r);
            Native.SendMessageTimeout(progman, 0x052C, IntPtr.Zero, IntPtr.Zero, 0, 1000, out r);
            IntPtr defView = Native.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
            IntPtr worker = Native.FindWindowEx(progman, IntPtr.Zero, "WorkerW", null);
            int w = sc.W * scale, h = sc.H * scale;
            if (defView != IntPtr.Zero && worker != IntPtr.Zero)
            {
                // Windows 11 24H2+: icons (DefView) and the wallpaper layer (WorkerW) are both
                // children of Progman. Drawing inside WorkerW puts us above the wallpaper and
                // below the icons (tested on build 26200).
                int st = Native.GetWindowLong(hwnd, -16);
                Native.SetWindowLong(hwnd, -16, (st & ~unchecked((int)0x80000000)) | 0x40000000);   // WS_CHILD
                // the new desktop is composed without a redirection bitmap: child windows are
                // only shown if they are layered
                Native.SetWindowLong(hwnd, -20, Native.GetWindowLong(hwnd, -20) | 0x80000);         // WS_EX_LAYERED
                Native.SetLayeredWindowAttributes(hwnd, 0, 255, 2);                                  // fully opaque
                progmanWnd = progman; defViewWnd = defView;
                Place24H2(worker);
                desktopParent = worker; Mode = "24H2";
            }
            else
            {
                // Classic layout: a top-level WorkerW sits behind the icon window.
                IntPtr wk = IntPtr.Zero;
                Native.EnumWindows(delegate(IntPtr hw, IntPtr l)
                {
                    if (Native.FindWindowEx(hw, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
                        wk = Native.FindWindowEx(IntPtr.Zero, hw, "WorkerW", null);
                    return true;
                }, IntPtr.Zero);
                if (wk == IntPtr.Zero) wk = progman;
                Native.SetParent(hwnd, wk);
                Native.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, w, h, 0x0004 | 0x0010 | 0x0040);
                desktopParent = wk; Mode = "classic";
            }
        }

        IntPtr progmanWnd, defViewWnd;
        /// <summary>24H2+: go via Progman (just below the icons), then into the wallpaper layer.
        /// This exact route is what makes Windows show the window (tested on build 26200).</summary>
        void Place24H2(IntPtr worker)
        {
            int w = sc.W * scale, h = sc.H * scale;
            Native.SetParent(hwnd, progmanWnd);
            Native.SetWindowPos(hwnd, defViewWnd, 0, 0, w, h, 0x0010 | 0x0040);
            Native.SetParent(hwnd, worker);
            Native.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, w, h, 0x0004 | 0x0010 | 0x0040);
            Blit();
        }

        bool DesktopCovered()
        {
            IntPtr fg = Native.GetForegroundWindow();
            if (fg == IntPtr.Zero || Native.IsIconic(fg)) return false;
            string cls = Native.ClassOf(fg);
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd") return false;
            if (Native.IsZoomed(fg)) return true;
            Native.RECT rc;
            if (Native.GetWindowRect(fg, out rc))
            {
                Rectangle s = Screen.PrimaryScreen.Bounds;
                if (rc.L <= s.Left && rc.T <= s.Top && rc.R >= s.Right && rc.B >= s.Bottom) return true;   // fullscreen
            }
            return false;
        }

        void CheckState()
        {
            if (!Native.IsWindow(desktopParent) || !Native.IsWindow(hwnd))
            {
                // Explorer restarted / the desktop was rebuilt: our window went down with it.
                // Close() does nothing on an already-destroyed window, so end this window's
                // message loop directly; the launcher then re-attaches a fresh window.
                if (!ExplorerLost) Log.Write("desktop layer gone - re-attaching");
                ExplorerLost = true;
                running = false; wake.Set();
                check.Stop(); nudge.Stop();
                Application.ExitThread();
                return;
            }
            bool battery = Native.SavingPower();
            int fps = battery ? BatteryFps : Fps;
            bool run = !locked && fps > 0 && !DesktopCovered();
            targetFps = Math.Max(1, fps);

            // Efficiency mode (EcoQoS) delays timers, which makes animation stutter: use it
            // only while paused or on battery.
            int eff = (!run || battery) ? 1 : 0;
            if (eff != efficiency) { Native.SetEfficiency(eff == 1); efficiency = eff; }

            if (run && !active) { active = true; wake.Set(); Nudge(); }   // desktop visible again
            else if (!run && active) active = false;
        }

        /// <summary>Also keep the normal Windows wallpaper in sync, so the desktop looks right
        /// before this starts at login, or if it's stopped.</summary>
        void SaveStillWallpaper()
        {
            if (sc.Moon == null) return;    // no moon yet (offline first run): keep the current wallpaper
            try
            {
                flip = 1 - flip;
                string path = Path.Combine(cacheDir, "pixel_wall_" + flip + ".jpg");
                using (Bitmap bmp = sc.ToBitmap(scale)) bmp.Save(path, ImageFormat.Jpeg);
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
                {
                    k.SetValue("WallpaperStyle", "10"); k.SetValue("TileWallpaper", "0");
                }
                Native.SystemParametersInfo(20, 0, path, 3);
            }
            catch { }
        }
    }
}

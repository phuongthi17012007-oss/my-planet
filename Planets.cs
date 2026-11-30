// Planets.cs - real-time planets for both wallpaper styles.
// Geometry (phase, which side faces us, sun direction, distance) comes from NASA/JPL
// Horizons; surfaces from the Solar System Scope maps in textures\ (CC BY 4.0).
// C# 5 (Windows PowerShell 5.1 compiler).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace PixelMoon
{
    public class PlanetInfo
    {
        public string Key, Name, Texture, Fact, CloudTexture;
        public int Id;
        public string Center = "500@399";        // observer: Earth's centre (Earth itself is seen from the Moon)
        public bool EastLongitude;               // Horizons longitudes are east-positive for Earth, west for the others
        public double Flattening, DisplayScale = 0.92, DayHours, Atmosphere;
        public int AtmosphereColor = 0xffffff;
        public bool HasRing; public double RingIn = 1.24, RingOut = 2.27;
        public string[] Palette;                 // pixel style: hand-picked colours, dark -> light
    }

    public class PlanetGeo
    {
        public double Illum, ObsLon, ObsLat, SunLon, SunLat, RangeAu, Elongation;
        public bool Evening;                     // "/T": trails the Sun = evening sky
    }

    public class Texture { public int W, H; public int[] Px; }

    public static class Planets
    {
        static readonly Dictionary<string, PlanetInfo> all = new Dictionary<string, PlanetInfo>();
        static void Add(PlanetInfo p) { all[p.Key] = p; }

        static Planets()
        {
            Add(new PlanetInfo { Key = "mercury", Name = "Mercury", Id = 199, Texture = "2k_mercury.jpg", DayHours = 4222.6,
                Fact = "A day lasts 176 Earth days",
                Palette = new[] { "#1a1626", "#2e2838", "#4a4250", "#6a6070", "#8c8290", "#ada3ae", "#cfc6cc", "#efe8e8" } });
            Add(new PlanetInfo { Key = "venus", Name = "Venus", Id = 299, Texture = "2k_venus_atmosphere.jpg", DayHours = 2802, Atmosphere = 0.35, AtmosphereColor = 0xfff0c8,
                Fact = "Spins backwards, under clouds of sulfuric acid",
                Palette = new[] { "#2a1e1a", "#4a3626", "#74563a", "#9c7a4e", "#c09e68", "#dcbf86", "#efdcaa", "#fff4d6" } });
            Add(new PlanetInfo { Key = "earth", Name = "Earth", Id = 399, Center = "500@301", EastLongitude = true, Texture = "2k_earth_daymap.jpg", CloudTexture = "2k_earth_clouds.jpg", DayHours = 24, Atmosphere = 0.45, AtmosphereColor = 0x9cc8ff,
                Fact = "The only world known to hold life",
                Palette = new[] { "#0c1230", "#163062", "#1f5aa0", "#3f8ad0", "#7cc0ea", "#2b4a2a", "#4f7a3a", "#8aa860", "#c8b47e", "#e6eefc", "#ffffff" } });
            Add(new PlanetInfo { Key = "mars", Name = "Mars", Id = 499, Texture = "2k_mars.jpg", DayHours = 24.62, Atmosphere = 0.12, AtmosphereColor = 0xffc8a0,
                Fact = "Home of Olympus Mons, the tallest volcano known",
                Palette = new[] { "#1e1018", "#3a1a1a", "#62261e", "#8e3a26", "#b45232", "#d06e40", "#e8955c", "#f6c08a", "#fff0dc" } });
            Add(new PlanetInfo { Key = "jupiter", Name = "Jupiter", Id = 599, Texture = "2k_jupiter.jpg", DayHours = 9.925, Flattening = 0.0649, Atmosphere = 0.2, AtmosphereColor = 0xfff0dc,
                Fact = "One day lasts under 10 hours",
                Palette = new[] { "#241820", "#3e2a2a", "#6a4434", "#94664a", "#b98a62", "#d8b28a", "#efd6b4", "#fff4e2", "#a5523c", "#d98a6a" } });
            Add(new PlanetInfo { Key = "saturn", Name = "Saturn", Id = 699, Texture = "2k_saturn.jpg", DayHours = 10.56, Flattening = 0.098, Atmosphere = 0.15, AtmosphereColor = 0xfff4dc,
                HasRing = true, DisplayScale = 0.46, Fact = "Its rings are mostly water ice",
                Palette = new[] { "#24201e", "#423830", "#6c5c46", "#968060", "#bda57e", "#dcc69e", "#f0e2c0", "#fff8e6" } });
            Add(new PlanetInfo { Key = "uranus", Name = "Uranus", Id = 799, Texture = "2k_uranus.jpg", DayHours = 17.24, Flattening = 0.023, Atmosphere = 0.3, AtmosphereColor = 0xc8fff8,
                Fact = "Rolls around the Sun on its side",
                Palette = new[] { "#0e2a32", "#1a4a56", "#2a6e78", "#4a949a", "#78bcbc", "#a6dcd8", "#d2f2ee" } });
            Add(new PlanetInfo { Key = "neptune", Name = "Neptune", Id = 899, Texture = "2k_neptune.jpg", DayHours = 16.11, Flattening = 0.017, Atmosphere = 0.3, AtmosphereColor = 0xb8d0ff,
                Fact = "Has the fastest winds in the Solar System",
                Palette = new[] { "#0a1236", "#14225e", "#1e3a8e", "#2e58b8", "#4a7ed8", "#78a8ee", "#b0d0fa", "#e2efff" } });
        }

        public static bool IsPlanet(string key) { return key != null && all.ContainsKey(key); }
        public static PlanetInfo Get(string key) { return all[key]; }
        public static string[] Keys { get { return new List<string>(all.Keys).ToArray(); } }

        // ------------------------------------------------------------ JPL Horizons
        /// <summary>Geometry at a given UTC time, interpolated between hourly Horizons rows
        /// (cached in cacheDir), so rotation is smooth between hours.</summary>
        public static PlanetGeo Geometry(PlanetInfo p, DateTime utc, string cacheDir)
        {
            DateTime h0 = new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, DateTimeKind.Utc);
            PlanetGeo a = Row(p, h0, cacheDir), b = Row(p, h0.AddHours(1), cacheDir);
            double t = (utc - h0).TotalHours;
            PlanetGeo g = new PlanetGeo();
            g.Illum = a.Illum + (b.Illum - a.Illum) * t;
            g.ObsLon = LerpAngle(a.ObsLon, b.ObsLon, t, p.DayHours); g.ObsLat = a.ObsLat + (b.ObsLat - a.ObsLat) * t;
            g.SunLon = LerpAngle(a.SunLon, b.SunLon, t, p.DayHours); g.SunLat = a.SunLat + (b.SunLat - a.SunLat) * t;
            g.RangeAu = a.RangeAu + (b.RangeAu - a.RangeAu) * t; g.Elongation = a.Elongation; g.Evening = a.Evening;
            return g;
        }

        // every planet turns less than 180 deg per hour, so the shortest way round is the right one
        static double LerpAngle(double a, double b, double t, double dayHours)
        {
            double d = b - a;
            while (d > 180) d -= 360;
            while (d < -180) d += 360;
            return a + d * t;
        }

        static PlanetGeo Row(PlanetInfo p, DateTime hour, string cacheDir)
        {
            string stamp = hour.ToString("yyyy-MM-dd'T'HH", CultureInfo.InvariantCulture);
            string file = Path.Combine(cacheDir, "planet_" + p.Key + "_" + stamp + ".txt");
            string text;
            if (File.Exists(file)) text = File.ReadAllText(file);
            else
            {
                // fetch 24 hours at once: one request per planet per day
                string start = hour.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), stop = hour.AddHours(24).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                string url = "https://ssd.jpl.nasa.gov/api/horizons.api?format=text&COMMAND='" + p.Id + "'&OBJ_DATA='NO'&MAKE_EPHEM='YES'&EPHEM_TYPE='OBSERVER'"
                           + "&CENTER='" + p.Center + "'&START_TIME='" + start.Replace(" ", "%20") + "'&STOP_TIME='" + stop.Replace(" ", "%20") + "'&STEP_SIZE='1%20h'"
                           + "&QUANTITIES='10,14,15,20,23'&CSV_FORMAT='YES'";
                string all = Curl(url);
                int s = all.IndexOf("$$SOE"), e = all.IndexOf("$$EOE");
                if (s < 0 || e < 0) throw new Exception("unexpected Horizons answer for " + p.Name);
                string[] lines = all.Substring(s + 5, e - s - 5).Trim().Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string ln = lines[i].Trim(); if (ln.Length == 0) continue;
                    DateTime t = hour.AddHours(i);
                    File.WriteAllText(Path.Combine(cacheDir, "planet_" + p.Key + "_" + t.ToString("yyyy-MM-dd'T'HH", CultureInfo.InvariantCulture) + ".txt"), ln);
                }
                if (!File.Exists(file)) throw new Exception("Horizons returned no row for " + stamp);
                text = File.ReadAllText(file);
                // tidy: drop cached rows older than 2 days
                foreach (string old in Directory.GetFiles(cacheDir, "planet_*.txt"))
                    if (File.GetLastWriteTimeUtc(old) < DateTime.UtcNow.AddDays(-2)) { try { File.Delete(old); } catch { } }
            }
            // Date, , , Illu%, ObsSub-LON, ObsSub-LAT, SunSub-LON, SunSub-LAT, delta, deldot, S-O-T, /r
            string[] f = text.Split(',');
            Func<int, double> N = i => double.Parse(f[i].Trim(), CultureInfo.InvariantCulture);
            PlanetGeo g = new PlanetGeo();
            g.Illum = N(3); g.ObsLon = N(4); g.ObsLat = N(5); g.SunLon = N(6); g.SunLat = N(7);
            g.RangeAu = N(8); g.Elongation = N(10); g.Evening = f[11].Trim() == "/T";
            return g;
        }

        static string Curl(string url)
        {
            ProcessStartInfo psi = new ProcessStartInfo("curl.exe", "-s -f -m 60 \"" + url + "\"");
            psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.RedirectStandardOutput = true;
            using (Process pr = Process.Start(psi))
            {
                string o = pr.StandardOutput.ReadToEnd(); pr.WaitForExit();
                if (pr.ExitCode != 0) throw new Exception("Horizons request failed (curl exit " + pr.ExitCode + ")");
                return o;
            }
        }

        // ------------------------------------------------------------ textures
        public static Texture Load(string path, int maxWidth)
        {
            using (Bitmap src = new Bitmap(path))
            {
                int w = Math.Min(maxWidth, src.Width), h = src.Height * w / src.Width;
                using (Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(src, 0, 0, w, h); }
                    Texture t = new Texture(); t.W = w; t.H = h; t.Px = new int[w * h];
                    BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    for (int y = 0; y < h; y++) Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), t.Px, y * w, w);
                    b.UnlockBits(d);
                    return t;
                }
            }
        }

        static void Sample(Texture t, double u, double v, bool smooth, out double r, out double g, out double b, out double a)
        {
            u -= Math.Floor(u); v = v < 0 ? 0 : v > 1 ? 1 : v;
            double fx = u * t.W - 0.5, fy = v * (t.H - 1);
            if (!smooth)
            {
                int c = t.Px[Math.Min(t.H - 1, (int)Math.Round(fy)) * t.W + (((int)Math.Round(fx)) % t.W + t.W) % t.W];
                r = (c >> 16) & 255; g = (c >> 8) & 255; b = c & 255; a = ((c >> 24) & 255) / 255.0; return;
            }
            int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy); double tx = fx - x0, ty = fy - y0;
            int x1 = x0 + 1, y1 = Math.Min(t.H - 1, y0 + 1);
            x0 = (x0 % t.W + t.W) % t.W; x1 = (x1 % t.W + t.W) % t.W; y0 = Math.Max(0, y0);
            int c00 = t.Px[y0 * t.W + x0], c10 = t.Px[y0 * t.W + x1], c01 = t.Px[y1 * t.W + x0], c11 = t.Px[y1 * t.W + x1];
            r = Bil(c00 >> 16, c10 >> 16, c01 >> 16, c11 >> 16, tx, ty);
            g = Bil(c00 >> 8, c10 >> 8, c01 >> 8, c11 >> 8, tx, ty);
            b = Bil(c00, c10, c01, c11, tx, ty);
            a = Bil(c00 >> 24, c10 >> 24, c01 >> 24, c11 >> 24, tx, ty) / 255.0;
        }
        static double Bil(int a, int b, int c, int d, double tx, double ty)
        {
            a &= 255; b &= 255; c &= 255; d &= 255;
            return (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty;
        }

        // ------------------------------------------------------------ rendering
        static double[] Dir(double latDeg, double lonEastDeg)
        {
            double la = latDeg * Math.PI / 180, lo = lonEastDeg * Math.PI / 180;
            return new double[] { Math.Cos(la) * Math.Cos(lo), Math.Cos(la) * Math.Sin(lo), Math.Sin(la) };
        }

        /// <summary>Planet sprite (ARGB, transparent outside) of size S x S, planet radius R px.
        /// pixel = true: nearest-colour palette with ordered dithering (pixel-art style).</summary>
        public static MoonSprite Render(PlanetInfo p, Texture tex, Texture ring, PlanetGeo g, int R, bool pixel, int glowRgb, double glowAmount)
        { return Render(p, tex, ring, null, g, R, pixel, glowRgb, glowAmount); }

        public static MoonSprite Render(PlanetInfo p, Texture tex, Texture ring, Texture clouds, PlanetGeo g, int R, bool pixel, int glowRgb, double glowAmount)
        { return Render(p, tex, ring, clouds, g, R, pixel, glowRgb, glowAmount, null); }

        /// <summary>theme (pixel style): colours are matched on the planet's natural palette, then
        /// leaned slightly toward the theme (Theme.Tint) so every world fits the scene.</summary>
        public static MoonSprite Render(PlanetInfo p, Texture tex, Texture ring, Texture clouds, PlanetGeo g, int R, bool pixel, int glowRgb, double glowAmount, Theme theme)
        {
            int extent = (int)Math.Ceiling(R * (p.HasRing ? p.RingOut * 1.02 : 1.45));
            int S = extent * 2 + 2; double c = S / 2.0;
            int[] px = new int[S * S];
            double sgn = p.EastLongitude ? 1 : -1;                     // to east longitude
            double[] o = Dir(g.ObsLat, sgn * g.ObsLon), s = Dir(g.SunLat, sgn * g.SunLon);
            double[] right = { -Math.Sin(sgn * g.ObsLon * Math.PI / 180), Math.Cos(sgn * g.ObsLon * Math.PI / 180), 0 };   // east on screen = right
            double[] up = { o[1] * right[2] - o[2] * right[1], o[2] * right[0] - o[0] * right[2], o[0] * right[1] - o[1] * right[0] };
            double flat = 1 - p.Flattening;
            int[] pal = null; double[][] palRgb = null;
            if (pixel)
            {
                pal = new int[p.Palette.Length]; palRgb = new double[pal.Length][];
                for (int i = 0; i < pal.Length; i++) { pal[i] = Theme.Parse(p.Palette[i]); palRgb[i] = new double[] { (pal[i] >> 16) & 255, (pal[i] >> 8) & 255, pal[i] & 255 }; }
                if (theme != null) for (int i = 0; i < pal.Length; i++) pal[i] = theme.Tint(pal[i]);   // match natural, draw tinted
            }
            int night = theme != null ? theme.Tint(unchecked((int)0xFF0a0818)) : unchecked((int)0xFF0a0818);
            int ar = (p.AtmosphereColor >> 16) & 255, ag = (p.AtmosphereColor >> 8) & 255, ab = p.AtmosphereColor & 255;
            int litN = 0, discN = 0;

            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    double u = (x + 0.5 - c) / R, v = (y + 0.5 - c) / R;
                    double vs = v / flat;                                   // oblate planets are squashed vertically
                    double d2 = u * u + vs * vs;
                    double pr = 0, pg = 0, pb = 0, pa = 0, depth = -9;
                    if (d2 <= 1)
                    {
                        double z = Math.Sqrt(1 - d2);
                        double X = u * right[0] - vs * up[0] + z * o[0], Y = u * right[1] - vs * up[1] + z * o[1], Z = u * right[2] - vs * up[2] + z * o[2];
                        double lat = Math.Asin(Math.Max(-1, Math.Min(1, Z))), lon = Math.Atan2(Y, X);
                        double tr, tg, tb, ta;
                        Sample(tex, 0.5 + lon / (2 * Math.PI), 0.5 - lat / Math.PI, !pixel, out tr, out tg, out tb, out ta);
                        if (clouds != null)
                        {
                            // cloud layer (white where the cloud map is bright)
                            double cr, cg, cb, ca;
                            Sample(clouds, 0.5 + lon / (2 * Math.PI), 0.5 - lat / Math.PI, !pixel, out cr, out cg, out cb, out ca);
                            double k = Math.Min(1, (cr + cg + cb) / (3 * 255.0) * 1.1);
                            tr = tr * (1 - k) + 250 * k; tg = tg * (1 - k) + 252 * k; tb = tb * (1 - k) + 255 * k;
                        }
                        double L = X * s[0] + Y * s[1] + Z * s[2];
                        double day = Smooth(-0.06, 0.10, L);
                        double shade = day * (0.30 + 0.70 * Math.Max(0, L)) * (0.82 + 0.18 * z);    // diffuse + a little limb darkening
                        double rim = Math.Pow(1 - z, 3) * p.Atmosphere * Math.Max(0, Smooth(-0.2, 0.3, L));
                        pr = tr * shade + ar * rim; pg = tg * shade + ag * rim; pb = tb * shade + ab * rim;
                        pa = 1; depth = z;
                        discN++; if (L > 0) litN++;
                    }
                    if (p.HasRing && ring != null && Math.Abs(o[2]) > 1e-3)
                    {
                        // ray through this screen point hits the ring plane (planet's equator, Z = 0)?
                        double t = (vs * up[2] - u * right[2]) / o[2];
                        double X = u * right[0] - vs * up[0] + t * o[0], Y = u * right[1] - vs * up[1] + t * o[1];
                        double rr = Math.Sqrt(X * X + Y * Y);
                        if (rr >= p.RingIn && rr <= p.RingOut && (pa == 0 || t > depth))
                        {
                            double rr_, rg_, rb_, ra_;
                            Sample(ring, (rr - p.RingIn) / (p.RingOut - p.RingIn) * 0.999, 0.5, !pixel, out rr_, out rg_, out rb_, out ra_);
                            // shadow of the planet on the ring (night side of the ring behind the planet)
                            double pl = X * s[0] + Y * s[1];
                            double side = X * X + Y * Y - pl * pl;
                            double shadow = (pl < 0 && side < 1) ? 0.15 : 1.0;
                            double bright = (0.55 + 0.45 * Math.Abs(s[2]) * 4) * shadow;
                            bright = Math.Min(1.1, bright);
                            double k = ra_;
                            pr = pr * (1 - k) + rr_ * bright * k; pg = pg * (1 - k) + rg_ * bright * k; pb = pb * (1 - k) + rb_ * bright * k;
                            pa = Math.Max(pa, k);
                        }
                    }
                    if (pa <= 0.02)
                    {
                        // soft glow around the planet (alpha), stronger the more of it is lit
                        double dist = Math.Sqrt(d2);
                        if (glowAmount > 0 && dist > 1 && dist < 1.45)
                        {
                            double gl = 1 - (dist - 1) / 0.45; gl = gl * gl * 0.5 * glowAmount * (0.3 + 0.7 * g.Illum / 100.0);
                            if (pixel) { int q = Px.Dither(Math.Min(1, gl * 2), 5, x, y); gl = q / 4.0 * 0.5; }
                            if (gl > 0.01) px[y * S + x] = ((int)(Math.Min(1, gl) * 255) << 24) | (glowRgb & 0xFFFFFF);
                        }
                        continue;
                    }
                    if (pixel)
                    {
                        // ordered dither, then the nearest colour of this planet's palette
                        double off = (Px.Bayer(x, y) - 0.5) * 34;
                        double qr = pr + off, qg = pg + off, qb = pb + off, best = double.MaxValue; int bi = 0;
                        double lum = (qr + qg + qb) / 3;
                        if (lum < 14) { px[y * S + x] = night; continue; }   // night side
                        for (int i = 0; i < pal.Length; i++)
                        {
                            double dr = qr - palRgb[i][0], dg = qg - palRgb[i][1], db = qb - palRgb[i][2];
                            double dd = 2 * dr * dr + 4 * dg * dg + 3 * db * db;
                            if (dd < best) { best = dd; bi = i; }
                        }
                        px[y * S + x] = pal[bi];
                    }
                    else
                    {
                        int a8 = (int)(Math.Min(1, pa) * 255);
                        px[y * S + x] = (a8 << 24) | (C255(pr) << 16) | (C255(pg) << 8) | C255(pb);
                    }
                }
            MoonSprite ms = new MoonSprite(); ms.Pixels = px; ms.S = S; ms.Lit = discN > 0 ? (double)litN / discN : 0;
            return ms;
        }

        static int C255(double v) { return v < 0 ? 0 : v > 255 ? 255 : (int)v; }
        static double Smooth(double e0, double e1, double x) { double t = (x - e0) / (e1 - e0); t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }

        public static Bitmap ToBitmap(MoonSprite m)
        {
            Bitmap b = new Bitmap(m.S, m.S, PixelFormat.Format32bppArgb);
            BitmapData d = b.LockBits(new Rectangle(0, 0, m.S, m.S), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < m.S; y++) Marshal.Copy(m.Pixels, y * m.S, new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), m.S);
            b.UnlockBits(d);
            return b;
        }
    }
}

// Settings.cs - settings.json (theme colours + every wallpaper element) for the pixel engine.
// C# 5 (Windows PowerShell 5.1 compiler). JSON parsing uses System.Web.Extensions.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Web.Script.Serialization;

namespace PixelMoon
{
    /// <summary>One wallpaper element: on/off plus an "amount" and "speed" multiplier (1 = default).</summary>
    public class Element
    {
        public bool Enabled = true;
        public double Amount = 1.0, Speed = 1.0;
        public Element() { }
        public Element(bool on) { Enabled = on; }
    }

    public class Settings
    {
        // general
        public string Body = "moon";               // moon now; planets later
        public string Theme = "lavender";
        public int Fps = 30, BatteryFps = 15, PixelSize = 0, Seed = 7;
        public double MoonSize = 0.52;
        public double BodyTint = 0.3;              // pixel style: how much the Moon/planets lean toward the theme colours (0..1)
        public bool SouthernHemisphere = false, StillWallpaper = true;

        // elements (Amount: how many / how dense, Speed: how fast; both 0..3, 1 = default)
        public Element Nebula = new Element(), Stars = new Element(), Twinkles = new Element(),
                       ShootingStars = new Element(), Clouds = new Element(), Planets = new Element(),
                       Satellite = new Element(), MoonGlow = new Element();

        // photo (original) version: LiveMoon.ps1
        public double PhotoMoonSize = 0.62;
        public Element PhotoStars = new Element(), PhotoSky = new Element(), PhotoEarthshine = new Element(),
                       PhotoInfo = new Element(), PhotoEvents = new Element();

        // colour overrides on top of the theme preset: key -> list of "#rrggbb"
        public Dictionary<string, string[]> Colors = new Dictionary<string, string[]>();

        public static Settings Load(string path)
        {
            Settings s = new Settings();
            if (path == null || !File.Exists(path)) return s;
            Dictionary<string, object> root;
            try { root = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(path)); }
            catch (Exception ex) { Log.Write("settings.json could not be read (" + ex.Message + ") - using defaults"); return s; }
            if (root == null) return s;

            s.Body = Str(root, "body", s.Body).ToLowerInvariant();
            s.Theme = Str(root, "theme", s.Theme).ToLowerInvariant();
            s.Fps = (int)Clamp(Num(root, "fps", s.Fps), 1, 60);
            s.BatteryFps = (int)Clamp(Num(root, "batteryFps", s.BatteryFps), 0, 60);
            s.PixelSize = (int)Clamp(Num(root, "pixelSize", s.PixelSize), 0, 12);
            s.Seed = (int)Num(root, "seed", s.Seed);
            s.MoonSize = Clamp(Num(root, "moonSize", s.MoonSize), 0.15, 0.9);
            s.BodyTint = Clamp(Num(root, "bodyTint", s.BodyTint), 0, 1);
            s.SouthernHemisphere = Bool(root, "southernHemisphere", s.SouthernHemisphere);
            s.StillWallpaper = Bool(root, "stillWallpaper", s.StillWallpaper);

            Dictionary<string, object> el = Obj(root, "elements");
            if (el != null)
            {
                s.Nebula = El(el, "nebula"); s.Stars = El(el, "stars"); s.Twinkles = El(el, "twinkles");
                s.ShootingStars = El(el, "shootingStars"); s.Clouds = El(el, "clouds"); s.Planets = El(el, "planets");
                s.Satellite = El(el, "satellite"); s.MoonGlow = El(el, "moonGlow");
            }

            Dictionary<string, object> ph = Obj(root, "photo");
            if (ph != null)
            {
                s.PhotoMoonSize = Clamp(Num(ph, "moonSize", s.PhotoMoonSize), 0.15, 0.95);
                s.PhotoStars = El(ph, "stars"); s.PhotoSky = El(ph, "skyByTime"); s.PhotoEarthshine = El(ph, "earthshine");
                s.PhotoInfo = El(ph, "info"); s.PhotoEvents = El(ph, "events");
            }

            Dictionary<string, object> cols = Obj(root, "colors");
            if (cols != null)
                foreach (KeyValuePair<string, object> kv in cols)
                {
                    List<string> list = new List<string>();
                    if (kv.Value is string) list.Add((string)kv.Value);
                    else if (kv.Value is IEnumerable) foreach (object o in (IEnumerable)kv.Value) if (o is string) list.Add((string)o);
                    if (list.Count > 0) s.Colors[kv.Key] = list.ToArray();
                }
            return s;
        }

        static Element El(Dictionary<string, object> d, string key)
        {
            Element e = new Element();
            object o;
            if (!d.TryGetValue(key, out o)) return e;
            if (o is bool) { e.Enabled = (bool)o; return e; }
            Dictionary<string, object> m = o as Dictionary<string, object>;
            if (m == null) return e;
            e.Enabled = Bool(m, "enabled", true);
            e.Amount = Clamp(Num(m, "amount", 1.0), 0, 3);
            e.Speed = Clamp(Num(m, "speed", 1.0), 0.1, 3);
            return e;
        }

        static Dictionary<string, object> Obj(Dictionary<string, object> d, string k) { object o; return d.TryGetValue(k, out o) ? o as Dictionary<string, object> : null; }
        static string Str(Dictionary<string, object> d, string k, string def) { object o; return d.TryGetValue(k, out o) && o is string ? (string)o : def; }
        static bool Bool(Dictionary<string, object> d, string k, bool def) { object o; return d.TryGetValue(k, out o) && o is bool ? (bool)o : def; }
        static double Num(Dictionary<string, object> d, string k, double def)
        {
            object o;
            if (!d.TryGetValue(k, out o) || o == null) return def;
            try { return Convert.ToDouble(o, CultureInfo.InvariantCulture); } catch { return def; }
        }
        static double Clamp(double v, double lo, double hi) { return v < lo ? lo : (v > hi ? hi : v); }
    }

    /// <summary>All colours the engine draws with, as dark-to-light ramps generated from a few
    /// key colours. The "lavender" preset lists today's exact palettes.</summary>
    public class Theme
    {
        public int[] Sky, Nebula, CloudFront, CloudBack, Tail, Moon, StarField, PlanetBody, PlanetRing, SmallPlanet;
        public int StarBright, StarSoft, TwinkleArm, TwinkleDiag, Glow, MoonRim, Dust;
        public int TintDark, TintLight; public double TintAmount;

        /// <summary>Lean a world's colour slightly toward the theme: shadows toward the theme's
        /// nebula colour, highlights toward its cloud colour. Hue of the world stays recognisable.</summary>
        public int Tint(int c)
        {
            if (TintAmount <= 0) return c;
            double l = (0.299 * ((c >> 16) & 255) + 0.587 * ((c >> 8) & 255) + 0.114 * (c & 255)) / 255.0;
            int d = Px.Lerp(c, TintDark, TintAmount * (1 - l) * 0.95);
            return Px.Lerp(d, TintLight, TintAmount * l * 0.55);
        }

        // preset key colours: sky, nebula, clouds, cloudsBack, moonShadow, moonLight, stars, starField, glow, shootingStar
        static readonly Dictionary<string, Dictionary<string, string[]>> Presets = new Dictionary<string, Dictionary<string, string[]>>();

        static void P(string name, params string[] kv)
        {
            Dictionary<string, string[]> d = new Dictionary<string, string[]>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[kv[i]] = kv[i + 1].Split(' ');
            Presets[name] = d;
        }

        static Theme()
        {
            P("lavender",
              "sky", "#07061a #0b0925 #100d31 #15113d #1b164a #231c58 #2c2467",
              "nebula", "#1d1650 #2a1f68 #3a2b85 #5139a3 #6d50c0 #9273de",
              "clouds", "#2c235f #413381 #5b47a3 #7b63c2 #a184d8 #c6a2e2 #e8bedf #ffdcd4",
              "cloudsBack", "#1a1446 #251c5c #342876 #463690 #5d49a8 #7a62bf",
              // the moon keeps its own natural white in every theme, like the planets keep theirs
              "moonShadow", "#121218 #191920 #22222b #2d2d38",
              "moonLight", "#5e5e68 #85858f #aaaab3 #cbcbd2 #e8e8ec #ffffff",
              "starField", "#4a3f88 #8478c4 #cfc5f2 #ffffff",
              "stars", "#fff4dc #e4d6ff",
              "glow", "#9a88e8",
              "shootingStar", "#fff6e2 #ffe0cc #f0bfd8 #c49ee6 #8f74d0 #5e4aa6");
            P("midnight",
              "sky", "#03060f #0d1b3a", "nebula", "#10264f #3f7fd0", "clouds", "#16244a #3d5a9a #8fb3e8 #e6f0ff",
              "stars", "#f2f6ff #cfe0ff",
              "glow", "#7fa8ff", "shootingStar", "#ffffff #4a6fb0");
            P("rose",
              "sky", "#12061a #3a1238", "nebula", "#3a1240 #e06aa8", "clouds", "#3a1440 #7a2f6e #e88fb8 #ffe0ea",
              "stars", "#fff0f6 #ffd6ea",
              "glow", "#f39ac4", "shootingStar", "#fff6fa #a04f8a");
            P("mint",
              "sky", "#04120f #0f3a34", "nebula", "#0d3b36 #5fd1b4", "clouds", "#0f3530 #2f7a6a #8fe0c8 #e8fff6",
              "stars", "#effff8 #c8f5e6",
              "glow", "#7fe0c4", "shootingStar", "#ffffff #3f9a86");
            P("sunset",
              "sky", "#1a0a1e #6a2a3a", "nebula", "#4a1a3a #f08a5a", "clouds", "#3a1830 #8a3a48 #f0a070 #ffe6c0",
              "stars", "#fff4e0 #ffd8c0",
              "glow", "#ffb07a", "shootingStar", "#fffaf0 #d06a5a");
            P("mono",
              "sky", "#050505 #262626", "nebula", "#1c1c1c #8a8a8a", "clouds", "#202020 #4a4a4a #b0b0b0 #f4f4f4",
              "stars", "#ffffff #dddddd",
              "glow", "#bdbdbd", "shootingStar", "#ffffff #707070");
        }

        public static string[] PresetNames { get { return new List<string>(Presets.Keys).ToArray(); } }

        /// <summary>Key colours of a preset (for the settings window); missing keys fall back to lavender.</summary>
        public static string[] PresetKey(string preset, string key)
        {
            Dictionary<string, string[]> d;
            if (!Presets.TryGetValue(preset ?? "", out d)) d = Presets["lavender"];
            string[] v;
            return d.TryGetValue(key, out v) ? v : Presets["lavender"][key];
        }

        public static Theme Make(Settings s)
        {
            Dictionary<string, string[]> k = new Dictionary<string, string[]>(Presets.ContainsKey(s.Theme) ? Presets[s.Theme] : Presets["lavender"]);
            foreach (KeyValuePair<string, string[]> kv in s.Colors) k[kv.Key] = kv.Value;   // per-colour overrides
            Theme t = new Theme();
            t.Sky = Ramp(Get(k, "sky"), 7);
            t.Nebula = Ramp(Get(k, "nebula"), 6);
            t.CloudFront = Ramp(Get(k, "clouds"), 8);
            // back clouds: given, or the front ramp pulled toward the sky so they sit further away
            t.CloudBack = k.ContainsKey("cloudsBack") && !s.Colors.ContainsKey("clouds") && !s.Colors.ContainsKey("sky")
                ? Ramp(Get(k, "cloudsBack"), 6) : Mix(Ramp(Get(k, "clouds"), 6), t.Sky[t.Sky.Length - 1], 0.42);
            int[] ms = Ramp(Get(k, "moonShadow"), 4), ml = Ramp(Get(k, "moonLight"), 6);
            t.Moon = new int[10]; Array.Copy(ms, t.Moon, 4); Array.Copy(ml, 0, t.Moon, 4, 6);
            t.TintDark = t.Nebula[2]; t.TintLight = t.CloudFront[6]; t.TintAmount = s.BodyTint;
            for (int i = 0; i < t.Moon.Length; i++) t.Moon[i] = t.Tint(t.Moon[i]);
            t.MoonRim = Px.Lerp(t.Moon[3], t.Moon[4], 0.5);
            int[] stars = Ramp(Get(k, "stars"), 2);
            t.StarBright = stars[0]; t.StarSoft = stars[1];
            t.Glow = Ramp(Get(k, "glow"), 1)[0];
            t.TwinkleArm = Px.Lerp(t.StarSoft, t.Glow, 0.45);
            t.TwinkleDiag = Px.Lerp(t.Glow, t.Sky[t.Sky.Length - 1], 0.25);
            t.Tail = Ramp(Get(k, "shootingStar"), 6);
            t.StarField = k.ContainsKey("starField") && !s.Colors.ContainsKey("stars") && !s.Colors.ContainsKey("sky")
                ? Ramp(Get(k, "starField"), 4)
                : new int[] { Px.Lerp(t.Sky[3], t.StarSoft, 0.30), Px.Lerp(t.Sky[3], t.StarSoft, 0.55), Px.Lerp(t.Sky[3], t.StarBright, 0.82), Px.C(0xffffff) };
            t.Dust = Px.Lerp(t.StarField[1], t.StarField[2], 0.5);

            // the little decorative planets follow the theme too (lavender keeps its original look)
            if (s.Theme == "lavender" && s.Colors.Count == 0)
            {
                t.PlanetBody = Ramp("#2e2360 #4a3a86 #7658a8 #a877b8 #d79cc2 #f6c6cc #ffe4d8".Split(' '), 7);
                t.PlanetRing = Ramp("#54468f #8d7cc6 #cdbfee".Split(' '), 3);
                t.SmallPlanet = Ramp("#1b2456 #2b4f86 #4a8cb6 #8fd2e0 #d8f4f0".Split(' '), 5);
            }
            else
            {
                t.PlanetBody = RampOf(new int[] { t.Sky[4], t.CloudFront[2], t.CloudFront[5], t.CloudFront[7] }, 7);
                t.PlanetRing = new int[] { t.Nebula[2], t.Nebula[4], t.StarSoft };
                t.SmallPlanet = RampOf(new int[] { t.Sky[3], t.Nebula[3], t.Glow, t.StarBright }, 5);
            }
            return t;
        }

        static string[] Get(Dictionary<string, string[]> k, string key)
        {
            string[] v;
            if (k.TryGetValue(key, out v) && v.Length > 0) return v;
            return Presets["lavender"][key];
        }

        public static int Parse(string hex)
        {
            string h = hex.Trim().TrimStart('#');
            if (h.Length == 3) h = "" + h[0] + h[0] + h[1] + h[1] + h[2] + h[2];
            int v;
            if (!int.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) v = 0xff00ff;
            return Px.C(v & 0xFFFFFF);
        }

        /// <summary>n colours spread evenly along the key colours (exact when counts match).</summary>
        public static int[] Ramp(string[] keys, int n)
        {
            int[] a = new int[keys.Length];
            for (int i = 0; i < keys.Length; i++) a[i] = Parse(keys[i]);
            int[] o = new int[n];
            if (a.Length == 1) { for (int i = 0; i < n; i++) o[i] = a[0]; return o; }
            for (int i = 0; i < n; i++)
            {
                double p = n == 1 ? 0 : i * (a.Length - 1) / (double)(n - 1);
                int j = Math.Min(a.Length - 2, (int)Math.Floor(p));
                o[i] = Px.Lerp(a[j], a[j + 1], p - j);
            }
            return o;
        }

        static int[] RampOf(int[] a, int n)
        {
            int[] o = new int[n];
            for (int i = 0; i < n; i++)
            {
                double p = i * (a.Length - 1) / (double)(n - 1);
                int j = Math.Min(a.Length - 2, (int)Math.Floor(p));
                o[i] = Px.Lerp(a[j], a[j + 1], p - j);
            }
            return o;
        }

        static int[] Mix(int[] ramp, int toward, double t)
        {
            int[] o = new int[ramp.Length];
            for (int i = 0; i < ramp.Length; i++) o[i] = Px.Lerp(ramp[i], toward, t);
            return o;
        }
    }
}

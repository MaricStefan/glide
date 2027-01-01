// Colours, fonts, and the blurred wallpaper the glass is made of.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Calcmar
{
    /// <summary>A pair of hues the glass is coloured with, instead of the wallpaper.</summary>
    public class Theme
    {
        public readonly string Name; public readonly double Hue, Second, Sat;
        public Theme(string name, double hue, double second, double sat) { Name = name; Hue = hue; Second = second; Sat = sat; }
    }

    public static class Look
    {
        public const int FromWallpaper = 0, FromWindows = 1;
        /// <summary>The first two have no colours of their own. The order is what the settings remember.</summary>
        public static readonly Theme[] Themes = {
            new Theme("Wallpaper", 0, 0, 0), new Theme("Windows accent", 0, 0, 0), new Theme("Violet", 262, 300, 1), new Theme("Ocean", 202, 232, 0.9),
            new Theme("Forest", 150, 110, 0.6), new Theme("Sunset", 18, -25, 0.95), new Theme("Rose", 338, 305, 0.85), new Theme("Graphite", 230, 230, 0.04) };
        public static int Theme = FromWallpaper;

        /// <summary>0 is dark, 1 is light, and everything between is a theme too, for the moment of changing.</summary>
        public static readonly Spring Light = new Spring(0);
        public static BitmapSource Wallpaper;
        static double hue = 252, sat = 1, deep = 0.52;
        /// <summary>1 for a black wallpaper, 0 for one that gives the glass enough colour by itself.</summary>
        static double gloom;
        static readonly Dictionary<uint, SolidColorBrush> brushes = new Dictionary<uint, SolidColorBrush>();

        public static readonly FontFamily Font = new FontFamily("Segoe UI Variable Display, Segoe UI");
        public static readonly FontFamily Small = new FontFamily("Segoe UI Variable Text, Segoe UI");
        public static readonly FontFamily Icons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        public static Color Mix(Color a, Color b, double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((byte)(a.A + (b.A - a.A) * t), (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }
        public static Color Fade(Color c, double a) { return Color.FromArgb((byte)(c.A * Math.Max(0, Math.Min(1, a))), c.R, c.G, c.B); }
        public static Brush Brush(Color c)
        {
            uint k = (uint)(c.A << 24 | c.R << 16 | c.G << 8 | c.B);
            SolidColorBrush b;
            if (brushes.TryGetValue(k, out b)) return b;
            if (brushes.Count > 2000) brushes.Clear();
            b = new SolidColorBrush(c); b.Freeze();
            return brushes[k] = b;
        }
        static Color By(Color dark, Color light) { return Mix(dark, light, Light.X); }
        static Color Argb(double a, byte r, byte g, byte b) { return Color.FromArgb((byte)(a * 255), r, g, b); }

        public static Color Ink { get { return By(Argb(1, 255, 255, 255), Argb(1, 24, 22, 32)); } }
        public static Color Soft { get { return By(Argb(0.62, 255, 255, 255), Argb(0.64, 24, 22, 32)); } }
        public static Color Tint { get { return By(Mix(Argb(0.66, 13, 12, 20), Argb(0.80, 27, 26, 38), gloom), Argb(0.66 + 0.27 * gloom, 246, 245, 250)); } }
        /// <summary>A little light of its own, where the wallpaper has none to give.</summary>
        public static Color Glow { get { return Fade(Accent, (0.05 + 0.15 * gloom) * (1 - 0.35 * Light.X)); } }
        public static Color Rim { get { return By(Argb(0.14, 255, 255, 255), Argb(0.75, 255, 255, 255)); } }
        public static Color Tile { get { return By(Argb(0.075, 255, 255, 255), Argb(0.50, 255, 255, 255)); } }
        public static Color TileOver { get { return By(Argb(0.15, 255, 255, 255), Argb(0.86, 255, 255, 255)); } }
        public static Color Well { get { return By(Argb(0.07, 255, 255, 255), Argb(0.07, 24, 22, 32)); } }
        public static Color Chosen { get { return By(Argb(0.20, 255, 255, 255), Argb(0.95, 255, 255, 255)); } }
        public static Color Accent { get { return By(Hsl(hue, sat, 0.74), Hsl(hue, sat * 0.75, deep)); } }
        public static Color OnAccent { get { return By(Argb(1, 18, 14, 34), Argb(1, 255, 255, 255)); } }
        public static Color AccentTile { get { return Fade(Accent, 0.24 - 0.08 * Light.X); } }
        public static Color AccentTileOver { get { return Fade(Accent, 0.38 - 0.10 * Light.X); } }

        /// <summary>Dark enough for white letters on it, which yellows and greens are not by themselves.</summary>
        static void Deepen()
        {
            for (deep = 0.52; deep > 0.2; deep -= 0.01)
            {
                Color c = Hsl(hue, sat * 0.75, deep);
                Func<byte, double> f = v => { double x = v / 255.0; return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); };
                if (1.05 / (0.2126 * f(c.R) + 0.7152 * f(c.G) + 0.0722 * f(c.B) + 0.05) >= 4.5) return;
            }
        }
        /// <summary>The accent colour of the Windows theme, or none if Windows does not say.</summary>
        static bool WindowsAccent(out double h, out double s)
        {
            h = s = 0;
            object v;
            try { v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\DWM", "AccentColor", null); }
            catch (Exception) { return false; }
            if (!(v is int)) return false;
            int c = (int)v;      // blue, green, red from the top down
            double r = (c & 255) / 255.0, g = (c >> 8 & 255) / 255.0, b = (c >> 16 & 255) / 255.0;
            double hi = Math.Max(r, Math.Max(g, b)), lo = Math.Min(r, Math.Min(g, b)), d = hi - lo;
            if (d < 0.02) return true;
            h = ((hi == r ? (g - b) / d : hi == g ? 2 + (b - r) / d : 4 + (r - g) / d) * 60 + 360) % 360;
            s = d / (1 - Math.Abs(hi + lo - 1));
            return true;
        }
        /// <summary>What a theme looks like, for the list to choose from.</summary>
        public static Color Sample(int i)
        {
            if (i >= 2) return Hsl(Themes[i].Hue, Themes[i].Sat, 0.62);
            double h, s;
            if (i == FromWindows && WindowsAccent(out h, out s)) return Hsl(h, s, 0.62);
            return Hsl(own, ownSat, 0.62);
        }
        static double own = 252, ownSat = 1;      // of the wallpaper, whatever is chosen

        static Color Hsl(double h, double s, double l)
        {
            double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2, r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; } else if (h < 120) { r = x; g = c; } else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; } else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
            return Color.FromRgb((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
        }

        public static bool WindowsIsLight()
        {
            try { return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0)) == 1; }
            catch (Exception) { return false; }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool SystemParametersInfo(int action, int n, StringBuilder s, int flags);

        public static void LoadWallpaper(string path = null)
        {
            const int W = 160, H = 90;
            var px = new byte[W * H * 4];
            bool found = false;
            try
            {
                if (path == null)
                {
                    var sb = new StringBuilder(520);
                    SystemParametersInfo(0x73, sb.Capacity, sb, 0);
                    path = sb.ToString();
                    if (!File.Exists(path)) path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper");
                }
                if (File.Exists(path))
                {
                    var img = new BitmapImage();
                    img.BeginInit(); img.CacheOption = BitmapCacheOption.OnLoad; img.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                    img.DecodePixelWidth = 320; img.UriSource = new Uri(path); img.EndInit();
                    // Cut to 16:9 the way Windows fills a screen, and make it small.
                    double k = Math.Max((double)W / img.PixelWidth, (double)H / img.PixelHeight);
                    var v = new DrawingVisual();
                    RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
                    using (var dc = v.RenderOpen())
                        dc.DrawImage(img, new Rect((W - img.PixelWidth * k) / 2, (H - img.PixelHeight * k) / 2, img.PixelWidth * k, img.PixelHeight * k));
                    var rt = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
                    rt.Render(v); rt.CopyPixels(px, W * 4, 0);
                    found = true;
                }
            }
            catch (Exception) { found = false; }   // an odd picture is no reason not to calculate
            if (!found) Paint(px, W, H);
            PickHue(px); own = hue; ownSat = sat;
            double ah, asat;
            if (Theme == FromWindows && WindowsAccent(out ah, out asat)) { hue = ah; sat = asat; }
            else if (Theme >= 2)
            {
                Theme t = Themes[Theme]; hue = t.Hue; sat = t.Sat;
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    int i = (y * W + x) * 4; double u = (double)x / W, v = (double)y / H;
                    Color c = Hsl((t.Hue + (t.Second - t.Hue) * (u + v) / 2 + 360) % 360, t.Sat * 0.75, 0.42 + 0.12 * Math.Sin(u * 5 + v * 3));
                    px[i] = c.B; px[i + 1] = c.G; px[i + 2] = c.R; px[i + 3] = 255;
                }
            }
            Deepen();
            for (int n = 0; n < 3; n++) { Blur(px, W, H, 6, 4, W * 4); Blur(px, H, W, 6, W * 4, 4); }
            for (int i = 0; i < px.Length; i += 4)
            {
                double grey = (px[i] + px[i + 1] + px[i + 2]) / 3.0;
                for (int c = 0; c < 3; c++) px[i + c] = (byte)Math.Max(0, Math.Min(255, grey + (px[i + c] - grey) * 1.35));
                px[i + 3] = 255;
            }
            double light = 0;
            for (int i = 0; i < px.Length; i += 4) light += (px[i] * 0.11 + px[i + 1] * 0.59 + px[i + 2] * 0.30) / 255;
            gloom = Math.Max(0, Math.Min(1, 1.15 - light / (W * H) * 4.5));
            Wallpaper = BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgr32, null, px, W * 4);
            Wallpaper.Freeze();
        }

        /// <summary>For a desktop without a picture.</summary>
        static void Paint(byte[] px, int W, int H)
        {
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = (y * W + x) * 4;
                double t = (double)x / W, u = (double)y / H;
                px[i] = (byte)(150 + 60 * u); px[i + 1] = (byte)(60 + 50 * t * u); px[i + 2] = (byte)(70 + 110 * t); px[i + 3] = 255;
            }
        }

        static void Blur(byte[] p, int len, int lines, int r, int step, int line)
        {
            var tmp = new byte[len];
            for (int l = 0; l < lines; l++) for (int c = 0; c < 3; c++)
            {
                int at = l * line + c, sum = 0;
                for (int i = -r; i <= r; i++) sum += p[at + Math.Max(0, Math.Min(len - 1, i)) * step];
                for (int i = 0; i < len; i++)
                {
                    tmp[i] = (byte)(sum / (2 * r + 1));
                    sum += p[at + Math.Min(len - 1, i + r + 1) * step] - p[at + Math.Max(0, i - r) * step];
                }
                for (int i = 0; i < len; i++) p[at + i * step] = tmp[i];
            }
        }

        /// <summary>The accent has the hue there is most of, counting vivid parts more. Grey wallpapers get violet.</summary>
        static void PickHue(byte[] p)
        {
            var bins = new double[36]; double total = 0;
            for (int i = 0; i < p.Length; i += 4)
            {
                double b = p[i] / 255.0, g = p[i + 1] / 255.0, r = p[i + 2] / 255.0;
                double hi = Math.Max(r, Math.Max(g, b)), lo = Math.Min(r, Math.Min(g, b)), c = hi - lo;
                if (c < 0.08) continue;
                double h = hi == r ? (g - b) / c : hi == g ? 2 + (b - r) / c : 4 + (r - g) / c;
                h = (h * 60 + 360) % 360;
                bins[(int)(h / 10) % 36] += c * c; total += c * c;
            }
            int best = 0; double most = -1;
            for (int i = 0; i < 36; i++)
            {
                double v = bins[(i + 35) % 36] * 0.5 + bins[i] + bins[(i + 1) % 36] * 0.5;
                if (v > most) { most = v; best = i; }
            }
            if (total / (p.Length / 4) < 0.004) { hue = 252; sat = 1; return; }
            hue = best * 10 + 5; sat = 0.92;
        }
    }
}

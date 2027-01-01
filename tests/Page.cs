// Takes the pictures and the animation of the GitHub page. Only in CalcmarDev.exe.
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Calcmar
{
    static class Page
    {
        static Shell w; static BitmapSource wall;

        public static void Plan(Shell shell, string dir)
        {
            w = shell; dir = Path.GetFullPath(dir); Directory.CreateDirectory(dir);
            w.Remember = false; w.Mode = 0; w.ShowActivated = false; w.ShowInTaskbar = false; w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = -6000;
            w.Calc.Format = w.Bits.Format = System.Globalization.CultureInfo.InvariantCulture.NumberFormat;
            Spring.Still = false; Clock.ByHand = true;
            Scene(false);
            w.Loaded += (a, b) => w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => { Film(Path.Combine(dir, "calcmar.gif")); Pictures(dir); w.Close(); }));
        }

        /// <summary>A wallpaper of soft lights, and the colours that go with it.</summary>
        static void Scene(bool light)
        {
            Color[] c = light ? new[] { C(232, 226, 250), C(178, 160, 255), C(255, 188, 214), C(160, 205, 255), C(255, 214, 180) } : new[] { C(24, 18, 52), C(98, 66, 232), C(206, 62, 134), C(36, 92, 214), C(244, 132, 78) };
            Rect[] at = { new Rect(-300, -350, 1200, 900), new Rect(850, -350, 1000, 900), new Rect(150, 450, 1100, 800), new Rect(1050, 400, 800, 750) };
            var v = new DrawingVisual();
            using (var dc = v.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(c[0]), null, new Rect(0, 0, 1600, 900));
                for (int i = 0; i < 4; i++) dc.DrawEllipse(new RadialGradientBrush(c[i + 1], Color.FromArgb(0, c[i + 1].R, c[i + 1].G, c[i + 1].B)), null, new Point(at[i].X + at[i].Width / 2, at[i].Y + at[i].Height / 2), at[i].Width / 2, at[i].Height / 2);
            }
            var b = new RenderTargetBitmap(1600, 900, 96, 96, PixelFormats.Pbgra32); b.Render(v);
            string file = Path.Combine(Path.GetTempPath(), "calcmar-wall.png");
            Png(b, file);
            Look.Theme = 0; Look.LoadWallpaper(file); wall = Look.Wallpaper; File.Delete(file);
            Look.Light.Set(light ? 1 : 0);
        }
        static Color C(byte r, byte g, byte b) { return Color.FromRgb(r, g, b); }
        static Glass Body { get { return (Glass)((Canvas)w.Content).Children[0]; } }
        static void Wait(double seconds) { for (double t = 0; t < seconds; t += 0.01) Clock.Pass(0.01); }
        static void Click(string name)
        {
            foreach (UIElement u in ((Canvas)((Canvas)w.Content).Children[1]).Children)
            { var k = u as Key; if (k != null && k.Place.Shown && System.Windows.Automation.AutomationProperties.GetName(k) == name) { k.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); return; } }
            throw new InvalidOperationException("no key " + name);
        }
        static void Press(string keys) { foreach (string k in keys.Split(' ')) w.Do(k); }

        /// <summary>The window in the middle of its wallpaper.</summary>
        static BitmapSource Take(double width, double height, double scale, double round)
        {
            var all = new Rect(0, 0, width, height);
            Rect s = Body.Shape; var move = new Vector((width - s.Width) / 2 - s.X, (height - s.Height) / 2 - s.Y);
            Body.Behind(new Rect(-move.X, -move.Y, width, height));
            Body.InvalidateVisual(); w.UpdateLayout();
            var v = new DrawingVisual();
            using (var dc = v.RenderOpen())
            {
                if (round > 0) dc.PushClip(new RectangleGeometry(all, round, round));
                var paper = new ImageBrush(wall) { Stretch = Stretch.UniformToFill }; RenderOptions.SetBitmapScalingMode(paper, BitmapScalingMode.HighQuality);
                dc.DrawRectangle(paper, null, all);
                var window = new Rect(0, 0, w.Width, w.Height);
                dc.DrawRectangle(new VisualBrush((Visual)w.Content) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = window, Stretch = Stretch.None }, null, Rect.Offset(window, move));
            }
            var b = new RenderTargetBitmap((int)Math.Round(width * scale), (int)Math.Round(height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            b.Render(v);
            return b;
        }
        static void Png(BitmapSource b, string file)
        {
            var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b));
            using (var f = File.Create(file)) e.Save(f);
        }

        static void Pictures(string dir)
        {
            foreach (bool light in new[] { false, true })
            {
                Scene(light); w.SetLog(false); w.SetThemes(false); w.SetMode(0); w.SetMode(1); w.Arrange(false);
                Action<string, double, double> pic = (name, x, y) => { foreach (UIElement u in ((Canvas)((Canvas)w.Content).Children[1]).Children) u.InvalidateVisual(); Wait(2.5); Png(Take(x, y, 1161 / x, 22 * x / 860), Path.Combine(dir, name + (light ? "-light" : "-dark") + ".png")); };
                w.Calc.History.Clear();
                Press("C 1 2 8 4 . 5 * 3 = C 2 0 0 + 1 0 % = C 2 ^ 1 0 ="); w.SetLog(true); Press("C sin 3 0 ) + sqrt 1 4 4 ) * pi");
                pic("hero", 1000, 660);
                w.SetLog(false); pic("science", 860, 640);
                w.SetMode(Shell.Basic); Press("C 1 2 8 4 . 5 * 3"); pic("basic", 860, 640);
                w.SetMode(Shell.Converter); w.SetFamily(0); Click("From Kilometre"); Press("C 4 2 . 1 9 5"); pic("convert", 860, 640);
                w.SetMode(Shell.Programmer); w.Bits.Base = 10; w.SetMode(Shell.Basic); w.SetMode(Shell.Programmer); Press("C 2 0 2 7"); pic("programmer", 860, 640);
                w.SetMode(Shell.Graph); if (!light) Press("C 2 * cos x"); pic("graph", 1090, 811);
                w.SetMode(Shell.Dates); Press("C 1 0 0"); pic("dates", 860, 640);
                w.SetMode(Shell.Basic); Press("C 7 2 5 . 6 0"); w.SetThemes(true); pic("themes", 860, 640);
            }
        }

        static void Film(string file)
        {
            const double Step = 0.04; var gif = new Gif(4);
            Action<double> roll = s => { for (double t = 0; t < s - 1e-6; t += Step) { for (int i = 0; i < 4; i++) Clock.Pass(Step / 4); gif.Add(Take(1080, 690, 0.74, 0)); } };
            Action<string> type = s => { foreach (string k in s.Split(' ')) { w.Use(k); roll(0.16); } };
            roll(1.0);
            type("1 2 8 4 . 5 * 3"); roll(0.5); type("="); roll(1.2);
            w.SetMode(Shell.Science); roll(0.9); type("C sin 3 0 ) + sqrt 1 4 4"); roll(0.4); type("="); w.SetLog(true); roll(1.3);
            w.SetLog(false); w.SetMode(Shell.Graph); roll(0.7); type("x sq / 4 - 2 = sin x ) ="); roll(1.3);
            w.SetMode(Shell.Converter); roll(0.7); Press("C"); Click("From Kilometre"); roll(0.3); type("4 2 . 1 9 5"); w.SetLight(true); roll(1.5);
            w.SetMode(Shell.Basic); roll(0.5); w.Use("C"); w.SetLight(false); roll(1.0);
            gif.Save(file);
        }
    }

    /// <summary>One palette for all frames, and only what changed in each.</summary>
    class Gif
    {
        readonly int delay; int w, h;
        readonly List<byte[]> frames = new List<byte[]>();
        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        public Gif(int hundredths) { delay = hundredths; }

        public void Add(BitmapSource b)
        {
            w = b.PixelWidth; h = b.PixelHeight;
            var p = new byte[w * h * 4]; b.CopyPixels(p, w * 4, 0);
            var rgb = new byte[w * h * 3];
            for (int i = 0, j = 0; i < p.Length; i += 4) { rgb[j++] = p[i + 2]; rgb[j++] = p[i + 1]; rgb[j++] = p[i]; }
            frames.Add(rgb);
        }

        static int[][] Palette(List<byte[]> frames, int colours)
        {
            var count = new double[32768];
            for (int f = 0; f < frames.Count; f += 4) { byte[] p = frames[f]; for (int i = 0; i < p.Length; i += 9) count[p[i] >> 3 << 10 | p[i + 1] >> 3 << 5 | p[i + 2] >> 3]++; }
            var boxes = new List<List<int>> { new List<int>() };
            for (int i = 0; i < 32768; i++) if (count[i] > 0) { boxes[0].Add(i); count[i] = Math.Sqrt(count[i]); }      // small bright things count as well
            Func<int, int, int> part = (c, k) => c >> (10 - 5 * k) & 31;
            while (boxes.Count < colours)
            {
                int best = -1, axis = 0; double most = 0;
                for (int b = 0; b < boxes.Count; b++)
                {
                    double sum = 0; foreach (int c in boxes[b]) sum += count[c];
                    for (int k = 0; k < 3; k++)
                    {
                        int lo = 31, hi = 0; foreach (int c in boxes[b]) { lo = Math.Min(lo, part(c, k)); hi = Math.Max(hi, part(c, k)); }
                        double v = (hi - lo) * Math.Sqrt(sum);
                        if (hi > lo && v > most) { most = v; best = b; axis = k; }
                    }
                }
                if (best < 0) break;
                var box = boxes[best]; int a = axis; box.Sort((x, y) => part(x, a).CompareTo(part(y, a)));
                double half = 0, run = 0; foreach (int c in box) half += count[c]; half /= 2;
                int cut = 0; while (cut < box.Count - 1 && run < half) run += count[box[cut++]];
                cut = Math.Max(1, cut);
                boxes.Add(box.GetRange(cut, box.Count - cut)); box.RemoveRange(cut, box.Count - cut);
            }
            return boxes.ConvertAll(b =>
            {
                double n = 0, r = 0, g = 0, l = 0;
                foreach (int c in b) { n += count[c]; r += count[c] * part(c, 0); g += count[c] * part(c, 1); l += count[c] * part(c, 2); }
                return new[] { (int)(r / n * 8.226), (int)(g / n * 8.226), (int)(l / n * 8.226) };
            }).ToArray();
        }

        public void Save(string file)
        {
            int[][] pal = Palette(frames, 255);
            var near = new int[262144]; for (int i = 0; i < near.Length; i++) near[i] = -1;
            using (var f = new BinaryWriter(File.Create(file)))
            {
                f.Write(System.Text.Encoding.ASCII.GetBytes("GIF89a")); f.Write((ushort)w); f.Write((ushort)h); f.Write((byte)0xF7); f.Write((ushort)0);
                for (int i = 0; i < 256; i++) for (int k = 0; k < 3; k++) f.Write((byte)(i < pal.Length ? Math.Min(255, pal[i][k]) : 0));
                f.Write(new byte[] { 0x21, 0xFF, 11 }); f.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0")); f.Write(new byte[] { 3, 1, 0, 0, 0 });
                byte[] before = null;
                foreach (byte[] p in frames)
                {
                    var now = new byte[w * h];
                    for (int y = 0, i = 0; y < h; y++) for (int x = 0; x < w; x++, i++)
                    {
                        int d = Bayer[(y & 3) * 4 + (x & 3)] - 8, q = 0;
                        for (int k = 0; k < 3; k++) q = q << 6 | Math.Max(0, Math.Min(255, p[i * 3 + k] + d * 3 / 4)) >> 2;
                        if (near[q] < 0)
                        {
                            int r = (q >> 12 & 63) * 4 + 2, g = (q >> 6 & 63) * 4 + 2, b = (q & 63) * 4 + 2, least = int.MaxValue;
                            for (int c = 0; c < pal.Length; c++) { int e = 3 * (r - pal[c][0]) * (r - pal[c][0]) + 6 * (g - pal[c][1]) * (g - pal[c][1]) + 2 * (b - pal[c][2]) * (b - pal[c][2]); if (e < least) { least = e; near[q] = c; } }
                        }
                        now[i] = (byte)near[q];
                    }
                    int x0 = w, y0 = h, x1 = -1, y1 = -1;
                    for (int y = 0, i = 0; y < h; y++) for (int x = 0; x < w; x++, i++) if (before == null || now[i] != before[i]) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = y; }
                    if (x1 < 0) x0 = y0 = x1 = y1 = 0;
                    int cw = x1 - x0 + 1, ch = y1 - y0 + 1; var cut = new byte[cw * ch];
                    for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) { int i = (y + y0) * w + x + x0; cut[y * cw + x] = before != null && now[i] == before[i] ? (byte)255 : now[i]; }
                    f.Write(new byte[] { 0x21, 0xF9, 4, 5 }); f.Write((ushort)delay); f.Write((byte)255); f.Write((byte)0);
                    f.Write((byte)0x2C); f.Write((ushort)x0); f.Write((ushort)y0); f.Write((ushort)cw); f.Write((ushort)ch); f.Write((byte)0);
                    Lzw(f, cut);
                    before = now;
                }
                f.Write((byte)0x3B);
            }
        }
        static void Lzw(BinaryWriter f, byte[] p)
        {
            f.Write((byte)8);
            var block = new List<byte>(); int bits = 0, have = 0, size = 9, next = 258;
            var seen = new Dictionary<int, int>();
            Action<int> put = c =>
            {
                bits |= c << have; have += size;
                while (have >= 8) { block.Add((byte)bits); bits >>= 8; have -= 8; if (block.Count == 255) { f.Write((byte)255); f.Write(block.ToArray()); block.Clear(); } }
            };
            put(256);
            int now = p[0];
            for (int i = 1; i < p.Length; i++)
            {
                int k = now << 8 | p[i], c;
                if (seen.TryGetValue(k, out c)) { now = c; continue; }
                put(now);
                if (next == 4096) { put(256); seen.Clear(); next = 258; size = 9; }
                else { seen[k] = next++; if (next > 1 << size && size < 12) size++; }
                now = p[i];
            }
            put(now); put(257);
            if (have > 0) block.Add((byte)bits);
            if (block.Count > 0) { f.Write((byte)block.Count); f.Write(block.ToArray()); }
            f.Write((byte)0);
        }
    }
}

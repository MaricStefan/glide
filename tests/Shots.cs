// Lets the program use itself and take pictures while it moves. Only in GlideDev.exe.
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Glide
{
    static class Shots
    {
        public static void Plan(Shell w, string dir)
        {
            Directory.CreateDirectory(dir);
            w.Remember = false; w.Mode = 0; w.ShowActivated = false; Look.Light.Set(0);
            Action<string> pic = n => Save(w, Path.Combine(dir, n + ".png"));
            Action<string> press = s => { foreach (string k in s.Split(' ')) w.Do(k); };
            var steps = new object[] {
                80, (Action)(() => pic("01-open-a")), 90, (Action)(() => pic("02-open-b")), 1200,
                (Action)(() => press("1 2 8 4 . 5 * 3")), 60, (Action)(() => pic("03-typing")), 900, (Action)(() => pic("04-typed")),
                (Action)(() => press("=")), 70, (Action)(() => pic("05-equals")), 900, (Action)(() => pic("06-result")),
                (Action)(() => w.SetMode(1)), 110, (Action)(() => pic("07-growing")), 1200,
                (Action)(() => press("sin 3 0 ) + sqrt 2 ^ 5 * pi / ( 4 - 1")), 1200, (Action)(() => pic("08-science")),
                (Action)(() => { press("="); w.SetLog(true); }), 1500, (Action)(() => pic("09-log")),
                (Action)(() => { w.SetMode(2); press("C 4 2 . 1 9 5"); }), 1500, (Action)(() => pic("10-convert")),
                (Action)(() => w.SetFamily(2)), 1200, (Action)(() => w.SetLight(true)), 1500, (Action)(() => pic("11-light")),
                (Action)(() => { w.SetLog(false); w.SetMode(0); press("C 7 / 0 ="); }), 1500, (Action)(() => pic("12-light-basic")),
                (Action)(() => w.Close()) };
            int i = 0;
            var t = new DispatcherTimer(DispatcherPriority.Background);
            t.Tick += (a, b) =>
            {
                t.Stop();
                while (i < steps.Length)
                {
                    object s = steps[i++];
                    if (s is int) { t.Interval = TimeSpan.FromMilliseconds((int)s); t.Start(); return; }
                    ((Action)s)();
                }
            };
            w.Loaded += (a, b) => t.Start();
        }
        /// <summary>Opens and closes panels without taking pictures, and writes down how long the frames took.</summary>
        public static void Time(Shell w, string file)
        {
            w.Remember = false; w.Mode = 0; int n = 0;
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            t.Tick += (a, b) =>
            {
                if (n == 1) Clock.Frames.Clear();
                if (n == 11)
                {
                    var f = Clock.Frames; f.Sort();
                    File.WriteAllText(file, f.Count + " frames, median " + f[f.Count / 2].ToString("0.0") + " ms, 95% " + f[f.Count * 95 / 100].ToString("0.0") + " ms, worst " + f[f.Count - 1].ToString("0.0") + " ms, render tier " + (RenderCapability.Tier >> 16));
                    t.Stop(); w.Close(); return;
                }
                if (n % 2 == 0) w.SetLog(!w.LogOpen); else w.SetMode((w.Mode + 1) % 3);
                n++;
            };
            w.Loaded += (a, b) => t.Start();
        }
        static void Save(Shell w, string file)
        {
            var v = new DrawingVisual();
            using (var dc = v.RenderOpen())
            {
                var all = new Rect(0, 0, w.Width, w.Height);
                dc.DrawRectangle(new ImageBrush(Look.Wallpaper) { Stretch = Stretch.UniformToFill }, null, all);
                dc.DrawRectangle(new VisualBrush((Visual)w.Content) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = all, Stretch = Stretch.None }, null, all);
            }
            var b = new RenderTargetBitmap((int)(w.Width * 1.5), (int)(w.Height * 1.5), 144, 144, PixelFormats.Pbgra32);
            b.Render(v);
            var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b));
            using (var f = File.Create(file)) e.Save(f);
        }
    }
}

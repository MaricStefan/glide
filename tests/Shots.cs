// Lets the program use itself and take pictures while it moves. Only in CalcmarDev.exe.
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Calcmar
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
                (Action)(() => { press("C 1 2 . 5"); w.SetMode(Shell.Programmer); press("2 5 5 AND 6 0 + 1 3"); }), 1500, (Action)(() => pic("13-programmer-light")),
                (Action)(() => { w.SetLight(false); w.Bits.Base = 16; w.SetMode(0); w.SetMode(Shell.Programmer); press("="); }), 1500, (Action)(() => pic("14-programmer-dark")),
                (Action)(() => { w.SetMode(Shell.Graph); press("x sq / 4 - 2 = tan x ="); press("3 * sin x"); }), 1500, (Action)(() => pic("15-graph")),
                (Action)(() => { w.SetLight(true); press("= sqrt x ="); }), 1500, (Action)(() => pic("16-graph-light")),
                (Action)(() => { w.SetMode(Shell.Dates); press("4 5"); }), 1500, (Action)(() => pic("17-dates")),
                (Action)(() => { w.SetLight(false); w.SetMode(2); w.SetFamily(12); press("C 1 0 0"); }), 6000, (Action)(() => pic("18-currency")),
                (Action)(() => w.SetFamily(8)), 1200, (Action)(() => pic("19-energy")),
                (Action)(() => { w.SetMode(0); w.SetMode(1); press("C 2 ^ 0 . 5"); w.SetLog(true); }), 1500, (Action)(() => pic("20-science")),
                (Action)(() => { w.SetThemes(true); w.SetTheme(3); }), 1500, (Action)(() => pic("21-ocean")), (Action)(() => w.SetTheme(4)), 900, (Action)(() => pic("22-forest")),
                (Action)(() => w.SetTheme(5)), 900, (Action)(() => pic("23-sunset")), (Action)(() => w.SetTheme(7)), 900, (Action)(() => pic("24-graphite")),
                (Action)(() => w.SetTheme(1)), 900, (Action)(() => pic("25-windows")), (Action)(() => { w.SetTheme(4); w.SetLight(true); }), 1500, (Action)(() => pic("26-forest-light")),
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
                if (n % 2 == 0) w.SetLog(!w.LogOpen); else w.SetMode((w.Mode + 1) % 6);
                n++;
            };
            w.Loaded += (a, b) => t.Start();
        }
        /// <summary>Looks for an update on another server, takes a picture of the button, and presses it.</summary>
        public static void Update(Shell w, string server)
        {
            w.Remember = false; w.Mode = 0; Updates.Api = server + "/latest.json"; Updates.Files = server + "/";
            string at = AppDomain.CurrentDomain.BaseDirectory;
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) }; int n = 0;
            t.Tick += (a, b) =>
            {
                if (n++ == 0) { w.SetThemes(true); w.LookForUpdate(); return; }
                Save(w, Path.Combine(at, "update-" + n + ".png"));
                if (n == 2) foreach (UIElement u in ((System.Windows.Controls.Canvas)((System.Windows.Controls.Canvas)w.Content).Children[1]).Children)
                    if (u is Key && ((Key)u).Kind == Kind.Notice && ((Key)u).Place.Shown) u.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                if (n == 4) w.Close();
            };
            w.Loaded += (a, b) => t.Start();
        }
        /// <summary>Uses the window through the events a mouse and a keyboard cause, and writes down what is not as it should be.</summary>
        public static void Check(Shell w, string file)
        {
            w.Remember = false; w.Mode = 0;
            var bad = new System.Collections.Generic.List<string>(); int all = 0;
            Func<System.Collections.Generic.IEnumerable<UIElement>> parts = () => System.Linq.Enumerable.Cast<UIElement>(((System.Windows.Controls.Canvas)((System.Windows.Controls.Canvas)w.Content).Children[1]).Children);
            Func<string, Key> key = n => { foreach (UIElement u in parts()) { var k = u as Key; if (k != null && k.Place.Shown && System.Windows.Automation.AutomationProperties.GetName(k) == n) return k; } bad.Add("no key " + n); return new Key(Kind.Tool, "", ""); };
            Action<string> click = n => { Key k = key(n); if (k.Off) bad.Add(n + " is off"); k.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent)); };
            Action<string> type = s => w.Typed(w, new System.Windows.Input.TextCompositionEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, new System.Windows.Input.TextComposition(System.Windows.Input.InputManager.Current, w, s)) { RoutedEvent = UIElement.TextInputEvent });
            Func<int, string> line = n => { foreach (UIElement u in parts()) { var l = u as Line; if (l != null && n-- == 0) return l.Text; } return null; };
            Action<string, string, string> eq = (what, got, want) => { all++; if (got != want) bad.Add(what + ": got '" + got + "', want '" + want + "'"); };
            w.Calc.Format = w.Bits.Format = System.Globalization.CultureInfo.InvariantCulture.NumberFormat;
            w.Loaded += (a, b) => w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
            {
                try
                {
                    type("12+3="); eq("typed sum", line(1), "15"); click("Store in memory"); type("5"); click("Add to memory"); click("Clear"); click("Recall memory"); eq("memory", line(1), "20");
                    w.SetMode(Shell.Programmer); click("Recall memory"); eq("memory as bits", line(1), "20"); click("Clear");
                    click("HEX 0"); type("ff&3c="); eq("typed hex", line(1), "3C"); click("OCT 74"); eq("off in octal", key("8").Off + " " + key("7").Off, "True False");
                    click("Second functions"); eq("2nd", key("NAND").Label, "NAND"); click("NAND"); type("7="); eq("nand", line(1), "1 777 777 777 777 777 777 773"); eq("2nd goes back", key("AND").Label, "AND");
                    click("Word size, 64 bit"); eq("32 bit", line(1), "37 777 777 773");
                    w.SetMode(Shell.Graph); type("x^2="); type("s"); type("x="); click("Change x^2"); eq("function taken back", line(1), "x^2"); type("+1="); key("Change sin(x)"); key("Change x^2+1"); click("Remove sin(x)");
                    Plot plot = null; foreach (UIElement u in parts()) if (u is Plot) plot = (Plot)u;
                    eq("curves", plot.Curves.Count.ToString(), "1"); eq("curve", plot.Curves[0].F(3).ToString(), "10");
                    plot.RaiseEvent(new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, 1200) { RoutedEvent = UIElement.MouseWheelEvent }); plot.Home();
                    w.SetMode(Shell.Science); click("Hyperbolic functions"); click("sinh"); type("0="); eq("sinh", line(1), "0"); click("Second functions"); click("sinh⁻¹"); type("0="); eq("asinh", line(1), "0"); click("Hyperbolic functions"); key("sin");
                    w.SetMode(Shell.Dates); type("30"); string to = DateTime.Today.AddDays(30).ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture); key("To " + to);
                    click("From " + DateTime.Today.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture)); click("Next month"); click("Month before"); click("Today"); eq("days between", line(1), "30"); type("9999999999"); eq("too far", line(2), "Too far away");
                    w.SetMode(Shell.Converter); click("Pressure"); click("Clear"); type("1"); eq("bar", line(2), "= 14.50377377 psi"); click("Swap units"); eq("swapped", line(0), "psi → bar");
                    w.SetMode(Shell.Basic); click("Settings"); click("Check for updates, on"); click("Check for updates, off"); key("Check for updates, on"); click("Sunset"); eq("theme", Look.Theme.ToString(), "5"); click("Light"); eq("light", Look.Light.Target.ToString(), "1"); click("Light or dark as Windows"); eq("as Windows", Look.Light.Target.ToString(), Look.WindowsIsLight() ? "1" : "0"); click("Windows accent"); click("Wallpaper"); click("History"); eq("one panel at a time", w.ThemesOpen + " " + w.LogOpen, "False True");
                    eq("sums are still there", line(1).Length > 0 ? "yes" : "no", "yes");
                }
                catch (Exception e) { bad.Add(e.ToString()); }
                File.WriteAllText(file, bad.Count == 0 ? all + " checks passed" : string.Join("\n", bad.ToArray()));
                w.Close();
            }));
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

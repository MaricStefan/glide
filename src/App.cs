using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

[assembly: AssemblyTitle("Glide")]
[assembly: AssemblyProduct("Glide")]
[assembly: AssemblyDescription("A calculator made of glass")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace Glide
{
    public class Shell : Window, IMoves
    {
        // Everything is laid out around the pad, which never moves: panels grow out of its left and right side.
        const double Margin0 = 40, Side = 236, Log = 236, PadW = 360, PadH = 552, Gap = 8, In = 16;
        const double PadX = Margin0 + Side, PadY = Margin0;

        public readonly Calc Calc = new Calc();
        public int Mode; public bool LogOpen;
        readonly Canvas root = new Canvas(), body = new Canvas(), log = new Canvas();
        readonly Glass glass = new Glass();
        readonly RectangleGeometry clip = new RectangleGeometry();
        readonly ScaleTransform zoom = new ScaleTransform(1, 1);
        readonly Spring left = new Spring(PadX), right = new Spring(PadX + PadW), born = new Spring(0.86), seen = new Spring(0), nudge = new Spring(0), scroll = new Spring(0);
        bool nudging, leaving;

        readonly List<Key> pad = new List<Key>(), science = new List<Key>(), tabs = new List<Key>(), families = new List<Key>(), fromUnits = new List<Key>(), toUnits = new List<Key>(), entries = new List<Key>();
        readonly Dictionary<string, Key> byCmd = new Dictionary<string, Key>();
        readonly Pill tabWell, tabPill, familyPill, fromPill, toPill;
        readonly Key swap, title, logTitle, logClear, logEmpty, logKey, themeKey, pinKey, minKey, closeKey, angle, second;
        readonly Line above, main, below;
        readonly Family[] all = Family.All(); int family; bool inverse, copied;
        int? themeChoice;      // null follows Windows
        static readonly string[,] Seconds = { { "sin", "sin⁻¹", "asin" }, { "cos", "cos⁻¹", "acos" }, { "tan", "tan⁻¹", "atan" }, { "ln", "eˣ", "exp" }, { "log", "10ˣ", "ten" }, { "sqrt", "∛", "cbrt" }, { "sq", "x³", "cube" }, { "!", "|x|", "abs" }, { "^", "mod", "mod" } };

        public Shell()
        {
            Title = "Glide"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.CanMinimize;
            Width = Margin0 * 2 + Side + PadW + Log; Height = Margin0 * 2 + PadH;
            UseLayoutRounding = false; Focusable = true; FocusVisualStyle = null;
            Spring.Still = !SystemParameters.ClientAreaAnimation;

            root.Children.Add(glass); root.Children.Add(body);
            body.Clip = clip;
            root.RenderTransform = zoom; zoom.CenterX = PadX + PadW / 2; zoom.CenterY = PadY + PadH / 2;
            Content = root;

            tabWell = AddPill(() => Look.Well); tabPill = AddPill(() => Look.Chosen); tabPill.Round = 10;
            familyPill = AddPill(() => Look.Accent); fromPill = AddPill(() => Look.Accent); toPill = AddPill(() => Look.Accent);
            familyPill.Round = fromPill.Round = toPill.Round = 13;

            string[] modes = { "Basic", "Science", "Convert" };
            for (int i = 0; i < 3; i++) { int n = i; tabs.Add(Add(Kind.Tab, modes[i], modes[i], null, () => SetMode(n))); tabs[i].ToolTip = "Ctrl+" + (i + 1); }
            title = Add(Kind.Label, "", "", null, null);

            above = AddLine(new Line(FontWeights.Normal, 16, 10, () => Look.Soft) { Top = PadY + 66 });
            main = AddLine(new Line(FontWeights.SemiBold, 50, 22, () => Look.Ink) { Top = PadY + 86 });
            below = AddLine(new Line(FontWeights.SemiBold, 20, 11, () => Calc.Error != null ? Look.Mix(Color.FromRgb(255, 138, 128), Color.FromRgb(196, 43, 28), Look.Light.X) : Look.Accent) { Top = PadY + 154 });

            char point = Calc.Format.NumberDecimalSeparator[0];
            object[,] p = {
                { Kind.Tool, "C", "Clear", "C" }, { Kind.Tool, "\uE750", "Backspace", "back" }, { Kind.Tool, "%", "Percent", "%" }, { Kind.Operator, "÷", "Divide", "/" },
                { Kind.Digit, "7", "7", "7" }, { Kind.Digit, "8", "8", "8" }, { Kind.Digit, "9", "9", "9" }, { Kind.Operator, "×", "Multiply", "*" },
                { Kind.Digit, "4", "4", "4" }, { Kind.Digit, "5", "5", "5" }, { Kind.Digit, "6", "6", "6" }, { Kind.Operator, "−", "Subtract", "-" },
                { Kind.Digit, "1", "1", "1" }, { Kind.Digit, "2", "2", "2" }, { Kind.Digit, "3", "3", "3" }, { Kind.Operator, "+", "Add", "+" },
                { Kind.Digit, "±", "Change sign", "neg" }, { Kind.Digit, "0", "0", "0" }, { Kind.Digit, point.ToString(), "Decimal separator", "." }, { Kind.Main, "=", "Equals", "=" } };
            for (int i = 0; i < 20; i++) pad.Add(Add((Kind)p[i, 0], (string)p[i, 1], (string)p[i, 2], (string)p[i, 3]));

            second = Add(Kind.Tool, "2nd", "Second functions", null, () => SetInverse(!inverse));
            angle = Add(Kind.Tool, "DEG", "Degrees or radians", null, () => { Calc.Degrees = !Calc.Degrees; angle.Label = Calc.Degrees ? "DEG" : "RAD"; AutomationProperties.SetName(angle, Calc.Degrees ? "Degrees" : "Radians"); Refresh(); });
            science.Add(second); science.Add(angle);
            string[,] s = { { "n!", "Factorial", "!" }, { "sin", "Sine", "sin" }, { "cos", "Cosine", "cos" }, { "tan", "Tangent", "tan" }, { "ln", "Natural logarithm", "ln" }, { "log", "Logarithm", "log" }, { "√", "Square root", "sqrt" },
                { "xʸ", "Power", "^" }, { "(", "Open bracket", "(" }, { ")", "Close bracket", ")" }, { "π", "Pi", "pi" }, { "e", "Euler’s number", "e" }, { "x²", "Square", "sq" } };
            for (int i = 0; i < 13; i++) science.Add(Add(Kind.Tool, s[i, 0], s[i, 1], s[i, 2]));

            for (int i = 0; i < all.Length; i++) { int n = i; families.Add(Add(Kind.Choice, all[i].Name, all[i].Name, null, () => SetFamily(n))); }
            for (int i = 0; i < 7; i++)
            {
                int n = i;
                fromUnits.Add(Add(Kind.Choice, "", "", null, () => Pick(n, true))); toUnits.Add(Add(Kind.Choice, "", "", null, () => Pick(n, false)));
            }
            swap = Add(Kind.Icon, "\uE8AB", "Swap units", null, Swap);

            logKey = Add(Kind.Icon, "\uE81C", "History", null, () => SetLog(!LogOpen)); logKey.ToolTip = "History (Ctrl+H)";
            themeKey = Add(Kind.Icon, "\uE793", "Light or dark", null, () => { themeChoice = Look.Light.Target > 0.5 ? 0 : 1; SetLight(themeChoice == 1); }); themeKey.ToolTip = "Light or dark (Ctrl+L)";
            pinKey = Add(Kind.Icon, "\uE718", "Keep on top", null, () => { Topmost = !Topmost; pinKey.On = Topmost; }); pinKey.ToolTip = "Keep on top (Ctrl+T)";
            minKey = Add(Kind.Icon, "\uE921", "Minimise", null, () => WindowState = WindowState.Minimized);
            closeKey = Add(Kind.Icon, "\uE8BB", "Close", null, Leave);

            logTitle = Add(Kind.Label, "History", "History", null, null);
            logEmpty = Add(Kind.Label, "Nothing here yet", "Nothing here yet", null, null);
            logClear = Add(Kind.Icon, "\uE74D", "Clear history", null, () => { Calc.History.Clear(); foreach (Key k in entries) k.Hide(); FillLog(); }); logClear.ToolTip = "Clear history";
            log.Width = Log; log.Height = PadH - 62; log.ClipToBounds = true;
            Canvas.SetLeft(log, PadX + PadW - 8); Canvas.SetTop(log, PadY + 56);
            body.Children.Add(log);

            LoadSettings();
            Look.LoadWallpaper();
            Look.Light.Set((themeChoice ?? (Look.WindowsIsLight() ? 1 : 0)));
            SystemEvents.UserPreferenceChanged += Preferences;
            Closing += (a, b) => SaveSettings();   // later the window no longer knows where it was
            Closed += (a, b) => SystemEvents.UserPreferenceChanged -= Preferences;
            LocationChanged += (a, b) => Behind();
            Loaded += (a, b) => { Behind(); Appear(); };
            MouseLeftButtonDown += Drag;
            PreviewKeyDown += Keys; TextInput += Typed;
            PreviewMouseWheel += (a, b) => { if (LogOpen && b.GetPosition(this).X > PadX + PadW - 8) { ScrollTo(scroll.Target - b.Delta * 0.6); b.Handled = true; } };
        }

        Pill AddPill(Func<Color> f) { var x = new Pill(f); body.Children.Add(x); return x; }
        Line AddLine(Line l) { l.Resize(PadX + PadW - 22, PadW - 44, true); body.Children.Add(l); AutomationProperties.SetLiveSetting(l, l.Top == PadY + 86 ? AutomationLiveSetting.Polite : AutomationLiveSetting.Off); return l; }
        Key Add(Kind kind, string text, string name, string cmd, Action act = null)
        {
            var k = new Key(kind, text, name, cmd);
            if (cmd != null) { byCmd[cmd] = k; k.Click += (a, b) => Do(k.Cmd); }
            else if (act != null) k.Click += (a, b) => act();
            body.Children.Add(k);
            return k;
        }

        // ---- What happens ----

        public void Do(string cmd)
        {
            copied = false;
            string was = main.Text, preview = below.Text;
            bool ok = Calc.Press(cmd);
            if (Calc.Error != null) { below.Set(Calc.Error); main.Shake(); return; }
            if (!ok) { if (cmd != "back" && cmd != "=") main.Shake(); return; }
            if (cmd == "=")
            {
                // The sum flies up out of the way, and the result into its place.
                above.Fly(Calc.Above, main);
                if (Mode != 2 && preview.Length > 0) { main.Fly(Calc.Text, below); below.Set(""); } else main.Set(Calc.Text);
                FillLog();
            }
            if (inverse && Mode == 1 && Array.Exists(new[] { "asin", "acos", "atan", "exp", "ten", "cbrt", "cube", "abs", "mod" }, c => c == cmd)) SetInverse(false);
            Refresh();
        }

        void Refresh()
        {
            main.Set(Calc.Text);
            if (Calc.Above.Length > 0) above.Set(Calc.Above);
            else above.Set(Mode == 2 ? U(true).Sign + " → " + U(false).Sign : "");
            string s;
            if (copied) s = "Copied";
            else if (Calc.Error != null) s = Calc.Error;
            else if (Mode == 2)
            {
                Num? v = Calc.Current;
                try { s = v.HasValue ? "= " + Calc.Show(Unit.Convert(v.Value, U(true), U(false)), 10) + " " + U(false).Sign : ""; }
                catch (CalcError e) { s = e.Message; }
            }
            else s = Calc.Preview;
            below.Set(s);
        }
        Unit U(bool from) { Family f = all[family]; return f.Units[from ? f.From : f.To]; }

        public void SetMode(int m)
        {
            if (m == Mode && tabs[0].Place.Shown) return;
            Mode = m; copied = false;
            Arrange(false); Refresh();
        }
        public void SetLog(bool open) { if (LogOpen == open) return; LogOpen = open; logKey.On = open; Arrange(false); FillLog(); }
        void SetInverse(bool on)
        {
            inverse = on; second.On = on;
            foreach (Key k in science)
                for (int i = 0; i < Seconds.GetLength(0); i++)
                    if (k.Cmd != null && (k.Cmd == Seconds[i, 0] || k.Cmd == Seconds[i, 2]))
                    {
                        string first = new[] { "sin", "cos", "tan", "ln", "log", "√", "x²", "n!", "xʸ" }[i];
                        string cmd = Seconds[i, on ? 2 : 0], text = on ? Seconds[i, 1] : first;
                        if (k.Cmd != cmd) { k.Cmd = cmd; k.Label = text; AutomationProperties.SetName(k, text); k.Flash(); }
                        break;
                    }
        }
        public void SetFamily(int n) { family = n; Arrange(false); Refresh(); }
        void Pick(int n, bool from)
        {
            Family f = all[family];
            // Choosing what the other side has means the two change places.
            if (from) { if (n == f.To) f.To = f.From; f.From = n; } else { if (n == f.From) f.From = f.To; f.To = n; }
            Arrange(false); Refresh();
        }
        void Swap() { Family f = all[family]; int t = f.From; f.From = f.To; f.To = t; Arrange(false); Refresh(); }

        public void SetLight(bool on) { Look.Light.Go(on ? 1 : 0, new Feel(11, 1)); Clock.Wake(this); if (Spring.Still) Repaint(); }
        void Preferences(object s, UserPreferenceChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                Spring.Still = !SystemParameters.ClientAreaAnimation;
                if (themeChoice == null) SetLight(Look.WindowsIsLight());
                if (e.Category == UserPreferenceCategory.Desktop || e.Category == UserPreferenceCategory.General) { Look.LoadWallpaper(); Behind(); Repaint(); }
            }));
        }

        void CopyResult()
        {
            Num? v = Calc.Current;
            if (!v.HasValue) return;
            string s = Calc.Show(v.Value);
            if (Mode == 2) try { s = Calc.Show(Unit.Convert(v.Value, U(true), U(false)), 10); } catch (CalcError) { return; }
            // Without grouping, so that other programs read it as a number.
            string g = Calc.Format.NumberGroupSeparator;
            if (g.Length > 0) s = s.Replace(g, "");
            try { Clipboard.SetDataObject(s.Replace("−", "-"), true); }
            catch (ExternalException) { return; }      // another program is holding it
            copied = true; Refresh(); main.Pulse();
        }
        void PasteNumber()
        {
            string s = null;
            try { if (Clipboard.ContainsText()) s = Clipboard.GetText(); } catch (ExternalException) { }
            copied = false;
            if (Calc.Paste(s)) Refresh(); else main.Shake();
        }

        // ---- Where things are ----

        static Rect Cell(double x, double y, double w, double h, int cols, int rows, int i, double gap)
        {
            double cw = (w - gap * (cols - 1)) / cols, ch = (h - gap * (rows - 1)) / rows;
            return new Rect(x + i % cols * (cw + gap), y + i / cols * (ch + gap), cw, ch);
        }
        const double KeysY = PadY + 194, KeysH = PadH - 194 - In;

        public void Arrange(bool first)
        {
            double sx = PadX - Side + In, sw = Side - Gap, l = PadX - (Mode > 0 ? Side : 0), r = PadX + PadW + (LogOpen ? Log : 0);
            Feel f = Feel.Panel;
            left.Go(l, l < left.Target ? f : Feel.Retreat); right.Go(r, r > right.Target ? f : Feel.Retreat);
            KeepOnScreen(l, r);

            tabWell.Put(new Rect(PadX + In, PadY + 14, 186, 32));
            for (int i = 0; i < 3; i++) { tabs[i].Put(new Rect(PadX + In + 3 + i * 60, PadY + 17, 60, 26)); tabs[i].On = i == Mode; }
            tabPill.Put(new Rect(PadX + In + 3 + Mode * 60, PadY + 17, 60, 26));

            double ix = PadX + In + 192;
            logKey.Put(new Rect(ix, PadY + 16, 28, 28)); themeKey.Put(new Rect(ix + 28, PadY + 16, 28, 28));
            pinKey.Put(new Rect(ix + 56, PadY + 16, 28, 28));
            minKey.Put(new Rect(r - In - 54, PadY + 16, 28, 28)); closeKey.Put(new Rect(r - In - 26, PadY + 16, 28, 28));

            for (int i = 0; i < 20; i++)
            {
                // When the window opens the keys arrive as a wave that starts at the bottom right.
                double wait = first ? 0.05 + 0.018 * ((4 - i / 4) + (3 - i % 4)) : 0;
                pad[i].Put(Cell(PadX + In, KeysY, PadW - In * 2, KeysH, 4, 5, i, Gap), wait);
            }
            for (int i = 0; i < 15; i++)
                if (Mode == 1) science[i].Put(Cell(sx, KeysY, sw, KeysH, 3, 5, i, Gap), 0.03 + 0.016 * ((2 - i % 3) * 2 + i / 3)); else science[i].Hide();

            bool conv = Mode == 2;
            string head = Mode == 1 ? "Scientific" : "Convert";
            if (Mode > 0) { title.Label = head; title.Put(new Rect(sx + 4, PadY + 14, sw - 8, 32), 0.04); } else title.Hide();
            for (int i = 0; i < 8; i++)
                if (conv) { families[i].Put(Cell(sx, PadY + 56, sw, 74, 4, 2, i, 6), 0.02 + 0.012 * (3 - i % 4)); families[i].On = i == family; } else families[i].Hide();
            if (conv) { familyPill.Put(Cell(sx, PadY + 56, sw, 74, 4, 2, family, 6), 0.02); swap.Put(new Rect(sx + sw / 2 - 16, PadY + 135, 32, 28), 0.06); } else { familyPill.Hide(); swap.Hide(); }
            Family fam = all[family];
            double uy = PadY + 168, uh = PadH - 168 - In, half = (sw - 10) / 2;
            for (int i = 0; i < 7; i++)
                foreach (bool from in new[] { true, false })
                {
                    Key k = (from ? fromUnits : toUnits)[i];
                    if (!conv || i >= fam.Units.Length) { k.Hide(); continue; }
                    k.Label = fam.Units[i].Sign; k.Sub = fam.Units[i].Name;
                    AutomationProperties.SetName(k, (from ? "From " : "To ") + fam.Units[i].Name);
                    k.On = i == (from ? fam.From : fam.To);
                    k.Put(Cell(from ? sx : sx + half + 10, uy, half, uh, 1, 7, i, 4), 0.03 + 0.016 * i);
                }
            if (conv) { fromPill.Put(Cell(sx, uy, half, uh, 1, 7, fam.From, 4), 0.04); toPill.Put(Cell(sx + half + 10, uy, half, uh, 1, 7, fam.To, 4), 0.04); } else { fromPill.Hide(); toPill.Hide(); }

            double room = (Mode == 1 ? PadW + Side : PadW) - 44;
            foreach (Line n in new[] { above, main, below }) n.Resize(PadX + PadW - 22, room, first);

            double lx = PadX + PadW;
            if (LogOpen) { logTitle.Put(new Rect(lx + 6, PadY + 14, 90, 32), 0.05); logClear.Put(new Rect(r - In - 86, PadY + 16, 28, 28), 0.05); } else { logTitle.Hide(); logClear.Hide(); }
            Clock.Wake(this);
        }

        void FillLog()
        {
            if (LogOpen && Calc.History.Count == 0) logEmpty.Put(new Rect(PadX + PadW + 6, PadY + 60, 180, 30), 0.1); else logEmpty.Hide();
            // Rows belong to entries, so an old one slides down when a new one arrives.
            var keep = new List<Key>();
            for (int i = 0; i < Calc.History.Count; i++)
            {
                Entry e = Calc.History[i];
                Key k = entries.Find(x => x.Tag == e);
                if (k == null)
                {
                    k = new Key(Kind.Row, Calc.Show(e.Value), e.Expr + " = " + Calc.Show(e.Value)) { Tag = e, Sub = e.Expr };
                    k.Click += (a, b) => { copied = false; Calc.Insert(e.Value); Refresh(); };
                    log.Children.Add(k);
                }
                if (LogOpen) k.Put(new Rect(8, i * 62, Log - In - 2, 56), k.Place.Shown ? 0 : i == 0 && entries.Count > 0 && entries[0].Place.Shown ? 0.08 : Math.Min(0.25, 0.06 + 0.025 * i)); else k.Hide();
                keep.Add(k);
            }
            foreach (Key k in entries) if (!keep.Contains(k)) { k.Hide(); if (Calc.History.Count > 0) log.Children.Remove(k); }
            if (Calc.History.Count == 0) foreach (Key k in entries) { Key gone = k; Later(400, () => log.Children.Remove(gone)); }
            entries.Clear(); entries.AddRange(keep);
            ScrollTo(LogOpen ? 0 : scroll.Target);
        }
        void ScrollTo(double y)
        {
            scroll.Go(Math.Max(0, Math.Min(Math.Max(0, entries.Count * 62 - log.Height + 10), y)), new Feel(24, 1));
            Clock.Wake(this);
        }
        static void Later(int ms, Action a)
        {
            var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            t.Tick += (x, y) => { t.Stop(); a(); };
            t.Start();
        }

        void Appear()
        {
            Arrange(true); Refresh();
            if (Spring.Still) { born.Set(1); seen.Set(1); }
            born.Go(1, Feel.Panel); seen.Go(1, Feel.Touch);
            Clock.Wake(this);
            Activate(); Focus();
        }
        void Leave()
        {
            if (leaving) return;
            leaving = true;
            if (Spring.Still) { Close(); return; }
            born.Go(0.9, Feel.Retreat); seen.Go(0, Feel.Touch); Clock.Wake(this);
            Later(170, Close);
        }

        public bool Tick(double dt)
        {
            bool m = left.Step(dt) | right.Step(dt) | born.Step(dt) | seen.Step(dt);
            Paint();
            if (scroll.Step(dt)) { m = true; foreach (UIElement k in log.Children) { Canvas.SetTop(k, -scroll.X); } }
            if (Look.Light.Step(dt)) { m = true; Repaint(); }
            if (nudging) { bool n = nudge.Step(dt); Left = nudge.X; m |= n; nudging = n; }
            return m;
        }
        void Paint()
        {
            var r = new Rect(left.X, PadY, Math.Max(1, right.X - left.X), PadH);
            zoom.ScaleX = zoom.ScaleY = born.X; root.Opacity = Math.Max(0, Math.Min(1, seen.X));
            if (glass.Shape == r) return;
            glass.Shape = r; glass.InvalidateVisual();
            clip.Rect = r; clip.RadiusX = clip.RadiusY = Glass.Radius;
        }
        void Repaint()
        {
            glass.InvalidateVisual();
            foreach (UIElement u in body.Children) u.InvalidateVisual();
            foreach (UIElement u in log.Children) u.InvalidateVisual();
        }

        // ---- The window ----

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int Size; public RECT Screen, Work; public int Flags; }
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr w, int flags);
        [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);

        /// <summary>The screen this is on and the part of it without the taskbar, as seen from the window.</summary>
        bool Screens(out Rect screen, out Rect work)
        {
            screen = work = Rect.Empty;
            var h = new WindowInteropHelper(this).Handle;
            var i = new MONITORINFO { Size = Marshal.SizeOf(typeof(MONITORINFO)) };
            if (h == IntPtr.Zero || WindowState == WindowState.Minimized || !GetMonitorInfo(MonitorFromWindow(h, 2), ref i)) return false;
            try
            {
                screen = new Rect(PointFromScreen(new Point(i.Screen.L, i.Screen.T)), PointFromScreen(new Point(i.Screen.R, i.Screen.B)));
                work = new Rect(PointFromScreen(new Point(i.Work.L, i.Work.T)), PointFromScreen(new Point(i.Work.R, i.Work.B)));
                return true;
            }
            catch (InvalidOperationException) { return false; }
        }
        void Behind()
        {
            Rect s, w;
            if (Screens(out s, out w)) glass.Behind(s);
        }
        void KeepOnScreen(double l, double r)
        {
            Rect s, w;
            if (!Screens(out s, out w)) return;
            double by = l < w.Left + 8 ? l - w.Left - 8 : r > w.Right - 8 ? r - w.Right + 8 : 0;
            if (by == 0) return;
            nudge.Set(Left); nudge.Go(Left - by, Feel.Panel); nudging = true;
            if (Spring.Still) { Left = nudge.Target; nudging = false; }
        }
        void Drag(object s, MouseButtonEventArgs e)
        {
            nudging = false;
            Point p = e.GetPosition(this); double x = Left, y = Top;
            FocusManager.SetFocusedElement(this, this); Keyboard.Focus(this);
            DragMove();
            bool still = Math.Abs(Left - x) + Math.Abs(Top - y) < 2;
            if (still && p.Y > PadY + 84 && p.Y < PadY + 186 && p.X > (Mode == 1 ? left.X : PadX) && p.X < PadX + PadW) CopyResult();
        }

        void Keys(object s, KeyEventArgs e)
        {
            bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0 && (Keyboard.Modifiers & ModifierKeys.Alt) == 0;
            e.Handled = true;
            if (ctrl)
                switch (e.Key)
                {
                    case System.Windows.Input.Key.C: case System.Windows.Input.Key.Insert: CopyResult(); return;
                    case System.Windows.Input.Key.V: PasteNumber(); return;
                    case System.Windows.Input.Key.H: SetLog(!LogOpen); logKey.Flash(); return;
                    case System.Windows.Input.Key.L: Tap(themeKey); return;
                    case System.Windows.Input.Key.T: Tap(pinKey); return;
                    case System.Windows.Input.Key.W: Leave(); return;
                    case System.Windows.Input.Key.D1: case System.Windows.Input.Key.NumPad1: SetMode(0); return;
                    case System.Windows.Input.Key.D2: case System.Windows.Input.Key.NumPad2: SetMode(1); return;
                    case System.Windows.Input.Key.D3: case System.Windows.Input.Key.NumPad3: SetMode(2); return;
                }
            else
                switch (e.Key)
                {
                    case System.Windows.Input.Key.Enter: Use("="); return;
                    case System.Windows.Input.Key.Escape: case System.Windows.Input.Key.Delete: Use("C"); return;
                    case System.Windows.Input.Key.Back: Use("back"); return;
                    case System.Windows.Input.Key.F9: Use("neg"); return;
                    case System.Windows.Input.Key.F4: if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0) { Leave(); return; } break;
                    case System.Windows.Input.Key.System: if (e.SystemKey == System.Windows.Input.Key.F4) { Leave(); return; } break;
                }
            e.Handled = false;
        }
        static void Tap(Key k) { k.Flash(); k.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); }
        void Use(string cmd)
        {
            foreach (Key k in science) if (k.Cmd == cmd && k.Place.Shown) k.Flash();
            foreach (Key k in pad) if (k.Cmd == cmd) k.Flash();
            Do(cmd);
        }
        public void Typed(object s, TextCompositionEventArgs e)
        {
            foreach (char c in e.Text ?? "")
            {
                if (c == ' ' || char.IsControl(c)) continue;
                e.Handled = true;
                switch (char.ToLowerInvariant(c))
                {
                    case '.': case ',': Use("."); break;
                    case '×': case 'x': Use("*"); break;
                    case '÷': case ':': Use("/"); break;
                    case '−': Use("-"); break;
                    case '²': Use("sq"); break;
                    case '³': Use("cube"); break;
                    case 'π': case 'p': Use("pi"); break;
                    case 'r': case '√': Use("sqrt"); break;
                    case 's': Use("sin"); break;
                    case 'c': Use("cos"); break;
                    case 't': Use("tan"); break;
                    case 'l': Use("log"); break;
                    case 'n': Use("ln"); break;
                    case 'm': Use("mod"); break;
                    default: if ("0123456789+-*/^%!()=e".IndexOf(char.ToLowerInvariant(c)) >= 0) Use(char.ToLowerInvariant(c).ToString()); break;
                }
            }
        }

        // ---- What is remembered: place, theme, mode ----

        static string SettingsFile { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Glide", "settings.txt"); } }
        public bool Remember = true;
        void LoadSettings()
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Rect w = SystemParameters.WorkArea;
            Left = w.X + (w.Width - PadW) / 2 - PadX; Top = w.Y + (w.Height - Height) / 2;
            try
            {
                if (!File.Exists(SettingsFile)) return;
                foreach (string line in File.ReadAllLines(SettingsFile))
                {
                    string[] kv = line.Split('=');
                    double v;
                    if (kv.Length != 2 || !double.TryParse(kv[1], NumberStyles.Float, CultureInfo.InvariantCulture, out v) || double.IsNaN(v)) continue;
                    if (kv[0] == "left" && v + PadX > SystemParameters.VirtualScreenLeft - 50 && v + PadX + 100 < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth) Left = v;
                    if (kv[0] == "top" && v + PadY > SystemParameters.VirtualScreenTop - 20 && v + PadY + 100 < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight) Top = v;
                    if (kv[0] == "light") themeChoice = v > 0.5 ? 1 : 0;
                    if (kv[0] == "mode") Mode = (int)Math.Max(0, Math.Min(2, v));
                }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        void SaveSettings()
        {
            if (!Remember) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile));
                Rect b = RestoreBounds;
                var inv = CultureInfo.InvariantCulture;
                var lines = new List<string> { "mode=" + Mode };
                if (!b.IsEmpty) { lines.Add("left=" + b.Left.ToString(inv)); lines.Add("top=" + b.Top.ToString(inv)); }
                if (themeChoice != null) lines.Add("light=" + themeChoice);
                File.WriteAllLines(SettingsFile, lines);
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            var app = new Application();
            var w = new Shell();
#if DEV
            if (args.Length == 2 && args[0] == "--time") Shots.Time(w, args[1]);
            if (args.Length >= 2 && args[0] == "--shots") { if (args.Length > 2) Look.LoadWallpaper(args[2]); Shots.Plan(w, args[1]); }
#endif
            app.Run(w);
        }
    }
}

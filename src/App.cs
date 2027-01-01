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

[assembly: AssemblyTitle("Calcmar")]
[assembly: AssemblyProduct("Calcmar")]
[assembly: AssemblyDescription("A calculator made of glass")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace Calcmar
{
    public class Shell : Window, IMoves
    {
        // Everything is laid out around the pad, which never moves: panels grow out of its left and right side.
        const double Margin0 = 40, Side = 236, Paper = 404, Wide = Side + Paper, Log = 236, PadW = 360, PadH = 552, Gap = 8, In = 16;
        const double PadX = Margin0 + Wide, PadY = Margin0;

        public const int Basic = 0, Science = 1, Converter = 2, Programmer = 3, Graph = 4, Dates = 5;
        static readonly string[] ModeNames = { "Basic", "Scientific", "Convert", "Programmer", "Graph", "Dates" };
        readonly Calc sums = new Calc(), formula = new Calc { Degrees = false }, days = new Calc();
        public readonly BitCalc Bits = new BitCalc();
        /// <summary>A formula and a number of days are typed the same way as a sum, but are kept apart from it.</summary>
        public Calc Calc { get { return Mode == Graph ? formula : Mode == Dates ? days : sums; } }
        public int Mode; public bool LogOpen, ThemesOpen;
        readonly Canvas root = new Canvas(), body = new Canvas(), log = new Canvas();
        readonly Glass glass = new Glass();
        readonly RectangleGeometry clip = new RectangleGeometry();
        readonly ScaleTransform zoom = new ScaleTransform(1, 1);
        readonly Spring left = new Spring(PadX), right = new Spring(PadX + PadW), born = new Spring(0.86), seen = new Spring(0), nudge = new Spring(0), scroll = new Spring(0);
        bool nudging, leaving;

        readonly List<Key> pad = new List<Key>(), science = new List<Key>(), tabs = new List<Key>(), families = new List<Key>(), fromUnits = new List<Key>(), toUnits = new List<Key>(), entries = new List<Key>();
        readonly List<Key> memory = new List<Key>(), extra = new List<Key>(), bases = new List<Key>(), hex = new List<Key>(), curves = new List<Key>(), drops = new List<Key>(), weekdays = new List<Key>(), dayKeys = new List<Key>(), turns = new List<Key>(), themes = new List<Key>(), shades = new List<Key>();
        readonly Pill tabWell, tabPill, familyPill, fromPill, toPill, basePill, endPill, dayPill, themePill, shadeWell, shadePill, fromBar, toBar;
        readonly Plot plot = new Plot(); readonly Board board = new Board();
        readonly Key swap, title, logTitle, logClear, logEmpty, logKey, themeKey, pinKey, minKey, closeKey, angle, second, variable, hyper, sizeKey, fromDay, toDay, month, today, themeTitle, notice, updateKey;
        Release newer; bool checks = true, updating, again;
        static string Exe { get { return Assembly.GetExecutingAssembly().Location; } }
        readonly Line above, main, below;
        readonly Family[] all = Family.All(); int family, fromTop, toTop; bool inverse, hyperbolic, other, copied;
        DateTime from = DateTime.Today, to = DateTime.Today, page = DateTime.Today; bool pickTo = true;
        int? themeChoice;      // null follows Windows
        static readonly string[,] Seconds = { { "sin", "sin⁻¹", "asin" }, { "cos", "cos⁻¹", "acos" }, { "tan", "tan⁻¹", "atan" }, { "ln", "eˣ", "exp" }, { "log", "10ˣ", "ten" }, { "sqrt", "∛", "cbrt" }, { "sq", "x³", "cube" }, { "!", "|x|", "abs" }, { "^", "mod", "mod" } };

        public Shell()
        {
            Title = "Calcmar"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.CanMinimize;
            Width = Margin0 * 2 + Wide + PadW + Log; Height = Margin0 * 2 + PadH;
            UseLayoutRounding = false; Focusable = true; FocusVisualStyle = null;
            Spring.Still = !SystemParameters.ClientAreaAnimation;

            root.Children.Add(glass); root.Children.Add(body);
            body.Clip = clip;
            root.RenderTransform = zoom; zoom.CenterX = PadX + PadW / 2; zoom.CenterY = PadY + PadH / 2;
            Content = root;

            tabWell = AddPill(() => Look.Well); tabPill = AddPill(() => Look.Chosen); tabPill.Round = 10;
            familyPill = AddPill(() => Look.Accent); fromPill = AddPill(() => Look.Accent); toPill = AddPill(() => Look.Accent);
            familyPill.Round = fromPill.Round = toPill.Round = 13;
            basePill = AddPill(() => Look.Accent); endPill = AddPill(() => Look.Accent); dayPill = AddPill(() => Look.Accent); basePill.Round = endPill.Round = dayPill.Round = 13;
            themePill = AddPill(() => Look.Accent); themePill.Round = 13; shadeWell = AddPill(() => Look.Well); shadePill = AddPill(() => Look.Chosen); shadePill.Round = 10;
            fromBar = AddPill(() => Look.Soft); toBar = AddPill(() => Look.Soft); fromBar.Round = toBar.Round = 1.5;

            string[] modes = { "\uE8EF", "ƒx", "\uE8AB", "\uE943", "\uE9D9", "\uE787" };
            for (int i = 0; i < 6; i++) { int n = i; tabs.Add(Add(Kind.Tab, modes[i], ModeNames[i], null, () => SetMode(n))); tabs[i].ToolTip = ModeNames[i] + " (Ctrl+" + (i + 1) + ")"; }
            title = Add(Kind.Label, "", "", null, null);

            above = AddLine(new Line(FontWeights.Normal, 16, 10, () => Look.Soft) { Top = PadY + 66 });
            main = AddLine(new Line(FontWeights.SemiBold, 50, 22, () => Look.Ink) { Top = PadY + 86 });
            below = AddLine(new Line(FontWeights.SemiBold, 20, 11, () => Trouble != null ? Look.Mix(Color.FromRgb(255, 138, 128), Color.FromRgb(196, 43, 28), Look.Light.X) : Look.Accent) { Top = PadY + 154 });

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
            for (int i = 0; i < 13; i++) { science.Add(Add(Kind.Tool, s[i, 0], s[i, 1], s[i, 2])); science[i + 2].Tag = s[i, 2]; }
            variable = Add(Kind.Tool, "x", "x", "x");

            string[,] mem = { { "MC", "Clear memory" }, { "MR", "Recall memory" }, { "M+", "Add to memory" }, { "M-", "Subtract from memory" }, { "MS", "Store in memory" } };
            for (int i = 0; i < 5; i++) { string c = mem[i, 0]; memory.Add(Add(Kind.Icon, c.Replace("-", "−"), mem[i, 1], null, () => UseMemory(c))); memory[i].ToolTip = mem[i, 1]; }
            hyper = Add(Kind.Icon, "hyp", "Hyperbolic functions", null, () => { hyperbolic = !hyperbolic; Relabel(); }); hyper.ToolTip = "Hyperbolic functions"; extra.Add(hyper);
            string[,] more = { { "1/x", "One divided by x", "inv" }, { "ʸ√x", "Root of any degree", "root" }, { "floor", "Round down", "floor" }, { "ceil", "Round up", "ceil" }, { "rnd", "Random number", "rand" } };
            for (int i = 0; i < 5; i++) { extra.Add(Add(Kind.Icon, more[i, 0], more[i, 1], more[i, 2])); extra[i + 1].ToolTip = more[i, 1]; }

            string[] baseNames = { "HEX", "DEC", "OCT", "BIN" };
            for (int i = 0; i < 4; i++) { int b = BaseOf[i]; bases.Add(Add(Kind.Base, baseNames[i], baseNames[i], null, () => { Bits.Base = b; Arrange(false); Refresh(); })); }
            string[] h = { "A", "B", "C", "D", "E", "F", "AND", "OR", "XOR", "<<", ">>", "NOT", "(", ")" }, hc = { "hA", "hB", "hC", "hD", "hE", "hF", "AND", "OR", "XOR", "LSH", "RSH", "NOT", "(", ")" };
            for (int i = 0; i < 14; i++) hex.Add(Add(Kind.Tool, h[i], h[i] == "<<" ? "Shift left" : h[i] == ">>" ? "Shift right" : h[i], hc[i]));
            sizeKey = Add(Kind.Tool, "64 bit", "Word size", null, () => { Bits.SetSize(Bits.Size == 8 ? 64 : Bits.Size / 2); Refresh(); }); hex.Add(sizeKey);
            board.Turn = n => { copied = false; Bits.Toggle(n); Refresh(); }; body.Children.Add(board);

            body.Children.Add(plot);
            for (int i = 0; i < 4; i++)
            {
                int n = i;
                curves.Add(Add(Kind.Base, "", "", null, () => EditCurve(n))); curves[i].Dot = () => Plot.Ink(n); curves[i].ToolTip = "Change this function";
                drops.Add(Add(Kind.Icon, "\uE711", "Remove", null, () => { if (n < plot.Curves.Count) plot.Curves.RemoveAt(n); Arrange(false); Refresh(); }));
            }

            fromDay = Add(Kind.Base, "From", "From", null, () => { pickTo = false; page = from; Arrange(false); });
            toDay = Add(Kind.Base, "To", "To", null, () => { pickTo = true; page = to; Arrange(false); });
            string[] turn = { "«", "‹", "›", "»" }, turnNames = { "Year before", "Month before", "Next month", "Next year" }; int[] by = { -12, -1, 1, 12 };
            for (int i = 0; i < 4; i++) { int n = by[i]; turns.Add(Add(Kind.Icon, turn[i], turnNames[i], null, () => Turn(n))); turns[i].ToolTip = turnNames[i]; }
            month = Add(Kind.Small, "", "", null, null);
            for (int i = 0; i < 7; i++) weekdays.Add(Add(Kind.Small, "", "", null, null));
            for (int i = 0; i < 42; i++) { Key k = null; k = Add(Kind.Choice, "", "", null, () => PickDay((DateTime)k.Tag)); dayKeys.Add(k); }
            today = Add(Kind.Tool, "Today", "Today", null, () => PickDay(DateTime.Today));

            for (int i = 0; i < all.Length; i++) { int n = i; families.Add(Add(Kind.Choice, all[i].Name, all[i].Name, null, () => SetFamily(n))); }
            for (int i = 0; i < 7; i++)
            {
                int n = i;
                fromUnits.Add(Add(Kind.Choice, "", "", null, () => Pick(fromTop + n, true))); toUnits.Add(Add(Kind.Choice, "", "", null, () => Pick(toTop + n, false)));
            }
            swap = Add(Kind.Icon, "\uE8AB", "Swap units", null, Swap);

            logKey = Add(Kind.Icon, "\uE81C", "History", null, () => SetLog(!LogOpen)); logKey.ToolTip = "History (Ctrl+H)";
            themeKey = Add(Kind.Icon, "\uE793", "Settings", null, () => SetThemes(!ThemesOpen)); themeKey.ToolTip = "Themes and updates (Ctrl+L for light or dark)";
            themeTitle = Add(Kind.Label, "Settings", "Settings", null, null);
            notice = Add(Kind.Notice, "", "", null, Update);
            updateKey = Add(Kind.Base, "Check for updates", "", null, () => { checks = !checks; if (checks) LookForUpdate(); else if (!updating) newer = null; Arrange(false); });
            updateKey.ToolTip = "Asks GitHub once a day. This is Calcmar " + Assembly.GetExecutingAssembly().GetName().Version.ToString(2);
            string[] shade = { "Light", "Dark", "Windows" };
            for (int i = 0; i < 3; i++) { int n = i; shades.Add(Add(Kind.Tab, shade[i], n == 2 ? "Light or dark as Windows" : shade[i], null, () => SetShade(n == 0 ? 1 : n == 1 ? 0 : (int?)null))); }
            shades[2].ToolTip = "Light or dark, whichever Windows is";
            for (int i = 0; i < Look.Themes.Length; i++)
            {
                int n = i;
                themes.Add(Add(Kind.Base, "", Look.Themes[i].Name, null, () => SetTheme(n)));
                themes[i].Sub = Look.Themes[i].Name; themes[i].Dot = () => Look.Sample(n); themes[i].DotSize = 8;
            }
            themes[0].ToolTip = "The colour there is most of in the wallpaper"; themes[1].ToolTip = "The accent colour of the Windows theme";
            pinKey = Add(Kind.Icon, "\uE718", "Keep on top", null, () => { Topmost = !Topmost; pinKey.On = Topmost; }); pinKey.ToolTip = "Keep on top (Ctrl+T)";
            minKey = Add(Kind.Icon, "\uE921", "Minimise", null, () => WindowState = WindowState.Minimized);
            closeKey = Add(Kind.Icon, "\uE8BB", "Close", null, Leave);

            logTitle = Add(Kind.Label, "History", "History", null, null);
            logEmpty = Add(Kind.Label, "Nothing here yet", "Nothing here yet", null, null);
            logClear = Add(Kind.Icon, "\uE74D", "Clear history", null, () => { sums.History.Clear(); foreach (Key k in entries) k.Hide(); FillLog(); }); logClear.ToolTip = "Clear history";
            log.Width = Log; log.Height = PadH - 62; log.ClipToBounds = true;
            Canvas.SetLeft(log, PadX + PadW - 8); Canvas.SetTop(log, PadY + 56);
            body.Children.Add(log);

            for (int i = 0; i < science.Count; i++) if (science[i].Tag == null) science[i].Tag = "";
            LoadSettings();
            Look.LoadWallpaper();
            Look.Light.Set((themeChoice ?? (Look.WindowsIsLight() ? 1 : 0)));
            SystemEvents.UserPreferenceChanged += Preferences;
            Closing += (a, b) => SaveSettings();   // later the window no longer knows where it was
            Closed += (a, b) => { SystemEvents.UserPreferenceChanged -= Preferences; if (again) try { Process.Start(Exe); } catch (System.ComponentModel.Win32Exception) { } };
            LocationChanged += (a, b) => Behind();
            Loaded += (a, b) => { Behind(); Appear(); if (Mode == Converter) Money(); if (Remember) { Updates.Tidy(Exe); LookForUpdate(); } };
            var hourly = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromHours(1) };      // for a window that stays open for days
            hourly.Tick += (a, b) => { if (Remember) LookForUpdate(); };
            hourly.Start();
            MouseLeftButtonDown += Drag;
            PreviewKeyDown += Keys; TextInput += Typed;
            PreviewMouseWheel += (a, b) => { if (LogOpen && b.GetPosition(this).X > PadX + PadW - 8) { ScrollTo(scroll.Target - b.Delta * 0.6); b.Handled = true; } else Wheel(b); };
        }

        Pill AddPill(Func<Color> f) { var x = new Pill(f); body.Children.Add(x); return x; }
        Line AddLine(Line l) { l.Resize(PadX + PadW - 22, PadW - 44, true); body.Children.Add(l); AutomationProperties.SetLiveSetting(l, l.Top == PadY + 86 ? AutomationLiveSetting.Polite : AutomationLiveSetting.Off); return l; }
        Key Add(Kind kind, string text, string name, string cmd, Action act = null)
        {
            var k = new Key(kind, text, name, cmd);
            if (cmd != null) { k.Click += (a, b) => Do(k.Cmd); }
            else if (act != null) k.Click += (a, b) => act();
            body.Children.Add(k);
            return k;
        }

        // ---- What happens ----

        public void Do(string cmd)
        {
            copied = false;
            if (Mode == Programmer) { DoBits(cmd); return; }
            if (Mode == Graph && cmd == "=") { AddCurve(); return; }
            string preview = below.Text;
            bool ok = Calc.Press(cmd);
            if (Calc.Error != null) { below.Set(Calc.Error); main.Shake(); return; }
            if (!ok) { if (cmd != "back" && cmd != "=") main.Shake(); return; }
            if (cmd == "=")
            {
                if (Mode == Dates) { Refresh(); return; }
                // The sum flies up out of the way, and the result into its place.
                above.Fly(Calc.Above, main);
                if (Mode != Converter && preview.Length > 0) { main.Fly(Calc.Text, below); below.Set(""); } else main.Set(Calc.Text);
                FillLog();
            }
            if (inverse && Array.IndexOf(Inverses, cmd) >= 0) SetInverse(false);
            Refresh();
        }

        static readonly string[] Inverses = { "asin", "acos", "atan", "asinh", "acosh", "atanh", "exp", "ten", "cbrt", "cube", "abs", "mod" };
        static readonly int[] BaseOf = { 16, 10, 8, 2 };
        string Trouble { get { return Mode == Programmer ? Bits.Error : Calc.Error; } }

        void DoBits(string cmd)
        {
            if (cmd == ".") { SetOther(!other); return; }
            string preview = below.Text;
            bool ok = Bits.Press(cmd);
            if (Bits.Error != null) { below.Set(Bits.Error); main.Shake(); return; }
            if (!ok) { if (cmd != "back" && cmd != "=") main.Shake(); return; }
            if (cmd == "=")
            {
                above.Fly(Bits.Above, main);
                if (preview.Length > 0) { main.Fly(Bits.Text, below); below.Set(""); }
                sums.History.Insert(0, new Entry { Expr = Bits.LastExpr, Value = new Num((decimal)Bits.Value.Value) });
                if (sums.History.Count > 50) sums.History.RemoveAt(50);
                FillLog();
            }
            if (other && (cmd == "NAND" || cmd == "NOR" || cmd == "RoL" || cmd == "RoR")) SetOther(false);
            Refresh();
        }
        /// <summary>In programmer mode the key with the decimal point changes four others.</summary>
        void SetOther(bool on)
        {
            other = on; pad[18].On = on && Mode == Programmer;
            string[,] two = { { "AND", "NAND" }, { "OR", "NOR" }, { "LSH", "RoL" }, { "RSH", "RoR" } }; int[] at = { 6, 7, 9, 10 };
            for (int i = 0; i < 4; i++)
            {
                Key k = hex[at[i]]; string cmd = two[i, on ? 1 : 0];
                if (k.Cmd == cmd) continue;
                k.Cmd = cmd; k.Label = cmd == "LSH" ? "<<" : cmd == "RSH" ? ">>" : cmd;
                AutomationProperties.SetName(k, cmd == "LSH" ? "Shift left" : cmd == "RSH" ? "Shift right" : cmd == "RoL" ? "Rotate left" : cmd == "RoR" ? "Rotate right" : cmd);
                k.Flash();
            }
        }

        void UseMemory(string c)
        {
            copied = false;
            bool ok;
            if (Mode == Programmer)
            {
                long? v = Bits.Value;
                if (c == "MC") ok = sums.Remember(c);
                else if (c == "MR") ok = sums.Memory.HasValue && !sums.Memory.Value.Wide && Bits.Insert(sums.Memory.Value.M);
                else ok = v.HasValue && sums.Keep(c, new Num((decimal)v.Value));
            }
            else if (c == "MR") { ok = sums.Memory.HasValue; if (ok) Calc.Insert(sums.Memory.Value); }
            else if (c == "MC") ok = sums.Remember(c);
            else { Num? v = Calc.Current; ok = v.HasValue && sums.Keep(c, v.Value); }
            if (!ok) main.Shake(); else if (c != "MC" && c != "MR") main.Pulse();
            Refresh();
        }

        void AddCurve()
        {
            var f = formula.Function();
            if (f == null || plot.Curves.Count == 4) { main.Shake(); return; }
            formula.Close();
            plot.Curves.Add(new Curve { Text = formula.Text, Toks = formula.Copy(), F = f });
            formula.Press("C");
            Arrange(false); Refresh();
        }
        /// <summary>Takes a function back to be changed. One that was being typed takes its place.</summary>
        void EditCurve(int n)
        {
            if (n >= plot.Curves.Count) return;
            Curve c = plot.Curves[n]; var f = formula.Function();
            if (f != null) formula.Close();
            if (f != null) plot.Curves[n] = new Curve { Text = formula.Text, Toks = formula.Copy(), F = f }; else plot.Curves.RemoveAt(n);
            formula.Load(c.Toks);
            Arrange(false); Refresh();
        }

        void Turn(int months)
        {
            try { page = page.AddMonths(months); } catch (ArgumentException) { return; }
            Arrange(false);
        }
        void PickDay(DateTime d)
        {
            if (pickTo) to = d; else from = d;
            page = d;
            days.Press("C"); days.Insert(new Num((to - from).Days));
            Arrange(false); Refresh();
        }
        static string Say(DateTime d) { return d.ToString("d MMM yyyy", CultureInfo.InvariantCulture); }

        void Wheel(MouseWheelEventArgs e)
        {
            double x = e.GetPosition(this).X, sx = PadX - Side + In; int by = e.Delta > 0 ? -1 : 1;
            if (x < sx || x > PadX) return;
            if (Mode == Dates) { Turn(by); e.Handled = true; }
            if (Mode != Converter) return;
            int most = Math.Max(0, all[family].Units.Length - 7);
            if (x < sx + (Side - Gap) / 2) fromTop = Math.Max(0, Math.Min(most, fromTop + by)); else toTop = Math.Max(0, Math.Min(most, toTop + by));
            Arrange(false); e.Handled = true;
        }

        string Converted()
        {
            Num? v = Calc.Current;
            if (!v.HasValue) return "";
            Unit a = U(true), b = U(false);
            if (a.Factor == 0 || b.Factor == 0) return Rates.Busy ? "Getting rates…" : Rates.Day == null ? "No rates, offline?" : "No rate for this";
            Num r = Unit.Convert(v.Value, a, b);
            if (all[family].IsMoney && !r.Wide && Math.Abs(r.M) >= 0.01m) r = new Num(Math.Round(r.M, 2, MidpointRounding.AwayFromZero));
            return Calc.Show(r, all[family].IsMoney ? 15 : 10);
        }
        void Money()
        {
            Family m = all[family];
            if (!m.IsMoney) return;
            Rates.Load(m, json => Dispatcher.BeginInvoke(new Action(() => { Rates.Arrived(json, m); if (Mode == Converter && all[family] == m) { Arrange(false); Refresh(); } })));
        }

        void Refresh()
        {
            memory[0].Off = memory[1].Off = !sums.Memory.HasValue;
            memory[1].ToolTip = sums.Memory.HasValue ? "Recall " + sums.Show(sums.Memory.Value) : null;
            if (Mode == Programmer)
            {
                main.Set(Bits.Text); above.Set(Bits.Above);
                below.Set(copied ? "Copied" : Bits.Error ?? Bits.Preview);
                for (int i = 0; i < 4; i++) { string v = Bits.Show(Bits.Bits, BaseOf[i]); bases[i].Sub = i == 3 && v.Length > 24 ? "…" + v.Substring(v.Length - 24) : v; AutomationProperties.SetName(bases[i], bases[i].Label + " " + v); }
                board.Set(Bits.Bits, Bits.Size); sizeKey.Label = Bits.Size + " bit"; AutomationProperties.SetName(sizeKey, "Word size, " + sizeKey.Label);
                return;
            }
            main.Set(Mode == Graph && Calc.Empty ? "y =" : Calc.Text);
            if (Mode == Graph)
            {
                var f = formula.Function();
                plot.Typing = f == null ? null : new Curve { F = f }; plot.InvalidateVisual();
                above.Set(formula.Empty ? "Type a function of x, then =" : "y ="); below.Set(copied ? "Copied" : formula.Error ?? formula.Preview);
                return;
            }
            if (Mode == Dates)
            {
                Num? n = days.Current; DateTime? d = n.HasValue && Math.Abs(n.Value.F) < 4e6 ? Days.Add(from, n.Value.F) : null;
                if (d.HasValue && d.Value != to) { to = d.Value; if (pickTo) page = to; Arrange(false); }
                above.Set(Say(from) + " → " + (d.HasValue ? Say(d.Value) : "?") + ", days:");
                below.Set(copied ? "Copied" : days.Error ?? (d.HasValue ? Days.Between(from, d.Value) : "Too far away"));
                return;
            }
            if (Calc.Above.Length > 0) above.Set(Calc.Above);
            else above.Set(Mode == Converter ? U(true).Sign + " → " + U(false).Sign : "");
            string s;
            if (copied) s = "Copied";
            else if (Calc.Error != null) s = Calc.Error;
            else if (Mode == Converter)
            {
                try { s = Converted(); if (s.Length > 0 && U(true).Factor != 0 && U(false).Factor != 0) s = "= " + s + " " + U(false).Sign; }
                catch (CalcError e) { s = e.Message; }
            }
            else s = Calc.Preview;
            below.Set(s);
        }
        Unit U(bool from) { Family f = all[family]; return f.Units[from ? f.From : f.To]; }

        public void SetMode(int m)
        {
            if (m == Mode && tabs[0].Place.Shown) return;
            if (other) SetOther(false);
            Mode = m; copied = false;
            if (m == Converter) Money();
            Arrange(false); Refresh();
        }
        public void SetLog(bool open) { if (LogOpen == open) return; LogOpen = open; logKey.On = open; if (open) { ThemesOpen = false; themeKey.On = false; } Arrange(false); FillLog(); }
        public void LookForUpdate()
        {
            if (!checks || updating || again) return;
            Updates.Look(r => Dispatcher.BeginInvoke(new Action(() => { if (!checks || updating) return; newer = r; Arrange(false); })));
        }
        /// <summary>The button was pressed. The new Calcmar starts once this one has closed and written its settings.</summary>
        void Update()
        {
            if (newer == null || updating) return;
            updating = true; Arrange(false);
            Updates.Install(newer, Exe, wrong => Dispatcher.BeginInvoke(new Action(() =>
            {
                updating = false;
                if (wrong == null) { again = true; Leave(); return; }
                Arrange(false); below.Set(wrong); main.Shake();
            })));
        }
        public void SetThemes(bool open)
        {
            if (ThemesOpen == open) return;
            ThemesOpen = open; themeKey.On = open; if (open) { LogOpen = false; logKey.On = false; }
            Arrange(false); FillLog();
        }
        public void SetTheme(int n) { Look.Theme = n; Look.LoadWallpaper(); Behind(); Repaint(); Arrange(false); }
        void SetShade(int? light) { themeChoice = light; SetLight(light.HasValue ? light == 1 : Look.WindowsIsLight()); Arrange(false); }
        void SetInverse(bool on) { inverse = on; Relabel(); }
        void Relabel()
        {
            second.On = inverse; hyper.On = hyperbolic;
            string[] first = { "sin", "cos", "tan", "ln", "log", "√", "x²", "n!", "xʸ" };
            foreach (Key k in science)
                for (int i = 0; i < Seconds.GetLength(0); i++)
                    if ((string)k.Tag == Seconds[i, 0])
                    {
                        string cmd = Seconds[i, inverse ? 2 : 0], text = inverse ? Seconds[i, 1] : first[i];
                        if (hyperbolic && i < 3) { cmd += "h"; text = first[i] + "h" + (inverse ? "⁻¹" : ""); }
                        if (k.Cmd != cmd) { k.Cmd = cmd; k.Label = text; AutomationProperties.SetName(k, text); k.Flash(); }
                        break;
                    }
        }
        void Show7() { Family f = all[family]; int most = Math.Max(0, f.Units.Length - 7); fromTop = Math.Min(most, Math.Max(0, f.From - 6)); toTop = Math.Min(most, Math.Max(0, f.To - 6)); }
        public void SetFamily(int n) { family = n; Show7(); Money(); Arrange(false); Refresh(); }
        void Pick(int n, bool from)
        {
            Family f = all[family];
            // Choosing what the other side has means the two change places.
            if (from) { if (n == f.To) f.To = f.From; f.From = n; } else { if (n == f.From) f.From = f.To; f.To = n; }
            Arrange(false); Refresh();
        }
        void Swap() { Family f = all[family]; int t = f.From; f.From = f.To; f.To = t; int o = fromTop; fromTop = toTop; toTop = o; Arrange(false); Refresh(); }

        public void SetLight(bool on) { Look.Light.Go(on ? 1 : 0, new Feel(11, 1)); Clock.Wake(this); if (Spring.Still) Repaint(); }
        void Preferences(object s, UserPreferenceChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                Spring.Still = !SystemParameters.ClientAreaAnimation;
                if (themeChoice == null) SetLight(Look.WindowsIsLight());
                if (e.Category == UserPreferenceCategory.Desktop || e.Category == UserPreferenceCategory.Color || e.Category == UserPreferenceCategory.General) { Look.LoadWallpaper(); Behind(); Repaint(); }
            }));
        }

        void CopyResult()
        {
            Num? v = Mode == Programmer ? new Num(0m) : Calc.Current;
            if (Mode == Graph && !formula.Empty) v = new Num(0m);
            if (!v.HasValue || (Mode == Programmer && !Bits.Current.HasValue)) return;
            string s = Mode == Programmer ? Bits.Show(Bits.Current.Value, Bits.Base).Replace(" ", "") : Mode == Graph && !formula.Empty ? formula.Text : Calc.Show(v.Value);
            if (Mode == Converter) try { if (U(true).Factor == 0 || U(false).Factor == 0) return; s = Converted(); } catch (CalcError) { return; }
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
            if (Mode == Programmer) { if (PasteBits(s)) Refresh(); else main.Shake(); return; }
            if (Calc.Paste(s)) Refresh(); else main.Shake();
        }

        /// <summary>A whole number, written in the base that is chosen or as 0x… .</summary>
        bool PasteBits(string s)
        {
            s = (s ?? "").Trim().Replace(" ", "").Replace("_", "").Replace("−", "-");
            string g = Bits.Format.NumberGroupSeparator;
            if (Bits.Base == 10 && g.Length > 0) s = s.Replace(g, "");
            int b = Bits.Base;
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) { b = 16; s = s.Substring(2); }
            if (s.Length == 0 || s.Length > 64) return false;
            if (b == 10) { long v; return long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v) && Bits.Insert(v); }
            decimal all = 0, top = 1; for (int i = 0; i < Bits.Size; i++) top *= 2;
            foreach (char c in s)
            {
                int d = "0123456789ABCDEF".IndexOf(char.ToUpperInvariant(c));
                if (d < 0 || d >= b) return false;
                all = all * b + d;
                if (all >= top) return false;
            }
            return Bits.Insert(all >= top / 2 ? all - top : all);
        }

        // ---- Where things are ----

        static Rect Cell(double x, double y, double w, double h, int cols, int rows, int i, double gap)
        {
            double cw = (w - gap * (cols - 1)) / cols, ch = (h - gap * (rows - 1)) / rows;
            return new Rect(x + i % cols * (cw + gap), y + i / cols * (ch + gap), cw, ch);
        }
        const double KeysY = PadY + 220, KeysH = PadH - 220 - In;

        public void Arrange(bool first)
        {
            double sx = PadX - Side + In, sw = Side - Gap, l = PadX - (Mode == Graph ? Wide : Mode > 0 ? Side : 0), r = PadX + PadW + (LogOpen || ThemesOpen ? Log : 0);
            Feel f = Feel.Panel;
            left.Go(l, l < left.Target ? f : Feel.Retreat); right.Go(r, r > right.Target ? f : Feel.Retreat);
            KeepOnScreen(l, r);

            tabWell.Put(new Rect(PadX + In, PadY + 14, 186, 32));
            for (int i = 0; i < 6; i++) { tabs[i].Put(new Rect(PadX + In + 3 + i * 30, PadY + 17, 30, 26)); tabs[i].On = i == Mode; }
            tabPill.Put(new Rect(PadX + In + 3 + Mode * 30, PadY + 17, 30, 26));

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
            bool prog = Mode == Programmer, graph = Mode == Graph, dates = Mode == Dates;
            for (int i = 0; i < 5; i++) memory[i].Put(new Rect(PadX + In + i * (PadW - In * 2 - 4) / 5.0 + 2, PadY + 187, (PadW - In * 2) / 5.0 - 4, 27), first ? 0.05 : 0);
            pad[2].Label = prog ? "mod" : "%"; AutomationProperties.SetName(pad[2], prog ? "Remainder" : "Percent");
            pad[18].Label = prog ? "2nd" : Calc.Format.NumberDecimalSeparator; AutomationProperties.SetName(pad[18], prog ? "Second functions" : "Decimal separator");
            for (int i = 0; i < 20; i++) if (pad[i].Kind == Kind.Digit && pad[i].Cmd.Length == 1 && char.IsDigit(pad[i].Cmd[0])) pad[i].Off = prog && pad[i].Cmd[0] - '0' >= Bits.Base;

            for (int i = 0; i < 6; i++) if (Mode == Science || graph) extra[i].Put(new Rect(sx + i * sw / 6, PadY + 187, sw / 6, 27), 0.02 * (5 - i)); else extra[i].Hide();
            if (graph) variable.Put(Cell(sx, KeysY, sw, KeysH, 3, 5, 1, Gap), 0.05); else variable.Hide();
            for (int i = 0; i < 15; i++)
                if (Mode == Science || graph && i != 1) science[i].Put(Cell(sx, KeysY, sw, KeysH, 3, 5, i, Gap), 0.03 + 0.016 * ((2 - i % 3) * 2 + i / 3)); else science[i].Hide();

            for (int i = 0; i < 15; i++)
                if (prog) { hex[i].Put(Cell(sx, KeysY, sw, KeysH, 3, 5, i, Gap), 0.03 + 0.016 * ((2 - i % 3) * 2 + i / 3)); if (i < 6) hex[i].Off = Bits.Base != 16; } else hex[i].Hide();
            for (int i = 0; i < 4; i++) if (prog) { bases[i].Put(new Rect(sx, PadY + 48 + i * 25, sw, 24), 0.02 + 0.012 * i); bases[i].On = Bits.Base == BaseOf[i]; } else bases[i].Hide();
            if (prog) { basePill.Put(new Rect(sx, PadY + 48 + Array.IndexOf(BaseOf, Bits.Base) * 25, sw, 24), 0.02); board.Put(new Rect(sx + 4, PadY + 152, sw - 8, 62), 0.05); } else { basePill.Hide(); board.Hide(); }

            if (graph) plot.Put(new Rect(PadX - Wide + In, PadY + In, Paper - Gap, PadH - In * 2), 0.03); else plot.Hide();
            for (int i = 0; i < 4; i++)
                if (graph && i < plot.Curves.Count)
                {
                    curves[i].Sub = plot.Curves[i].Text; AutomationProperties.SetName(curves[i], "Change " + plot.Curves[i].Text); AutomationProperties.SetName(drops[i], "Remove " + plot.Curves[i].Text);
                    curves[i].Put(new Rect(sx, PadY + 49 + i * 33, sw - 32, 31)); drops[i].Put(new Rect(sx + sw - 30, PadY + 50 + i * 33, 28, 28));
                }
                else { curves[i].Hide(); drops[i].Hide(); }

            PlaceDates(dates, sx, sw);

            bool conv = Mode == Converter;
            string head = ModeNames[Mode];
            if (conv && all[family].IsMoney && Rates.Day != null) head = Rates.Day.Value.ToString("d MMM", CultureInfo.InvariantCulture) + " · exchangerate-api.com";
            if (Mode > 0) { title.Label = head; title.Put(new Rect(sx + 4, PadY + 14, sw - 8, 32), 0.04); } else title.Hide();
            for (int i = 0; i < all.Length; i++)
                if (conv) { families[i].Put(FamilyCell(sx, sw, i), 0.02 + 0.012 * (3 - i % 4)); families[i].On = i == family; } else families[i].Hide();
            if (conv) { familyPill.Put(FamilyCell(sx, sw, family), 0.02); swap.Put(new Rect(sx + sw / 2 - 16, PadY + 176, 32, 28), 0.06); } else { familyPill.Hide(); swap.Hide(); }
            Family fam = all[family];
            double uy = PadY + 206, uh = PadH - 206 - In, half = (sw - 10) / 2;
            for (int i = 0; i < 7; i++)
                foreach (bool from in new[] { true, false })
                {
                    Key k = (from ? fromUnits : toUnits)[i];
                    int n = i + (from ? fromTop : toTop);
                    if (!conv || n >= fam.Units.Length) { k.Hide(); continue; }
                    k.Label = fam.Units[n].Sign; k.Sub = fam.Units[n].Name;
                    AutomationProperties.SetName(k, (from ? "From " : "To ") + fam.Units[n].Name);
                    k.On = n == (from ? fam.From : fam.To);
                    k.Put(Cell(from ? sx : sx + half + 10, uy, half, uh, 1, 7, i, 4), 0.03 + 0.016 * i);
                }
            PlaceEnd(conv, fromPill, fromBar, fam.From - fromTop, fromTop, fam.Units.Length, sx, uy, half, uh);
            PlaceEnd(conv, toPill, toBar, fam.To - toTop, toTop, fam.Units.Length, sx + half + 10, uy, half, uh);

            double room = (Mode == 1 ? PadW + Side : PadW) - 44;
            foreach (Line n in new[] { above, main, below }) n.Resize(PadX + PadW - 22, n == above && newer != null ? PadW - 44 - 130 : room, first);
            if (newer != null) { notice.Label = updating ? "Updating…" : "Update to " + newer.Name; notice.ToolTip = "Downloads Calcmar " + newer.Name + " from GitHub and restarts"; notice.Off = updating; AutomationProperties.SetName(notice, notice.Label); notice.Put(new Rect(PadX + In, PadY + 56, 122, 26), 0.1); } else notice.Hide();

            double lx = PadX + PadW;
            if (LogOpen) { logTitle.Put(new Rect(lx + 6, PadY + 14, 90, 32), 0.05); logClear.Put(new Rect(r - In - 86, PadY + 16, 28, 28), 0.05); } else { logTitle.Hide(); logClear.Hide(); }
            double tw = Log - In - 2;
            if (ThemesOpen) { themeTitle.Put(new Rect(lx + 6, PadY + 14, 90, 32), 0.05); shadeWell.Put(new Rect(lx, PadY + 56, tw, 34), 0.04); shadePill.Put(new Rect(lx + 3 + (themeChoice == 1 ? 0 : themeChoice == 0 ? 1 : 2) * (tw - 6) / 3, PadY + 59, (tw - 6) / 3, 28), 0.05); themePill.Put(new Rect(lx, PadY + 104 + Look.Theme * 44, tw, 40), 0.05); }
            else { themeTitle.Hide(); shadeWell.Hide(); shadePill.Hide(); themePill.Hide(); }
            updateKey.Sub = checks ? "On" : "Off"; AutomationProperties.SetName(updateKey, "Check for updates, " + (checks ? "on" : "off"));
            if (ThemesOpen) updateKey.Put(new Rect(lx, PadY + 104 + themes.Count * 44 + 14, tw, 40), 0.2); else updateKey.Hide();
            for (int i = 0; i < 3; i++) if (ThemesOpen) { shades[i].Put(new Rect(lx + 3 + i * (tw - 6) / 3, PadY + 59, (tw - 6) / 3, 28), 0.05); shades[i].On = i == (themeChoice == 1 ? 0 : themeChoice == 0 ? 1 : 2); } else shades[i].Hide();
            for (int i = 0; i < themes.Count; i++) if (ThemesOpen) { themes[i].Put(new Rect(lx, PadY + 104 + i * 44, tw, 40), 0.05 + 0.02 * i); themes[i].On = i == Look.Theme; } else themes[i].Hide();
            Clock.Wake(this);
        }

        Rect FamilyCell(double sx, double sw, int i)
        {
            Rect r = Cell(sx - 4, PadY + 48, sw + 8, 126, 4, 4, i, 2);
            if (all[i].IsMoney) r.Width += 22;      // alone in its row, and a long word
            return r;
        }
        /// <summary>The mark on the chosen unit, and a bar beside a list that is longer than what is seen of it.</summary>
        static void PlaceEnd(bool shown, Pill pill, Pill bar, int row, int top, int count, double x, double y, double w, double h)
        {
            if (shown && row >= 0 && row < 7) pill.Put(Cell(x, y, w, h, 1, 7, row, 4), 0.04); else pill.Hide();
            if (shown && count > 7) bar.Put(new Rect(x + w + 1, y + h * top / count, 3, h * 7 / count), 0.06); else bar.Hide();
        }
        void PlaceDates(bool shown, double sx, double sw)
        {
            if (!shown)
            {
                foreach (var list in new[] { dayKeys, weekdays, turns }) foreach (Key k in list) k.Hide();
                fromDay.Hide(); toDay.Hide(); month.Hide(); today.Hide(); endPill.Hide(); dayPill.Hide();
                return;
            }
            fromDay.Sub = Say(from); toDay.Sub = Say(to); fromDay.On = !pickTo; toDay.On = pickTo;
            AutomationProperties.SetName(fromDay, "From " + Say(from)); AutomationProperties.SetName(toDay, "To " + Say(to));
            fromDay.Put(new Rect(sx, PadY + 52, sw, 34), 0.02); toDay.Put(new Rect(sx, PadY + 90, sw, 34), 0.03);
            endPill.Put(new Rect(sx, PadY + (pickTo ? 90 : 52), sw, 34), 0.02);
            for (int i = 0; i < 4; i++) turns[i].Put(new Rect(i < 2 ? sx + i * 28 : sx + sw - (4 - i) * 28, PadY + 138, 28, 28), 0.03);
            month.Label = page.ToString("MMMM yyyy", CultureInfo.InvariantCulture); month.Put(new Rect(sx + 56, PadY + 138, sw - 112, 28), 0.03);
            int start = (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
            var one = new DateTime(page.Year, page.Month, 1); int lead = ((int)one.DayOfWeek - start + 7) % 7, count = DateTime.DaysInMonth(page.Year, page.Month);
            DateTime chosen = pickTo ? to : from; bool marked = false;
            for (int i = 0; i < 7; i++) { weekdays[i].Label = ((DayOfWeek)((start + i) % 7)).ToString().Substring(0, 2); weekdays[i].Put(Cell(sx, PadY + 170, sw, 24, 7, 1, i, 2), 0.03); }
            for (int i = 0; i < 42; i++)
            {
                Key k = dayKeys[i]; int n = i - lead;
                if (n < 0 || n >= count) { k.Hide(); k.On = false; continue; }
                DateTime d = one.AddDays(n); Rect r = Cell(sx, PadY + 198, sw, 6 * 40, 7, 6, i, 2);
                k.Tag = d; k.Label = (n + 1).ToString(); AutomationProperties.SetName(k, Say(d)); k.On = d == chosen;
                k.Put(r, 0.02 + 0.004 * i);
                if (k.On) { dayPill.Put(r, 0.03); marked = true; }
            }
            if (!marked) dayPill.Hide();
            today.Put(new Rect(sx, PadY + PadH - In - 52, sw, 52), 0.06);
        }

        void FillLog()
        {
            if (LogOpen && sums.History.Count == 0) logEmpty.Put(new Rect(PadX + PadW + 6, PadY + 60, 180, 30), 0.1); else logEmpty.Hide();
            // Rows belong to entries, so an old one slides down when a new one arrives.
            var keep = new List<Key>();
            for (int i = 0; i < sums.History.Count; i++)
            {
                Entry e = sums.History[i];
                Key k = entries.Find(x => x.Tag == e);
                if (k == null)
                {
                    k = new Key(Kind.Row, sums.Show(e.Value), e.Expr + " = " + sums.Show(e.Value)) { Tag = e, Sub = e.Expr };
                    k.Click += (a, b) => { copied = false; if (Mode == Programmer) { if (e.Value.Wide || !Bits.Insert(e.Value.M)) main.Shake(); } else Calc.Insert(e.Value); Refresh(); };
                    log.Children.Add(k);
                }
                if (LogOpen) k.Put(new Rect(8, i * 62, Log - In - 2, 56), k.Place.Shown ? 0 : i == 0 && entries.Count > 0 && entries[0].Place.Shown ? 0.08 : Math.Min(0.25, 0.06 + 0.025 * i)); else k.Hide();
                keep.Add(k);
            }
            foreach (Key k in entries) if (!keep.Contains(k)) { k.Hide(); if (sums.History.Count > 0) log.Children.Remove(k); }
            if (sums.History.Count == 0) foreach (Key k in entries) { Key gone = k; Later(400, () => log.Children.Remove(gone)); }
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
            if (still && p.Y > PadY + 84 && p.Y < PadY + 184 && p.X > (Mode == 1 ? left.X : PadX) && p.X < PadX + PadW) CopyResult();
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
                    case System.Windows.Input.Key.L: SetShade(Look.Light.Target > 0.5 ? 0 : 1); themeKey.Flash(); return;
                    case System.Windows.Input.Key.T: Tap(pinKey); return;
                    case System.Windows.Input.Key.W: Leave(); return;
                    case System.Windows.Input.Key.D1: case System.Windows.Input.Key.NumPad1: SetMode(0); return;
                    case System.Windows.Input.Key.D2: case System.Windows.Input.Key.NumPad2: SetMode(1); return;
                    case System.Windows.Input.Key.D3: case System.Windows.Input.Key.NumPad3: SetMode(2); return;
                    case System.Windows.Input.Key.D4: case System.Windows.Input.Key.NumPad4: SetMode(3); return;
                    case System.Windows.Input.Key.D5: case System.Windows.Input.Key.NumPad5: SetMode(4); return;
                    case System.Windows.Input.Key.D6: case System.Windows.Input.Key.NumPad6: SetMode(5); return;
                    case System.Windows.Input.Key.M: Tap(memory[4]); return;
                    case System.Windows.Input.Key.P: Tap(memory[2]); return;
                    case System.Windows.Input.Key.Q: Tap(memory[3]); return;
                    case System.Windows.Input.Key.R: Tap(memory[1]); return;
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
        static void Tap(Key k) { if (k.Off) return; k.Flash(); k.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); }
        public void Use(string cmd)
        {
            foreach (var list in new[] { science, extra, hex }) foreach (Key k in list) if (k.Cmd == cmd && k.Place.Shown) k.Flash();
            if (cmd == "x" && variable.Place.Shown) variable.Flash();
            foreach (Key k in pad) if (k.Cmd == cmd) k.Flash();
            Do(cmd);
        }
        public void Typed(object s, TextCompositionEventArgs e)
        {
            foreach (char c in e.Text ?? "")
            {
                if (c == ' ' || char.IsControl(c)) continue;
                e.Handled = true;
                if (Mode == Graph && (c == 'x' || c == 'X')) { Use("x"); continue; }
                if (Mode == Programmer)
                {
                    char u = char.ToUpperInvariant(c); int at = "&|^~<>".IndexOf(c);
                    if (u >= 'A' && u <= 'F') Use("h" + u);
                    else if (at >= 0) Use(new[] { "AND", "OR", "XOR", "NOT", "LSH", "RSH" }[at]);
                    else if ("0123456789+-*/%()=".IndexOf(c) >= 0) Use(c.ToString());
                    continue;
                }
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

        static string SettingsFile { get { return Kept.In("settings.txt"); } }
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
                    if (kv[0] == "left") { kv[0] = "pad"; v += Margin0 + Side; }      // written by 1.0, which was narrower
                    if (kv[0] == "pad") v -= PadX;
                    if (kv[0] == "pad" && v + PadX > SystemParameters.VirtualScreenLeft - 50 && v + PadX + 100 < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth) Left = v;
                    if (kv[0] == "top" && v + PadY > SystemParameters.VirtualScreenTop - 20 && v + PadY + 100 < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight) Top = v;
                    if (kv[0] == "light") themeChoice = v > 0.5 ? 1 : 0;
                    if (kv[0] == "updates") checks = v > 0.5;
                    if (kv[0] == "colours") Look.Theme = (int)Math.Max(0, Math.Min(Look.Themes.Length - 1, v));
                    if (kv[0] == "mode") Mode = (int)Math.Max(0, Math.Min(5, v));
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
                var lines = new List<string> { "mode=" + Mode, "colours=" + Look.Theme, "updates=" + (checks ? 1 : 0) };
                if (!b.IsEmpty) { lines.Add("pad=" + (b.Left + PadX).ToString(inv)); lines.Add("top=" + b.Top.ToString(inv)); }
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
            Kept.FromGlide();
            var app = new Application();
            var w = new Shell();
#if DEV
            if (args.Length == 2 && args[0] == "--page") Page.Plan(w, args[1]);
            if (args.Length == 2 && args[0] == "--update") Shots.Update(w, args[1]);
            if (args.Length == 2 && args[0] == "--check") Shots.Check(w, args[1]);
            if (args.Length == 2 && args[0] == "--time") Shots.Time(w, args[1]);
            if (args.Length >= 2 && args[0] == "--shots") { if (args.Length > 2) { Look.Theme = 0; Look.LoadWallpaper(args[2]); } Shots.Plan(w, args[1]); }
#endif
            app.Run(w);
        }
    }
}

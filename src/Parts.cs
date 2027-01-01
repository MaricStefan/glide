// The pieces the window is made of: glass, keys, selections, and text whose characters move.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Calcmar
{
    /// <summary>Outlines of characters, drawn once and kept, so they can grow and move smoothly.</summary>
    public class Face
    {
        public class Shape { public Geometry G; public double Width; }
        readonly Dictionary<string, Shape> known = new Dictionary<string, Shape>();
        readonly Typeface face; public readonly double Size, Height;

        Face(FontFamily f, FontWeight w, double size) { face = new Typeface(f, FontStyles.Normal, w, FontStretches.Normal); Size = size; Height = Make("0").Height; }
        FormattedText Make(string s)
        {
#pragma warning disable 618
            return new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, Size, Brushes.Black);
#pragma warning restore 618
        }
        public Shape this[string s]
        {
            get
            {
                Shape g;
                if (known.TryGetValue(s, out g)) return g;
                if (known.Count > 600) known.Clear();
                var t = Make(s);
                g = new Shape { G = t.BuildGeometry(new Point(0, 0)), Width = t.WidthIncludingTrailingWhitespace };
                g.G.Freeze();
                return known[s] = g;
            }
        }
        static readonly Dictionary<string, Face> faces = new Dictionary<string, Face>();
        public static Face Of(FontFamily f, FontWeight w, double size)
        {
            string k = f.Source + w + size;
            Face r;
            return faces.TryGetValue(k, out r) ? r : faces[k] = new Face(f, w, size);
        }
        /// <summary>As much of it as fits.</summary>
        public Shape Fit(string s, double width)
        {
            Shape g = this[s];
            if (g.Width <= width) return g;
            while (s.Length > 1 && this[s + "…"].Width > width) s = s.Substring(0, s.Length - 1);
            return this[s + "…"];
        }
    }

    public class Glass : FrameworkElement
    {
        public const double Radius = 26, Reach = 34;
        public Rect Shape;
        /// <summary>Where the wallpaper is, seen from this window.</summary>
        readonly ImageBrush back = new ImageBrush { Stretch = Stretch.UniformToFill, ViewportUnits = BrushMappingMode.Absolute };
        public Glass() { RenderOptions.SetBitmapScalingMode(back, BitmapScalingMode.HighQuality); }
        public void Behind(Rect screen) { if (back.ImageSource != Look.Wallpaper) back.ImageSource = Look.Wallpaper; back.Viewport = screen; }

        protected override void OnRender(DrawingContext dc)
        {
            if (Shape.Width < 1) return;
            // A wide soft shadow and a tight one, from rings that get denser towards the glass.
            double strength = 1 - 0.45 * Look.Light.X;
            const int Rings = 17;
            for (int i = 0; i < Rings; i++)
            {
                double near = (double)i / (Rings - 1), grow = Reach * (1 - near) * 0.9;
                var r = Rect.Inflate(Shape, grow, grow); r.Offset(0, 4 * (1 - near));
                dc.DrawRoundedRectangle(Look.Brush(Color.FromArgb((byte)Math.Max(1, (1.5 + 9 * near * near) * strength), 0, 0, 0)), null, r, Radius + grow, Radius + grow);
            }
            dc.DrawRoundedRectangle(back, null, Shape, Radius, Radius);
            dc.DrawRoundedRectangle(Look.Brush(Look.Tint), null, Shape, Radius, Radius);
            Color glow = Look.Glow;
            var spot = new Point(Shape.Right - 60, Shape.Top);
            var sheen = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, Center = spot, GradientOrigin = spot, RadiusX = 460, RadiusY = 420 };
            sheen.GradientStops.Add(new GradientStop(glow, 0)); sheen.GradientStops.Add(new GradientStop(Look.Fade(glow, 0.35), 0.5)); sheen.GradientStops.Add(new GradientStop(Look.Fade(glow, 0), 1));
            sheen.Freeze();
            dc.DrawRoundedRectangle(sheen, null, Shape, Radius, Radius);
            var pen = new Pen(Look.Brush(Look.Rim), 1); pen.Freeze();
            dc.DrawRoundedRectangle(null, pen, Rect.Inflate(Shape, -0.5, -0.5), Radius - 0.5, Radius - 0.5);
        }
    }

    /// <summary>A place on springs: position, size, scale and opacity.</summary>
    public class Placed
    {
        public readonly Spring X = new Spring(0), Y = new Spring(0), W = new Spring(0), H = new Spring(0), Scale = new Spring(1), Alpha = new Spring(0);
        public bool Shown;
        readonly MatrixTransform at = new MatrixTransform();
        readonly FrameworkElement el;
        public Placed(FrameworkElement e) { el = e; e.RenderTransform = at; e.Visibility = Visibility.Collapsed; }

        /// <summary>Go there, or if not on screen yet, appear there.</summary>
        public void Put(Rect r, double wait = 0)
        {
            if (!Shown)
            {
                Shown = true;
                if (Alpha.X < 0.02) { X.Set(r.X); Y.Set(r.Y); W.Set(r.Width); H.Set(r.Height); Scale.Set(Spring.Still ? 1 : 0.55); }
                Scale.Go(1, Feel.Bounce, wait);
                Alpha.Go(1, Feel.Touch, wait);
                wait = 0;
            }
            X.Go(r.X, Feel.Panel, wait); Y.Go(r.Y, Feel.Panel, wait); W.Go(r.Width, Feel.Panel, wait); H.Go(r.Height, Feel.Panel, wait);
            Step(0);
        }
        public void Hide(double wait = 0)
        {
            if (!Shown) return;
            Shown = false;
            Scale.Go(0.7, Feel.Retreat, wait); Alpha.Go(0, Feel.Touch, wait);
            Step(0);
        }
        public bool Step(double dt)
        {
            bool m = X.Step(dt) | Y.Step(dt) | W.Step(dt) | H.Step(dt) | Scale.Step(dt) | Alpha.Step(dt);
            double w = Math.Max(1, W.X), h = Math.Max(1, H.X), s = Math.Max(0, Scale.X);
            if (el.Width != w) el.Width = w;
            if (el.Height != h) el.Height = h;
            at.Matrix = new Matrix(s, 0, 0, s, X.X + w / 2 * (1 - s), Y.X + h / 2 * (1 - s));
            el.Opacity = Math.Max(0, Math.Min(1, Alpha.X));
            el.IsHitTestVisible = Shown;
            var v = Shown || Alpha.X > 0.01 ? Visibility.Visible : Visibility.Collapsed;
            if (el.Visibility != v) el.Visibility = v;
            return m;
        }
    }

    public enum Kind { Digit, Tool, Operator, Main, Icon, Tab, Choice, Row, Label, Small, Base, Notice }

    /// <summary>A button that gives way when pressed, hops back, and lights up from the point that was touched.</summary>
    public class Key : Button, IMoves
    {
        public readonly Placed Place;
        public Kind Kind; public string Cmd, Hint;
        string label, sub; bool on, down, viaKeyboard, off;
        public Func<Color> Dot; public double DotSize = 4;      // a colour of its own
        readonly Spring over = new Spring(0), lit = new Spring(0), press = new Spring(1);
        double bloom = 1; Point from;

        public Key(Kind kind, string text, string name, string cmd = null)
        {
            Kind = kind; label = text; Cmd = cmd;
            OverridesDefaultStyle = true; FocusVisualStyle = null; Template = null;
            AutomationProperties.SetName(this, name);
            Cursor = Cursors.Arrow;
            if (Still) { Focusable = false; IsHitTestVisible = false; }
            Place = new Placed(this);
        }
        bool Still { get { return Kind == Kind.Label || Kind == Kind.Small; } }
        /// <summary>There, but of no use at the moment.</summary>
        public bool Off { get { return off; } set { if (off == value) return; off = value; IsEnabled = !value; over.Set(0); InvalidateVisual(); } }
        public string Label { get { return label; } set { if (label == value) return; label = value; InvalidateVisual(); } }
        public string Sub { get { return sub; } set { sub = value; InvalidateVisual(); } }
        public bool On { get { return on; } set { if (on == value) return; on = value; lit.Go(on ? 1 : 0, Feel.Touch); Clock.Wake(this); InvalidateVisual(); } }
        public void Put(Rect r, double wait = 0) { Place.Put(r, wait); Clock.Wake(this); }
        public void Hide(double wait = 0) { Place.Hide(wait); Clock.Wake(this); }

        public bool Tick(double dt)
        {
            bool colours = over.Step(dt) | lit.Step(dt) | press.Step(dt);
            if (bloom < 1) { bloom = Math.Min(1, bloom + dt / 0.42); colours = true; }
            bool m = Place.Step(dt);
            if (Still) IsHitTestVisible = false;
            if (colours) InvalidateVisual();
            return m || colours;
        }

        void Bloom(Point p) { if (Spring.Still) return; from = p; bloom = 0; }
        /// <summary>The same movement when the key is used from the keyboard.</summary>
        public void Flash()
        {
            Bloom(new Point(ActualWidth / 2, ActualHeight / 2));
            press.Kick(-3.2, Feel.Bounce);
            Clock.Wake(this);
        }
        void Press(bool now)
        {
            down = now;
            if (now) press.Go(0.9, Feel.Touch); else press.Go(over.Target > 0 && Lifts ? 1.035 : 1, Feel.Bounce);
            Clock.Wake(this);
        }
        bool Lifts { get { return Kind != Kind.Row && Kind != Kind.Choice && Kind != Kind.Tab && Kind != Kind.Base; } }

        protected override void OnMouseEnter(MouseEventArgs e) { over.Go(1, Feel.Touch); if (!down) press.Go(Lifts ? 1.035 : 1, Feel.Follow); Clock.Wake(this); }
        protected override void OnMouseLeave(MouseEventArgs e) { over.Go(0, Feel.Touch); if (!down) press.Go(1, Feel.Follow); Clock.Wake(this); }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            e.Handled = true;
            CaptureMouse(); Bloom(e.GetPosition(this)); Press(true);
        }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (!down) return;
            e.Handled = true;
            Point p = e.GetPosition(this);
            Press(false); ReleaseMouseCapture();
            if (new Rect(-4, -4, ActualWidth + 8, ActualHeight + 8).Contains(p)) OnClick();
        }
        protected override void OnMouseMove(MouseEventArgs e) { }
        protected override void OnLostMouseCapture(MouseEventArgs e) { if (down) Press(false); }
        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) { viaKeyboard = true; BringIntoView(); InvalidateVisual(); }
        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) { viaKeyboard = false; InvalidateVisual(); }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight, k = press.X, r = Math.Min(h / 2, Kind == Kind.Row || Kind == Kind.Choice || Kind == Kind.Base ? 13 : Kind == Kind.Icon || Kind == Kind.Tab ? 12 : 18);
            var box = new Rect(0, 0, w, h);
            dc.PushTransform(new ScaleTransform(k, k, w / 2, h / 2));

            Color fill, ink = Look.Ink;
            switch (Kind)
            {
                case Kind.Digit: case Kind.Row: fill = Look.Mix(Look.Tile, Look.TileOver, over.X); break;
                case Kind.Tool: fill = Look.Mix(Look.Mix(Look.Well, Look.TileOver, over.X), Look.Accent, lit.X); ink = Look.Mix(ink, Look.OnAccent, lit.X); break;
                case Kind.Operator: fill = Look.Mix(Look.AccentTile, Look.AccentTileOver, over.X); break;
                case Kind.Main: case Kind.Notice: fill = Look.Mix(Look.Accent, Color.FromRgb(255, 255, 255), 0.14 * over.X); ink = Look.OnAccent; break;
                case Kind.Choice: case Kind.Base: fill = Look.Fade(Look.TileOver, over.X * 0.6 * (1 - lit.X)); ink = Look.Mix(ink, Look.OnAccent, lit.X); break;
                case Kind.Tab: fill = Look.Fade(Look.Tile, 0); ink = Look.Mix(Look.Soft, Look.Ink, Math.Max(over.X, lit.X)); break;
                default: fill = Look.Fade(Look.TileOver, over.X); ink = Look.Mix(Look.Mix(Look.Soft, Look.Ink, over.X), Look.Accent, lit.X); break;
            }
            if (off) ink = Look.Fade(ink, 0.28);
            // Fully clear would let the pointer fall through a layered window.
            dc.DrawRoundedRectangle(Look.Brush(fill), null, box, r, r);

            if (bloom < 1)
            {
                double ease = 1 - Math.Pow(1 - bloom, 3), size = 12 + ease * Math.Sqrt(w * w + h * h);
                Color c = Kind == Kind.Main ? Color.FromRgb(255, 255, 255) : Look.Mix(Look.Accent, Color.FromRgb(255, 255, 255), 0.35 * (1 - Look.Light.X));
                var g = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, Center = from, GradientOrigin = from, RadiusX = size, RadiusY = size };
                double a = (1 - bloom) * 0.6;
                g.GradientStops.Add(new GradientStop(Look.Fade(c, a), 0));
                g.GradientStops.Add(new GradientStop(Look.Fade(c, a * 0.7), 0.6));
                g.GradientStops.Add(new GradientStop(Look.Fade(c, 0), 1));
                dc.DrawRoundedRectangle(g, null, box, r, r);
            }
            if (viaKeyboard)
            {
                var pen = new Pen(Look.Brush(Kind == Kind.Main || on ? Look.Ink : Look.Accent), 2);
                dc.DrawRoundedRectangle(null, pen, Rect.Inflate(box, -1, -1), r - 1, r - 1);
            }

            if (Kind == Kind.Row && sub != null)
            {
                Text(dc, Face.Of(Look.Small, FontWeights.Normal, 12.5), sub, Look.Soft, 14, h * 0.31, w - 28, 0);
                Text(dc, Face.Of(Look.Font, FontWeights.SemiBold, 17), label, ink, 14, h * 0.67, w - 28, 0);
            }
            else if (Kind == Kind.Choice && sub != null)
            {
                Text(dc, Face.Of(Look.Font, FontWeights.SemiBold, 15), label, ink, 12, h * 0.33, w - 20, 0);
                Text(dc, Face.Of(Look.Small, FontWeights.Normal, 11.5), sub, Look.Mix(Look.Soft, Look.OnAccent, lit.X), 12, h * 0.71, w - 20, 0);
            }
            else if (Kind == Kind.Base)
            {
                double x = 12;
                if (Dot != null) { dc.DrawEllipse(Look.Brush(Dot()), DotSize > 4 ? new Pen(Look.Brush(Look.Mix(Look.Rim, Look.OnAccent, lit.X)), 1.5) : null, new Point(12 + DotSize, h / 2), DotSize, DotSize); x = 20 + DotSize * 2; }
                Face f = Face.Of(Look.Font, FontWeights.SemiBold, 13); double took = label.Length == 0 ? 0 : f[label].Width + 10;
                if (took > 0) Text(dc, f, label, ink, x, h / 2, took, 0);
                Text(dc, Face.Of(Look.Small, FontWeights.Normal, 13), sub ?? "", ink, x + took, h / 2, w - x - took - 12, Dot != null ? 0 : 1);
            }
            else if (Kind == Kind.Small) Text(dc, Face.Of(Look.Small, FontWeights.Normal, 12), label, Look.Soft, 0, h / 2, w, 0.5);
            else if (Kind == Kind.Label) Text(dc, Face.Of(Look.Font, FontWeights.SemiBold, 14), label, Look.Ink, 0, h / 2, w, 0);
            else
            {
                bool icon = label.Length == 1 && label[0] >= '\uE000' && label[0] <= '\uF8FF';
                double size = icon ? (Kind == Kind.Icon ? 14 : Kind == Kind.Tab ? 15 : 18) : Kind == Kind.Icon ? 13 : Kind == Kind.Digit ? 23 : Kind == Kind.Tool ? 17 : Kind == Kind.Notice ? 12.5 : Kind == Kind.Tab || Kind == Kind.Choice ? 13 : 26;
                Text(dc, Face.Of(icon ? Look.Icons : Look.Font, icon ? FontWeights.Normal : Kind == Kind.Operator || Kind == Kind.Main ? FontWeights.Normal : FontWeights.SemiBold, size), label, ink, 0, h / 2, w, 0.5);
            }
            dc.Pop();
        }
        static void Text(DrawingContext dc, Face f, string s, Color c, double x, double middle, double width, double align)
        {
            var g = f.Fit(s, width);
            dc.PushTransform(new TranslateTransform(x + (width - g.Width) * align, middle - f.Height / 2));
            dc.DrawGeometry(Look.Brush(c), null, g.G);
            dc.Pop();
        }
    }

    /// <summary>What marks the chosen one of several, gliding from one to the next.</summary>
    public class Pill : FrameworkElement, IMoves
    {
        public readonly Placed Place; public Func<Color> Fill; public double Round = 12;
        public Pill(Func<Color> fill) { Fill = fill; Place = new Placed(this); }
        public void Put(Rect r, double wait = 0)
        {
            bool was = Place.Shown;
            Place.Put(r, wait);
            if (was) { Place.X.Go(r.X, Feel.Follow); Place.Y.Go(r.Y, Feel.Follow); Place.W.Go(r.Width, Feel.Follow); }
            Clock.Wake(this);
        }
        public void Hide() { Place.Hide(); Clock.Wake(this); }
        public bool Tick(double dt) { bool m = Place.Step(dt); IsHitTestVisible = false; return m; }
        protected override void OnRender(DrawingContext dc) { dc.DrawRoundedRectangle(Look.Brush(Fill()), null, new Rect(0, 0, ActualWidth, ActualHeight), Round, Round); }
    }

    /// <summary>A line of text, held at its right end, in which every character has a life of its own.</summary>
    public class Line : FrameworkElement, IMoves
    {
        class Glyph { public string S; public bool Going; public Spring X = new Spring(0), Y = new Spring(0), Scale = new Spring(1), A = new Spring(1); }
        readonly List<Glyph> glyphs = new List<Glyph>();
        readonly Face face; readonly double smallest;
        readonly Spring size = new Spring(1), dx = new Spring(0), dy = new Spring(0), grow = new Spring(1), alpha = new Spring(1);
        public readonly Spring Right = new Spring(0), Room = new Spring(100);
        public Func<Color> Ink; public double Top;
        string text = "";
        public string Text { get { return text; } }

        public Line(FontWeight w, double fontSize, double min, Func<Color> ink)
        {
            face = Face.Of(Look.Font, w, fontSize); smallest = min / fontSize; Ink = ink; IsHitTestVisible = false;
        }
        double Middle { get { return Top + face.Height / 2; } }

        public void Resize(double right, double room, bool now)
        {
            if (now) { Right.Set(right); Room.Set(room); } else { Right.Go(right, Feel.Panel); Room.Go(room, Feel.Panel); }
            Fit(now); Clock.Wake(this);
        }
        /// <summary>Operators get some air on both sides.</summary>
        double Air(string c) { return c == "+" || c == "−" || c == "×" || c == "÷" ? face.Size * 0.13 : 0; }
        double Advance(string c) { return face[c].Width + 2 * Air(c); }
        double Width1(string s) { double w = 0; foreach (char c in s) w += Advance(c.ToString()); return w; }
        void Fit(bool now)
        {
            double k = Math.Max(smallest, Math.Min(1, Room.Target / Math.Max(1, Width1(text))));
            if (now) size.Set(k); else size.Go(k, Feel.Follow);
        }

        public void Set(string s)
        {
            if (s == text) return;
            var live = glyphs.FindAll(g => !g.Going);
            bool[] keepOld; int[] match; Common(text, s, out keepOld, out match);
            double w = Width1(s), x = -w; int fresh = 0;
            for (int i = 0; i < live.Count; i++)
                if (!keepOld[i])
                {
                    live[i].Going = true;
                    live[i].A.Go(0, new Feel(45, 1)); live[i].Scale.Go(0.5, Feel.Retreat); live[i].Y.Go(face.Size * 0.18, Feel.Retreat);
                }
            var next = new List<Glyph>();
            for (int i = 0; i < s.Length; i++)
            {
                string c = s[i].ToString();
                Glyph g;
                if (match[i] >= 0) { g = live[match[i]]; g.X.Go(x, Feel.Follow); }
                else
                {
                    g = new Glyph { S = c };
                    double wait = Math.Min(0.12, 0.014 * fresh++);
                    g.X.Set(x); g.Y.Set(face.Size * 0.42); g.Scale.Set(0.5); g.A.Set(0);
                    g.Y.Go(0, Feel.Bounce, wait); g.Scale.Go(1, Feel.Bounce, wait); g.A.Go(1, new Feel(40, 1), wait);
                }
                next.Add(g);
                x += Advance(c);
            }
            glyphs.RemoveAll(g => !g.Going);
            glyphs.AddRange(next);
            text = s;
            Fit(false);
            var peer = UIElementAutomationPeer.FromElement(this);
            if (peer != null) peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
            Clock.Wake(this);
        }

        /// <summary>The text comes from another line: it starts there, in that size, and flies here.</summary>
        public void Fly(string s, Line origin)
        {
            glyphs.Clear();
            double x = -Width1(s);
            foreach (char c in s) { var g = new Glyph { S = c.ToString() }; g.X.Set(x); x += Advance(g.S); glyphs.Add(g); }
            text = s; Fit(true);
            if (Spring.Still) { Clock.Wake(this); return; }
            dx.Set(0); dy.Set(origin.Middle - Middle); grow.Set(origin.face.Size * origin.size.X / (face.Size * size.X)); alpha.Set(0.5);
            dy.Go(0, Feel.Panel); grow.Go(1, Feel.Panel); alpha.Go(1, Feel.Touch);
            Clock.Wake(this);
        }
        public void Shake() { dx.Kick(640, Feel.Shake); Clock.Wake(this); }
        public void Pulse() { grow.Kick(-1.6, Feel.Bounce); Clock.Wake(this); }

        /// <summary>Longest common part, so that characters that stay are the same ones as before.</summary>
        static void Common(string a, string b, out bool[] keep, out int[] match)
        {
            int n = a.Length, m = b.Length;
            keep = new bool[n]; match = new int[m];
            for (int k = 0; k < m; k++) match[k] = -1;
            var t = new int[n + 1, m + 1];
            for (int p = n - 1; p >= 0; p--) for (int q = m - 1; q >= 0; q--)
                t[p, q] = a[p] == b[q] ? t[p + 1, q + 1] + 1 : Math.Max(t[p + 1, q], t[p, q + 1]);
            for (int p = 0, q = 0; p < n && q < m; )
                if (a[p] == b[q]) { keep[p] = true; match[q] = p; p++; q++; }
                else if (t[p + 1, q] >= t[p, q + 1]) p++; else q++;
        }

        public bool Tick(double dt)
        {
            bool m = size.Step(dt) | dx.Step(dt) | dy.Step(dt) | grow.Step(dt) | alpha.Step(dt) | Right.Step(dt) | Room.Step(dt);
            foreach (Glyph g in glyphs) m |= g.X.Step(dt) | g.Y.Step(dt) | g.Scale.Step(dt) | g.A.Step(dt);
            glyphs.RemoveAll(g => g.Going && g.A.X < 0.02);
            InvalidateVisual();
            return m;
        }
        protected override void OnRender(DrawingContext dc)
        {
            double k = size.X * grow.X, mid = face.Height / 2;
            // Room for a bounce, but not for a sum that is wider than the glass.
            dc.PushClip(new RectangleGeometry(new Rect(Right.X - Room.X - 8, Top - 60, Room.X + 24, face.Height + 160)));
            dc.PushTransform(new MatrixTransform(k, 0, 0, k, Right.X + dx.X, Middle + dy.X - mid * k));
            Color ink = Ink();
            foreach (Glyph g in glyphs)
            {
                var s = face[g.S]; double z = Math.Max(0, g.Scale.X);
                dc.PushTransform(new MatrixTransform(z, 0, 0, z, g.X.X + Air(g.S) + s.Width / 2 * (1 - z), g.Y.X + mid * (1 - z)));
                dc.DrawGeometry(Look.Brush(Look.Fade(ink, g.A.X * alpha.X)), null, s.G);
                dc.Pop();
            }
            dc.Pop(); dc.Pop();
        }
        protected override AutomationPeer OnCreateAutomationPeer() { return new Peer(this); }
        class Peer : FrameworkElementAutomationPeer
        {
            public Peer(Line l) : base(l) { }
            protected override string GetNameCore() { return ((Line)Owner).text; }
            protected override AutomationControlType GetAutomationControlTypeCore() { return AutomationControlType.Text; }
            protected override bool IsControlElementCore() { return true; }
        }
    }
}

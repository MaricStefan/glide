// The two pieces that are pictures rather than keys: the graph, and the bits of a number.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;

namespace Calcmar
{
    public class Curve { public string Text; public List<Tok> Toks; public Func<double, double> F; }

    /// <summary>Curves on squared paper. Drag moves it, the wheel zooms, a double click goes back to the middle.</summary>
    public class Plot : FrameworkElement, IMoves
    {
        const double Start = 3.6;                    // e^3.6 is about 36 pixels for 1
        public readonly Placed Place;
        public readonly List<Curve> Curves = new List<Curve>();
        public Curve Typing;
        readonly Spring cx = new Spring(0), cy = new Spring(0), zoom = new Spring(Start);
        Point? grab, over; double grabX, grabY;

        public Plot() { Place = new Placed(this); ClipToBounds = true; AutomationProperties.SetName(this, "Graph"); }
        public void Put(Rect r, double wait = 0) { Place.Put(r, wait); Clock.Wake(this); }
        public void Hide() { Place.Hide(); Clock.Wake(this); }
        public bool Tick(double dt)
        {
            bool view = cx.Step(dt) | cy.Step(dt) | zoom.Step(dt);
            if (view) InvalidateVisual();
            return Place.Step(dt) || view;
        }

        /// <summary>One colour for each place in the list.</summary>
        public static Color Ink(int i)
        {
            Color[] dark = { Color.FromRgb(255, 159, 90), Color.FromRgb(82, 216, 178), Color.FromRgb(255, 126, 182), Color.FromRgb(245, 214, 92) };
            Color[] light = { Color.FromRgb(196, 84, 10), Color.FromRgb(8, 126, 96), Color.FromRgb(190, 34, 108), Color.FromRgb(138, 104, 0) };
            return Look.Mix(dark[i % 4], light[i % 4], Look.Light.X);
        }

        double Unit { get { return Math.Exp(zoom.X); } }
        double ToX(double px) { return cx.X + (px - ActualWidth / 2) / Unit; }
        double ToPx(double x) { return ActualWidth / 2 + (x - cx.X) * Unit; }
        double ToPy(double y) { return ActualHeight / 2 - (y - cy.X) * Unit; }

        public void Home() { cx.Go(0, Feel.Follow); cy.Go(0, Feel.Follow); zoom.Go(Start, Feel.Follow); Clock.Wake(this); InvalidateVisual(); }
        public void Zoom(double by, Point at)
        {
            double was = Math.Exp(zoom.Target), to = Math.Max(-5, Math.Min(7.5, zoom.Target + by)), now = Math.Exp(to);
            double dx = at.X - ActualWidth / 2, dy = ActualHeight / 2 - at.Y;
            var f = new Feel(24, 1);
            // What is under the pointer stays there.
            cx.Go(cx.Target + dx / was - dx / now, f); cy.Go(cy.Target + dy / was - dy / now, f); zoom.Go(to, f);
            Clock.Wake(this); InvalidateVisual();
        }
        protected override void OnMouseWheel(MouseWheelEventArgs e) { e.Handled = true; Zoom(e.Delta / 120.0 * 0.22, e.GetPosition(this)); }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            e.Handled = true;
            if (e.ClickCount == 2) { Home(); return; }
            grab = e.GetPosition(this); cx.Set(cx.X); cy.Set(cy.X); zoom.Set(zoom.X); grabX = cx.X; grabY = cy.X;
            CaptureMouse();
        }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (grab == null) return; e.Handled = true; ReleaseMouseCapture(); }
        protected override void OnLostMouseCapture(MouseEventArgs e) { grab = null; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            Point p = e.GetPosition(this); over = p;
            if (grab != null) { cx.Set(grabX - (p.X - grab.Value.X) / Unit); cy.Set(grabY + (p.Y - grab.Value.Y) / Unit); }
            InvalidateVisual();
        }
        protected override void OnMouseLeave(MouseEventArgs e) { over = null; InvalidateVisual(); }

        static double Step(double least)
        {
            double p = Math.Pow(10, Math.Floor(Math.Log10(least))), n = least / p;
            return (n <= 1 ? 1 : n <= 2 ? 2 : n <= 5 ? 5 : 10) * p;
        }
        static string Say(double v, string f) { return v.ToString(f, CultureInfo.CurrentCulture).Replace("-", "−"); }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w < 40 || h < 40) return;
            var box = new RectangleGeometry(new Rect(0, 0, w, h), 18, 18);
            dc.PushClip(box);
            dc.DrawRectangle(Look.Brush(Look.Well), null, new Rect(0, 0, w, h));

            double u = Unit, step = Step(64 / u), left = ToX(0), right = ToX(w), top = cy.X + h / 2 / u, bottom = cy.X - h / 2 / u;
            var thin = new Pen(Look.Brush(Look.Fade(Look.Ink, 0.09)), 1); var axis = new Pen(Look.Brush(Look.Fade(Look.Ink, 0.45)), 1.2);
            Face small = Face.Of(Look.Small, FontWeights.Normal, 11);
            double ax = ToPx(0), ay = ToPy(0);
            for (double i = Math.Ceiling(left / step); i * step <= right; i++)
            {
                double x = ToPx(i * step);
                dc.DrawLine(i == 0 ? axis : thin, new Point(x, 0), new Point(x, h));
                if (i != 0) { var g = small[Say(i * step, "G6")]; Write(dc, g, Look.Soft, x - g.Width / 2, Math.Max(3, Math.Min(h - 19, ay + 3))); }
            }
            for (double i = Math.Ceiling(bottom / step); i * step <= top; i++)
            {
                double y = ToPy(i * step);
                dc.DrawLine(i == 0 ? axis : thin, new Point(0, y), new Point(w, y));
                if (i != 0) { var g = small[Say(i * step, "G6")]; Write(dc, g, Look.Soft, Math.Max(5, Math.Min(w - g.Width - 5, ax - g.Width - 5)), y - 8); }
            }

            for (int i = 0; i < Curves.Count; i++) Draw(dc, Curves[i], Ink(i), w, h);
            if (Typing != null) Draw(dc, Typing, Look.Accent, w, h);

            if (over != null && grab == null) Trace(dc, over.Value, w, h, small);
            dc.Pop();
        }
        static void Write(DrawingContext dc, Face.Shape g, Color c, double x, double y)
        {
            dc.PushTransform(new TranslateTransform(x, y)); dc.DrawGeometry(Look.Brush(c), null, g.G); dc.Pop();
        }
        void Draw(DrawingContext dc, Curve c, Color ink, double w, double h)
        {
            var g = new StreamGeometry();
            using (var s = g.Open())
            {
                bool on = false; double was = 0;
                for (double px = 0; px <= w + 1; px += 1.25)
                {
                    double y = c.F(ToX(px));
                    if (double.IsNaN(y) || double.IsInfinity(y)) { on = false; continue; }
                    double py = ToPy(y);
                    // A jump from one end to the other is a pole, as in tan, and not a line.
                    if (on && ((was < 0 && py > h) || (was > h && py < 0))) on = false;
                    var p = new Point(px, Math.Max(-4000, Math.Min(4000, py)));
                    if (on) s.LineTo(p, true, true); else s.BeginFigure(p, false, false);
                    on = true; was = py;
                }
            }
            g.Freeze();
            var pen = new Pen(Look.Brush(ink), 2.4) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            dc.DrawGeometry(null, pen, g);
        }
        /// <summary>The point of the nearest curve above or below the pointer, with its numbers.</summary>
        void Trace(DrawingContext dc, Point p, double w, double h, Face small)
        {
            double x = ToX(p.X), best = 60, at = 0, value = 0; Color ink = Look.Accent; bool found = false;
            for (int i = 0; i <= Curves.Count; i++)
            {
                Curve c = i < Curves.Count ? Curves[i] : Typing;
                if (c == null) continue;
                double y = c.F(x), py = ToPy(y);
                if (double.IsNaN(py) || Math.Abs(py - p.Y) >= best) continue;
                best = Math.Abs(py - p.Y); at = py; value = y; ink = i < Curves.Count ? Ink(i) : Look.Accent; found = true;
            }
            if (!found) return;
            dc.DrawEllipse(Look.Brush(ink), new Pen(Look.Brush(Look.Ink), 1.5), new Point(p.X, at), 5, 5);
            var t = small["x " + Say(x, "G5") + "   y " + Say(value, "G5")];
            double bx = Math.Max(6, Math.Min(w - t.Width - 26, p.X + 12)), by = Math.Max(6, Math.Min(h - 30, at - 36));
            dc.DrawRoundedRectangle(Look.Brush(Look.Mix(Color.FromRgb(38, 36, 52), Color.FromRgb(255, 255, 255), Look.Light.X)), null, new Rect(bx, by, t.Width + 20, 24), 9, 9);
            Write(dc, t, Look.Ink, bx + 10, by + 4.5);
        }
    }

    /// <summary>Sixty-four bits in four rows. A click turns one over.</summary>
    public class Board : FrameworkElement, IMoves
    {
        public readonly Placed Place;
        public Action<int> Turn;
        ulong bits; int size = 64, over = -1;
        public Board() { Place = new Placed(this); AutomationProperties.SetName(this, "Bits"); }
        public void Put(Rect r, double wait = 0) { Place.Put(r, wait); Clock.Wake(this); }
        public void Hide() { Place.Hide(); Clock.Wake(this); }
        public bool Tick(double dt) { return Place.Step(dt); }
        public void Set(ulong v, int s) { if (v == bits && s == size) return; bits = v; size = s; InvalidateVisual(); }

        double Left(int column) { return column * (ActualWidth - 18) / 16 + column / 4 * 6; }
        int At(Point p)
        {
            int row = (int)(p.Y / (ActualHeight / 4));
            if (p.Y < 0 || row > 3) return -1;
            for (int c = 0; c < 16; c++) if (p.X >= Left(c) && p.X < Left(c) + (ActualWidth - 18) / 16) { int i = 63 - row * 16 - c; return i < size ? i : -1; }
            return -1;
        }
        protected override void OnMouseMove(MouseEventArgs e) { int n = At(e.GetPosition(this)); if (n != over) { over = n; ToolTip = n < 0 ? null : "Bit " + n; InvalidateVisual(); } }
        protected override void OnMouseLeave(MouseEventArgs e) { over = -1; InvalidateVisual(); }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; int n = At(e.GetPosition(this)); if (n >= 0) Turn(n); }

        protected override void OnRender(DrawingContext dc)
        {
            double cw = (ActualWidth - 18) / 16, ch = ActualHeight / 4;
            dc.DrawRectangle(Look.Brush(Look.Fade(Look.Tile, 0.05)), null, new Rect(0, 0, ActualWidth, ActualHeight));
            Face f = Face.Of(Look.Small, FontWeights.SemiBold, 12);
            for (int i = 0; i < 64; i++)
            {
                int k = 63 - i; bool one = (bits >> k & 1) == 1;
                double x = Left(i % 16), y = i / 16 * ch;
                if (k == over) dc.DrawRoundedRectangle(Look.Brush(Look.TileOver), null, new Rect(x, y, cw, ch), 4, 4);
                var g = f[one ? "1" : "0"];
                dc.PushTransform(new TranslateTransform(x + (cw - g.Width) / 2, y + (ch - f.Height) / 2));
                dc.DrawGeometry(Look.Brush(k >= size ? Look.Fade(Look.Soft, 0.25) : one ? Look.Accent : Look.Soft), null, g.G);
                dc.Pop();
            }
        }
    }
}

// Springs that can be given a new target at any moment without a jump, and the clock that drives them.
using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace Calcmar
{
    /// <summary>How fast (rad/s) and how damped (1 = no bounce) a movement is.</summary>
    public struct Feel
    {
        public readonly double W, Z;
        public Feel(double w, double z) { W = w; Z = z; }

        public static readonly Feel Panel = new Feel(15, 0.78);    // the glass growing, keys changing places
        public static readonly Feel Retreat = new Feel(20, 1);     // going away never bounces
        public static readonly Feel Follow = new Feel(22, 0.8);    // selections, digits making room
        public static readonly Feel Bounce = new Feel(25, 0.45);   // small things let go
        public static readonly Feel Touch = new Feel(34, 1);       // hover and press
        public static readonly Feel Shake = new Feel(42, 0.16);
    }

    public class Spring
    {
        public static bool Still;       // Windows is told to show no animations
        public double X, V, Target;
        Feel feel; double delay; bool moving;

        public Spring(double x) { X = Target = x; }
        public bool Moving { get { return moving; } }
        public void Set(double x) { X = Target = x; V = 0; moving = false; delay = 0; }
        public void Go(double target, Feel f, double wait = 0)
        {
            if (Still) { Set(target); return; }
            if (target == Target && !moving) return;
            Target = target; feel = f; delay = wait; moving = true;
        }
        public void Kick(double velocity, Feel f)
        {
            if (Still) return;
            V = velocity; feel = f; delay = 0; moving = true;
        }
        /// <summary>Exact solution of the damped spring, so any frame length is fine. True while moving.</summary>
        public bool Step(double dt)
        {
            if (!moving) return false;
            if (delay > 0) { delay -= dt; if (delay > 0) return true; dt = -delay; delay = 0; }
            double w = feel.W, z = feel.Z, d = X - Target;
            if (z >= 1)
            {
                double c = V + w * d, e = Math.Exp(-w * dt);
                X = Target + (d + c * dt) * e;
                V = (c - w * (d + c * dt)) * e;
            }
            else
            {
                double wd = w * Math.Sqrt(1 - z * z), e = Math.Exp(-z * w * dt);
                double b = (V + z * w * d) / wd, s = Math.Sin(wd * dt), k = Math.Cos(wd * dt);
                double r = e * (d * k + b * s);
                V = -z * w * r + e * wd * (b * k - d * s);
                X = Target + r;
            }
            if (Math.Abs(X - Target) < 0.001 && Math.Abs(V) < 0.02) { X = Target; V = 0; moving = false; }
            return true;
        }
    }

    public interface IMoves { /// <summary>Move on by dt seconds. False once at rest.</summary>
        bool Tick(double dt); }

    /// <summary>Calls whatever is moving once a frame, and nothing at all while everything is at rest.</summary>
    public static class Clock
    {
        static readonly List<IMoves> moving = new List<IMoves>();
        static TimeSpan last; static bool on;
#if DEV
        public static readonly List<double> Frames = new List<double>();
        /// <summary>Time only passes when told to, for taking pictures.</summary>
        public static bool ByHand;
        public static void Pass(double dt) { foreach (IMoves m in moving.ToArray()) if (!m.Tick(dt)) moving.Remove(m); }
#endif

        public static void Wake(IMoves m)
        {
            if (!moving.Contains(m)) moving.Add(m);
#if DEV
            if (ByHand) return;
#endif
            if (on) return;
            on = true; last = TimeSpan.Zero;
            CompositionTarget.Rendering += Frame;
        }
        static void Frame(object s, EventArgs e)
        {
            TimeSpan now = ((RenderingEventArgs)e).RenderingTime;
            if (now == last) return;
            double dt = last == TimeSpan.Zero ? 1.0 / 60 : Math.Min((now - last).TotalSeconds, 0.05);
            last = now;
#if DEV
            Frames.Add(dt * 1000);
#endif
            foreach (IMoves m in moving.ToArray()) if (!m.Tick(dt)) moving.Remove(m);
            if (moving.Count > 0) return;
            on = false;
            CompositionTarget.Rendering -= Frame;
        }
    }
}

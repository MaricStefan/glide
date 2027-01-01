// Numbers, the expression being typed, and unit conversion. No UI code in here.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Calcmar
{
    /// <summary>Something to tell the person, such as a division by zero.</summary>
    public class CalcError : Exception { public CalcError(string m) : base(m) { } }
    /// <summary>The expression is not finished yet. Never shown.</summary>
    public class Incomplete : Exception { }

    /// <summary>Decimal (28 digits) while that is possible, so 0.1 + 0.2 is 0.3; double beyond its range.</summary>
    public struct Num
    {
        public readonly bool Wide;     // held as a double
        public readonly bool Approx;   // came out of a function, good for about 16 digits
        readonly decimal m;
        readonly double d;

        public Num(decimal v, bool approx = false) { Wide = false; Approx = approx; m = v; d = 0; }
        Num(double v) { Wide = true; Approx = true; m = 0; d = v; }

        public double F { get { return Wide ? d : (double)m; } }
        public decimal M { get { return m; } }
        public bool IsZero { get { return Wide ? d == 0 : m == 0; } }
        public bool Negative { get { return Wide ? d < 0 : m < 0; } }
        public bool IsInt { get { return Wide ? Math.Floor(d) == d : decimal.Truncate(m) == m; } }

        public static Num From(double v)
        {
            if (double.IsNaN(v)) throw new CalcError("Not defined");
            if (double.IsInfinity(v)) throw new CalcError("Too large");
            double a = Math.Abs(v);
            if (a == 0) return new Num(0m);
            if (a >= 1e-10 && a < 1e27)
                return new Num(decimal.Parse(v.ToString("G17", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture), true);
            return new Num(v);
        }

        public static Num operator -(Num a) { return a.Wide ? new Num(-a.d) : new Num(-a.m, a.Approx); }

        public static Num operator +(Num a, Num b)
        {
            bool approx = a.Approx || b.Approx;
            if (!a.Wide && !b.Wide)
            {
                try
                {
                    decimal r = a.m + b.m, big = Math.Max(Math.Abs(a.m), Math.Abs(b.m));
                    // What is left after 1/3*3-1 is rounding, not a result.
                    if (r != 0 && Math.Abs(r) < big * (approx ? 1e-15m : 1e-25m)) r = 0;
                    return new Num(r, approx);
                }
                catch (OverflowException) { }
            }
            double x = a.F + b.F;
            if (Math.Abs(x) < Math.Max(Math.Abs(a.F), Math.Abs(b.F)) * 1e-15) x = 0;
            return From(x);
        }
        public static Num operator -(Num a, Num b) { return a + (-b); }

        public static Num operator *(Num a, Num b)
        {
            if (!a.Wide && !b.Wide)
            {
                try
                {
                    decimal r = a.m * b.m;
                    if (a.m == 0 || b.m == 0 || Math.Abs(r) >= 1e-13m) return new Num(r, a.Approx || b.Approx);
                }
                catch (OverflowException) { }
            }
            return From(a.F * b.F);
        }

        public static Num operator /(Num a, Num b)
        {
            if (b.IsZero) throw new CalcError("Can’t divide by zero");
            if (!a.Wide && !b.Wide)
            {
                try
                {
                    decimal r = a.m / b.m;
                    if (a.m == 0 || Math.Abs(r) >= 1e-13m) return new Num(r, a.Approx || b.Approx);
                }
                catch (OverflowException) { }
            }
            return From(a.F / b.F);
        }

        public static Num Mod(Num a, Num b)
        {
            if (b.IsZero) throw new CalcError("Can’t divide by zero");
            if (!a.Wide && !b.Wide)
            {
                decimal r = a.m % b.m;
                if (r != 0 && (r < 0) != (b.m < 0)) r += b.m;
                return new Num(r, a.Approx || b.Approx);
            }
            double x = a.F - b.F * Math.Floor(a.F / b.F);
            return From(x);
        }

        public static Num Pow(Num a, Num b)
        {
            if (a.IsZero && b.Negative) throw new CalcError("Can’t divide by zero");
            if (b.IsInt && Math.Abs(b.F) <= 256 && !a.Wide)
            {
                int n = (int)Math.Abs(b.F);
                try
                {
                    decimal r = 1, q = a.m;
                    for (int k = n; k > 0; k >>= 1)
                    {
                        if ((k & 1) == 1) r *= q;
                        if (k > 1) q *= q;
                    }
                    if (a.m == 0 || Math.Abs(r) >= 1e-13m)
                        return b.Negative ? new Num(1m) / new Num(r, a.Approx) : new Num(r, a.Approx);
                }
                catch (OverflowException) { }
            }
            if (a.Negative && !b.IsInt) throw new CalcError("Not a real number");
            return From(Math.Pow(a.F, b.F));
        }

        public static Num Sqrt(Num a)
        {
            if (a.Negative) throw new CalcError("Not a real number");
            if (a.Wide || a.IsZero) return From(Math.Sqrt(a.F));
            decimal x = (decimal)Math.Sqrt(a.F);
            if (x == 0) return From(Math.Sqrt(a.F));
            for (int i = 0; i < 3; i++) x = (x + a.m / x) / 2;
            return new Num(x, a.Approx);
        }

        public static Num Cbrt(Num a)
        {
            double r = Math.Pow(Math.Abs(a.F), 1.0 / 3), whole = Math.Round(r);
            if (whole * whole * whole == Math.Abs(a.F)) r = whole;
            return From(a.Negative ? -r : r);
        }

        public static Num Factorial(Num a)
        {
            if (a.Negative || !a.IsInt) throw new CalcError("Whole numbers only");
            if (a.F > 170) throw new CalcError("Too large");
            var r = new Num(1m);
            for (int i = 2; i <= (int)a.F; i++) r = r * new Num((decimal)i);
            return r;
        }

        /// <summary>Digits with a point and no grouping: 15 significant ones, or every digit of a whole number.</summary>
        public string Plain(int digits = 15)
        {
            var inv = CultureInfo.InvariantCulture;
            if (IsZero) return "0";
            if (!Wide && !Approx && IsInt && Math.Abs(m) < 1e21m) return decimal.Truncate(m).ToString("0", inv);
            string f = "E" + (digits - 1), e = F.ToString(f, inv);
            if (!Wide) e = m.ToString(f, inv);
            int at = e.IndexOf('E'), exp = int.Parse(e.Substring(at + 1), NumberStyles.AllowLeadingSign, inv);
            string mant = e.Substring(0, at);
            if (exp >= 15 || exp < -9)
            {
                if (mant.Contains(".")) mant = mant.TrimEnd('0').TrimEnd('.');
                return mant + "E" + exp.ToString(inv);
            }
            string s = decimal.Parse(e, NumberStyles.Float, inv).ToString("0.############################", inv);
            return s;
        }
    }

    public class Tok
    {
        public string S;       // what it is; also how it looks, except for numbers
        public Num? Value;     // an earlier result, kept with all its digits
        public Tok(string s) { S = s; }
        public Tok(Num v) { S = "#"; Value = v; }
        public bool Digit { get { return S.Length == 1 && (char.IsDigit(S[0]) || S[0] == '.'); } }
        public bool Op { get { return S == "+" || S == "−" || S == "×" || S == "÷" || S == "^" || S == " mod "; } }
        public bool Opens { get { return S.EndsWith("("); } }
        /// <summary>A value can end here.</summary>
        public bool Ends { get { return !Op && !Opens; } }
    }

    public class Entry { public string Expr; public Num Value; }

    /// <summary>Recursive descent over the tokens. Brackets that are still open close by themselves.</summary>
    class Parser
    {
        readonly List<Tok> t; readonly bool deg; int i;
        public Num? X;         // what x stands for, when a graph is drawn
        public Parser(List<Tok> tokens, bool degrees) { t = tokens; deg = degrees; }

        public static readonly Num Pi = new Num(3.1415926535897932384626433833m);
        public static readonly Num E = new Num(2.7182818284590452353602874714m);

        string Now { get { return i < t.Count ? t[i].S : ""; } }

        public Num Run()
        {
            Num r = Sum();
            if (i < t.Count) throw new Incomplete();
            return r;
        }
        Num Sum()
        {
            bool pct;
            Num a = Product(out pct);
            while (Now == "+" || Now == "−")
            {
                bool minus = Now == "−"; i++;
                Num b = Product(out pct);
                if (pct) b = a * b;             // 200 + 10% is 220
                a = minus ? a - b : a + b;
            }
            return a;
        }
        Num Product(out bool pct)
        {
            Num a = Unary(out pct);
            while (i < t.Count && Now != "+" && Now != "−" && Now != ")")
            {
                string op = Now;
                if (op == "×" || op == "÷" || op == " mod ") i++; else op = "×";   // 2π
                bool _;
                Num b = Unary(out _);
                pct = false;
                a = op == "×" ? a * b : op == "÷" ? a / b : Num.Mod(a, b);
            }
            return a;
        }
        Num Unary(out bool pct)
        {
            if (Now == "−") { i++; return -Unary(out pct); }
            Num a = Atom();
            pct = false;
            for (; ; i++)
            {
                if (Now == "%") { a = a / new Num(100m); pct = true; continue; }
                if (Now == "!") a = Num.Factorial(a);
                else if (Now == "²") a = Num.Pow(a, new Num(2m));
                else if (Now == "³") a = Num.Pow(a, new Num(3m));
                else if (Now == "⁻¹") a = new Num(1m) / a;
                else break;
                pct = false;
            }
            if (Now == "^") { i++; bool _; a = Num.Pow(a, Unary(out _)); pct = false; }
            return a;
        }
        Num Atom()
        {
            if (i >= t.Count) throw new Incomplete();
            Tok k = t[i];
            if (k.Value.HasValue) { i++; return k.Value.Value; }
            if (k.Digit)
            {
                var sb = new StringBuilder();
                while (i < t.Count && t[i].Digit) sb.Append(t[i++].S);
                decimal m;
                if (decimal.TryParse(sb.ToString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out m)) return new Num(m);
                return Num.From(double.Parse(sb.ToString(), CultureInfo.InvariantCulture));
            }
            if (k.S == "π") { i++; return Pi; }
            if (k.S == "e") { i++; return E; }
            if (k.S == "x" && X.HasValue) { i++; return X.Value; }
            if (!k.Opens) throw new Incomplete();
            i++;
            Num x = Sum();
            if (Now == ")") i++;
            switch (k.S)
            {
                case "(": return x;
                case "sin(": return Sin(x);
                case "cos(": return Cos(x);
                case "tan(":
                    Num c = Cos(x);
                    if (c.IsZero) throw new CalcError("Not defined");
                    return Sin(x) / c;
                case "sin⁻¹(": return Back(Math.Asin(x.F));
                case "cos⁻¹(": return Back(Math.Acos(x.F));
                case "tan⁻¹(": return Back(Math.Atan(x.F));
                case "ln(": return Log(x, false);
                case "log(": return Log(x, true);
                case "√(": return Num.Sqrt(x);
                case "∛(": return Num.Cbrt(x);
                case "abs(": return x.Negative ? -x : x;
                case "floor(": return Whole(x, false);
                case "ceil(": return Whole(x, true);
                case "sinh(": return Num.From(Math.Sinh(x.F));
                case "cosh(": return Num.From(Math.Cosh(x.F));
                case "tanh(": return Num.From(Math.Tanh(x.F));
                case "sinh⁻¹(": double a = Math.Abs(x.F); a = Math.Log(a + Math.Sqrt(a * a + 1)); return Num.From(x.Negative ? -a : a);
                case "cosh⁻¹(": return Num.From(Math.Log(x.F + Math.Sqrt(x.F * x.F - 1)));
                case "tanh⁻¹(":
                    if (Math.Abs(x.F) >= 1) throw new CalcError("Not defined");
                    return Num.From(Math.Log((1 + x.F) / (1 - x.F)) / 2);
            }
            throw new Incomplete();
        }
        static Num Whole(Num x, bool up)
        {
            if (x.Wide) return Num.From(up ? Math.Ceiling(x.F) : Math.Floor(x.F));
            return new Num(up ? decimal.Ceiling(x.M) : decimal.Floor(x.M));
        }
        static Num Log(Num x, bool ten)
        {
            if (x.IsZero || x.Negative) throw new CalcError("Not defined");
            if (!ten && !x.Wide && x.M == E.M) return new Num(1m);
            return Num.From(ten ? Math.Log10(x.F) : Math.Log(x.F));
        }
        Num Back(double rad) { return Num.From(deg ? rad * 180 / Math.PI : rad); }
        Num Cos(Num x)
        {
            if (deg) return Sin(new Num(90m) - x);
            return Snap(Math.Cos(x.F));
        }
        Num Sin(Num x)
        {
            if (!deg) return Snap(Math.Sin(x.F));
            Num r = Num.Mod(x, new Num(360m));
            if (!r.Wide)
            {
                // The angles people know by heart come out exact.
                if (r.M == 0 || r.M == 180) return new Num(0m);
                if (r.M == 90) return new Num(1m);
                if (r.M == 270) return new Num(-1m);
                if (r.M == 30 || r.M == 150) return new Num(0.5m);
                if (r.M == 210 || r.M == 330) return new Num(-0.5m);
            }
            return Snap(Math.Sin(r.F * Math.PI / 180));
        }
        static Num Snap(double v) { return Num.From(Math.Abs(v) < 1e-15 ? 0 : v); }
    }

    /// <summary>What the keys do.</summary>
    public class Calc
    {
        List<Tok> toks = new List<Tok>();
        List<Tok> before;            // the expression the shown result came from
        List<Tok> repeat;            // "+ 5", for pressing = again
        bool fresh;                  // showing a result; a digit starts over
        public bool Degrees = true;
        public string Error;
        public string Above = "";
        public readonly List<Entry> History = new List<Entry>();
        public NumberFormatInfo Format;
        public Num? Memory;
        static readonly Random dice = new Random();

        public Calc() : this(CultureInfo.CurrentCulture.NumberFormat) { }
        public Calc(NumberFormatInfo f) { Format = f; }

        public bool Empty { get { return toks.Count == 0; } }
        public bool Fresh { get { return fresh; } }
        public string Text { get { return toks.Count == 0 ? "0" : Render(toks); } }

        public Num? Current
        {
            get
            {
                if (toks.Count == 0) return new Num(0m);
                try { return Eval(toks); }
                catch (CalcError) { return null; }
                catch (Incomplete) { return null; }
            }
        }
        /// <summary>The result so far, once there is something to work out.</summary>
        public string Preview
        {
            get
            {
                if (fresh || !toks.Exists(k => !k.Digit)) return "";
                if (toks.Count == 1 && toks[0].Value.HasValue) return "";
                Num? n = Current;
                return n.HasValue ? Show(n.Value) : "";
            }
        }

        public Num Eval(List<Tok> list)
        {
            var c = new List<Tok>(list);
            while (c.Count > 0 && !c[c.Count - 1].Ends) c.RemoveAt(c.Count - 1);   // "5 +" is 5 for now
            if (c.Count == 0) throw new Incomplete();
            return new Parser(c, Degrees).Run();
        }

        /// <summary>What is typed as a function of x, or null if that is not finished. Always in radians.</summary>
        public Func<double, double> Function()
        {
            var c = new List<Tok>(toks);
            while (c.Count > 0 && !c[c.Count - 1].Ends) c.RemoveAt(c.Count - 1);
            if (c.Count == 0) return null;
            try { new Parser(c, false) { X = new Num(1.5m) }.Run(); }
            catch (Incomplete) { return null; } catch (CalcError) { } catch (OverflowException) { }
            return x =>
            {
                try { return new Parser(c, false) { X = Num.From(x) }.Run().F; }
                catch (CalcError) { return double.NaN; } catch (Incomplete) { return double.NaN; } catch (OverflowException) { return double.NaN; }
            };
        }
        /// <summary>Drops an operator with nothing after it, and closes the brackets.</summary>
        public void Close()
        {
            while (toks.Count > 0 && !AfterValue) toks.RemoveAt(toks.Count - 1);
            int open = 0;
            foreach (Tok k in toks) { if (k.Opens) open++; else if (k.S == ")") open--; }
            for (; open > 0; open--) Add(")");
        }
        public List<Tok> Copy() { return new List<Tok>(toks); }
        public void Load(List<Tok> list) { toks = new List<Tok>(list); fresh = false; Above = ""; Error = null; }

        /// <summary>Memory: MC, MR, M+, M- and MS. False if there is nothing to keep or to bring back.</summary>
        public bool Remember(string c)
        {
            if (c == "MC") { Memory = null; return true; }
            if (c == "MR") { if (!Memory.HasValue) return false; Insert(Memory.Value); return true; }
            Num? v = Current;
            return v.HasValue && Keep(c, v.Value);
        }
        public bool Keep(string c, Num v)
        {
            Num old = Memory ?? new Num(0m);
            try { Memory = c == "MS" ? v : c == "M-" ? old - v : old + v; return true; }
            catch (CalcError e) { Error = e.Message; return false; }
        }

        public string Show(Num n, int digits = 15) { return Group(n.Plain(digits)); }

        string Group(string s)
        {
            string sign = "", exp = "";
            if (s.StartsWith("-")) { sign = "−"; s = s.Substring(1); }
            int e = s.IndexOf('E');
            if (e >= 0) { exp = s.Substring(e).Replace("-", "−"); s = s.Substring(0, e); }
            int p = s.IndexOf('.');
            string whole = p < 0 ? s : s.Substring(0, p), rest = p < 0 ? "" : Format.NumberDecimalSeparator + s.Substring(p + 1);
            var sb = new StringBuilder();
            for (int i = 0; i < whole.Length; i++)
            {
                if (i > 0 && (whole.Length - i) % 3 == 0) sb.Append(Format.NumberGroupSeparator);
                sb.Append(whole[i]);
            }
            return sign + sb + rest + exp;
        }

        string Render(List<Tok> list)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                Tok k = list[i];
                if (k.Value.HasValue)
                {
                    string v = Show(k.Value.Value);
                    sb.Append(k.Value.Value.Negative && list.Count > 1 ? "(" + v + ")" : v);
                }
                else if (k.Digit)
                {
                    int j = i;
                    var run = new StringBuilder();
                    while (j < list.Count && list[j].Digit) run.Append(list[j++].S);
                    sb.Append(Group(run.ToString()));
                    i = j - 1;
                }
                else sb.Append(k.S);
            }
            return sb.ToString();
        }

        Tok Last { get { return toks.Count == 0 ? null : toks[toks.Count - 1]; } }
        bool AfterValue { get { return Last != null && Last.Ends; } }
        void Add(string s) { toks.Add(new Tok(s)); }

        void StartValue()
        {
            if (fresh) { toks = new List<Tok>(); Above = ""; fresh = false; }
        }
        void Continue()
        {
            if (fresh) { Above = ""; fresh = false; }
        }

        /// <summary>One key. Returns false if it means nothing here.</summary>
        public bool Press(string c)
        {
            Error = null;
            switch (c)
            {
                case "C": toks.Clear(); fresh = false; Above = ""; return true;
                case "back": return Backspace();
                case "=": return Equals();
                case "neg": return Negate();
                case "+": return Binary("+");
                case "-": return Binary("−");
                case "*": return Binary("×");
                case "/": return Binary("÷");
                case "^": return Binary("^");
                case "mod": return Binary(" mod ");
                case "%": return Postfix("%");
                case "!": return Postfix("!");
                case "sq": return Postfix("²");
                case "cube": return Postfix("³");
                case "inv": return Postfix("⁻¹");
                case "root": if (!Binary("^")) return false; Add("("); Add("1"); Add("÷"); return true;
                case "x": StartValue(); Add("x"); return true;
                case "rand": Insert(new Num(Math.Round((decimal)dice.NextDouble(), 10))); return true;
                case ".": return Point();
                case ")":
                    int open = 0;
                    foreach (Tok k in toks) { if (k.Opens) open++; else if (k.S == ")") open--; }
                    if (fresh || open < 1 || !AfterValue) return false;
                    Add(")"); return true;
                case "pi": StartValue(); Add("π"); return true;
                case "e": StartValue(); Add("e"); return true;
                case "exp": StartValue(); Add("e"); Add("^"); return true;
                case "ten":
                    StartValue();
                    if (AfterValue) Add("×");
                    Add("1"); Add("0"); Add("^"); return true;
                case "(": StartValue(); Add("("); return true;
                case "sin": case "cos": case "tan": case "ln": case "log": case "abs": case "floor": case "ceil": case "sinh": case "cosh": case "tanh": StartValue(); Add(c + "("); return true;
                case "asin": StartValue(); Add("sin⁻¹("); return true;
                case "acos": StartValue(); Add("cos⁻¹("); return true;
                case "atan": StartValue(); Add("tan⁻¹("); return true;
                case "asinh": StartValue(); Add("sinh⁻¹("); return true;
                case "acosh": StartValue(); Add("cosh⁻¹("); return true;
                case "atanh": StartValue(); Add("tanh⁻¹("); return true;
                case "sqrt": StartValue(); Add("√("); return true;
                case "cbrt": StartValue(); Add("∛("); return true;
            }
            if (c.Length == 1 && c[0] >= '0' && c[0] <= '9') return Digit(c);
            return false;
        }

        bool Digit(string c)
        {
            StartValue();
            if (Last != null && Last.Value.HasValue) Add("×");
            int run = Run();
            if (run >= 24) return false;
            if (run == 1 && Last.S == "0") toks.RemoveAt(toks.Count - 1);
            Add(c);
            return true;
        }
        int Run()
        {
            int n = 0;
            while (n < toks.Count && toks[toks.Count - 1 - n].Digit) n++;
            return n;
        }
        bool Point()
        {
            StartValue();
            int run = Run();
            for (int i = 0; i < run; i++) if (toks[toks.Count - 1 - i].S == ".") return false;
            if (run == 0) { if (Last != null && Last.Value.HasValue) Add("×"); Add("0"); }
            Add(".");
            return true;
        }
        bool Binary(string op)
        {
            Continue();
            if (toks.Count == 0) { if (op != "−") Add("0"); Add(op); return true; }
            if (Last.Op && op == "−" && Last.S != "+" && Last.S != "−") { Add(op); return true; }   // 5 × −3
            int n = toks.Count;
            while (n > 0 && toks[n - 1].Op) n--;
            bool starts = n == 0 || toks[n - 1].Opens;
            if (starts && op != "−") return false;
            toks.RemoveRange(n, toks.Count - n);
            Add(op);
            return true;
        }
        bool Postfix(string s)
        {
            if (toks.Count == 0 && s != "%") { Add("0"); }
            if (!AfterValue) return false;
            Continue();
            Add(s);
            return true;
        }
        bool Negate()
        {
            if (!AfterValue) return false;
            Continue();
            // Back over postfixes, then one number, constant or bracket.
            int i = toks.Count - 1;
            while (i > 0 && (toks[i].S == "%" || toks[i].S == "!" || toks[i].S == "²" || toks[i].S == "³" || toks[i].S == "⁻¹")) i--;
            if (toks[i].S == ")")
            {
                int depth = 0;
                for (; i >= 0; i--)
                {
                    if (toks[i].S == ")") depth++;
                    else if (toks[i].Opens && --depth == 0) break;
                }
            }
            else if (toks[i].Digit) while (i > 0 && toks[i - 1].Digit) i--;
            if (toks[i].Value.HasValue && toks.Count == 1) { toks[0] = new Tok(-toks[0].Value.Value); return true; }
            bool unary = i > 0 && toks[i - 1].S == "−" && (i == 1 || !toks[i - 2].Ends);
            if (unary) toks.RemoveAt(i - 1); else toks.Insert(i, new Tok("−"));
            return true;
        }
        bool Backspace()
        {
            if (fresh)
            {
                fresh = false; Above = "";
                if (before != null) toks = new List<Tok>(before);   // take the = back
                return true;
            }
            if (toks.Count == 0) return false;
            toks.RemoveAt(toks.Count - 1);
            return true;
        }
        bool Equals()
        {
            var list = new List<Tok>(toks);
            if (fresh)
            {
                if (repeat == null) return false;
                list.AddRange(repeat);
            }
            while (list.Count > 0 && !list[list.Count - 1].Ends) list.RemoveAt(list.Count - 1);
            if (!list.Exists(k => !k.Digit) || (list.Count == 1 && list[0].Value.HasValue)) return false;
            Num r;
            try { r = Eval(list); }
            catch (CalcError e) { Error = e.Message; return true; }
            catch (Incomplete) { return false; }
            int depth = 0;
            foreach (Tok k in list) { if (k.Opens) depth++; else if (k.S == ")") depth--; }
            for (; depth > 0; depth--) list.Add(new Tok(")"));

            repeat = null; depth = 0;
            for (int i = list.Count - 1; i > 0; i--)
            {
                if (list[i].S == ")") depth++;
                else if (list[i].Opens) depth--;
                if (depth == 0 && list[i].Op && list[i - 1].Ends) { repeat = list.GetRange(i, list.Count - i); break; }
            }
            before = list;
            Above = Render(list) + " =";
            History.Insert(0, new Entry { Expr = Render(list), Value = r });
            if (History.Count > 50) History.RemoveAt(50);
            toks = new List<Tok> { new Tok(r) };
            fresh = true;
            return true;
        }

        /// <summary>Puts a number in, from the history or the clipboard.</summary>
        public void Insert(Num v)
        {
            Error = null;
            StartValue();
            if (AfterValue) Add("×");
            toks.Add(new Tok(v));
        }

        public bool Paste(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length == 0 || s.Length > 200) return false;
            string dec = Format.NumberDecimalSeparator, grp = Format.NumberGroupSeparator;
            s = s.Replace("\u00a0", "").Replace("\u202f", "").Replace(" ", "").Replace("−", "-");
            // "1.5" on a computer that writes 1,5 is still one and a half, but 1.500 is a grouped number there.
            if (dec == "," && s.IndexOf(',') < 0 && System.Text.RegularExpressions.Regex.IsMatch(s, @"^-?\d+\.\d+$")
                && !System.Text.RegularExpressions.Regex.IsMatch(s, @"^-?\d{1,3}(\.\d{3})+$")) grp = "";
            if (grp.Trim().Length > 0) s = s.Replace(grp, "");
            s = s.Replace(dec, ".");
            double d;
            if (System.Text.RegularExpressions.Regex.IsMatch(s, @"^-?(\d+\.?\d*|\.\d+)([eE][+-]?\d+)?$"))
            {
                decimal m;
                if (decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out m) && (m != 0 || !System.Text.RegularExpressions.Regex.IsMatch(s, "[1-9]"))) { Insert(new Num(m)); return true; }
                if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d) || double.IsInfinity(d)) return false;
                Insert(Num.From(d));
                return true;
            }
            string map = s.Replace("×", "*").Replace("÷", "/").Replace("=", "");
            if (!System.Text.RegularExpressions.Regex.IsMatch(map, @"^[\d.+\-*/^()%!]+$")) return false;
            foreach (char ch in map) Press(ch.ToString());
            return true;
        }
    }

    public class Unit
    {
        public string Name, Sign; public decimal Factor, Shift;
        public Unit(string name, string sign, decimal factor, decimal shift = 0) { Name = name; Sign = sign; Factor = factor; Shift = shift; }
        /// <summary>base = (value + Shift) × Factor</summary>
        public static Num Convert(Num v, Unit from, Unit to)
        {
            if (from == to) return v;
            Num b = (v + new Num(from.Shift)) * new Num(from.Factor);
            return b / new Num(to.Factor) - new Num(to.Shift);
        }
    }

    public class Family
    {
        public string Name; public Unit[] Units; public int From, To;
        Family(string n, int from, int to, params Unit[] u) { Name = n; Units = u; From = from; To = to; }

        public static Family[] All()
        {
            return new[] {
                new Family("Length", 2, 6, new Unit("Millimetre", "mm", 0.001m), new Unit("Centimetre", "cm", 0.01m), new Unit("Metre", "m", 1m), new Unit("Kilometre", "km", 1000m),
                    new Unit("Inch", "in", 0.0254m), new Unit("Foot", "ft", 0.3048m), new Unit("Mile", "mi", 1609.344m),
                    new Unit("Yard", "yd", 0.9144m), new Unit("Nautical mile", "nmi", 1852m), new Unit("Micrometre", "µm", 0.000001m), new Unit("Nanometre", "nm", 0.000000001m)),
                new Family("Weight", 2, 5, new Unit("Milligram", "mg", 0.000001m), new Unit("Gram", "g", 0.001m), new Unit("Kilogram", "kg", 1m), new Unit("Tonne", "t", 1000m),
                    new Unit("Ounce", "oz", 0.028349523125m), new Unit("Pound", "lb", 0.45359237m), new Unit("Stone", "st", 6.35029318m),
                    new Unit("Carat", "ct", 0.0002m), new Unit("Ton (US)", "ton", 907.18474m), new Unit("Ton (UK)", "ton UK", 1016.0469088m)),
                new Family("Temp", 0, 1, new Unit("Celsius", "°C", 1.8m, 273.15m), new Unit("Fahrenheit", "°F", 1m, 459.67m), new Unit("Kelvin", "K", 1.8m)),
                new Family("Volume", 1, 5, new Unit("Millilitre", "ml", 0.001m), new Unit("Litre", "l", 1m), new Unit("Cubic metre", "m³", 1000m),
                    new Unit("Fluid ounce", "fl oz", 0.0295735295625m), new Unit("Cup (US)", "cup", 0.2365882365m), new Unit("Gallon (US)", "gal", 3.785411784m), new Unit("Gallon (UK)", "gal UK", 4.54609m),
                    new Unit("Teaspoon (US)", "tsp", 0.00492892159375m), new Unit("Tablespoon (US)", "tbsp", 0.01478676478125m), new Unit("Pint (US)", "pt", 0.473176473m), new Unit("Quart (US)", "qt", 0.946352946m), new Unit("Pint (UK)", "pt UK", 0.56826125m), new Unit("Fluid ounce (UK)", "oz UK", 0.0284130625m), new Unit("Cubic inch", "in³", 0.016387064m), new Unit("Cubic foot", "ft³", 28.316846592m)),
                new Family("Speed", 1, 2, new Unit("Metre / s", "m/s", 3.6m), new Unit("Kilometre / h", "km/h", 1m), new Unit("Mile / h", "mph", 1.609344m), new Unit("Knot", "kn", 1.852m), new Unit("Foot / s", "ft/s", 1.09728m)),
                new Family("Area", 1, 5, new Unit("Square cm", "cm²", 0.0001m), new Unit("Square metre", "m²", 1m), new Unit("Hectare", "ha", 10000m), new Unit("Square km", "km²", 1000000m),
                    new Unit("Acre", "ac", 4046.8564224m), new Unit("Square foot", "ft²", 0.09290304m), new Unit("Square mile", "mi²", 2589988.110336m),
                    new Unit("Square mm", "mm²", 0.000001m), new Unit("Square inch", "in²", 0.00064516m), new Unit("Square yard", "yd²", 0.83612736m)),
                new Family("Data", 3, 6, new Unit("Bit", "bit", 0.125m), new Unit("Byte", "B", 1m), new Unit("Megabyte", "MB", 1000000m), new Unit("Gigabyte", "GB", 1000000000m), new Unit("Terabyte", "TB", 1000000000000m),
                    new Unit("Mebibyte", "MiB", 1048576m), new Unit("Gibibyte", "GiB", 1073741824m),
                    new Unit("Kilobyte", "kB", 1000m), new Unit("Kibibyte", "KiB", 1024m), new Unit("Tebibyte", "TiB", 1099511627776m), new Unit("Petabyte", "PB", 1000000000000000m), new Unit("Megabit", "Mbit", 125000m), new Unit("Gigabit", "Gbit", 125000000m)),
                new Family("Time", 3, 2, new Unit("Millisecond", "ms", 0.001m), new Unit("Second", "s", 1m), new Unit("Minute", "min", 60m), new Unit("Hour", "h", 3600m), new Unit("Day", "d", 86400m),
                    new Unit("Week", "wk", 604800m), new Unit("Year", "yr", 31557600m),
                    new Unit("Microsecond", "µs", 0.000001m)),
                new Family("Energy", 1, 3, new Unit("Joule", "J", 1m), new Unit("Kilojoule", "kJ", 1000m), new Unit("Calorie", "cal", 4.184m), new Unit("Kilocalorie", "kcal", 4184m), new Unit("Kilowatt hour", "kWh", 3600000m), new Unit("Electronvolt", "eV", 0.0000000000000000001602176634m), new Unit("BTU", "BTU", 1055.05585262m), new Unit("Foot-pound", "ft·lb", 1.3558179483314004m)),
                new Family("Power", 1, 2, new Unit("Watt", "W", 1m), new Unit("Kilowatt", "kW", 1000m), new Unit("Horsepower (US)", "hp", 745.69987158227022m), new Unit("Metric hp", "PS", 735.49875m), new Unit("BTU / min", "BTU/min", 17.584264210333333m), new Unit("Foot-pound / min", "ft·lb/min", 0.02259696580552334m)),
                new Family("Pressure", 2, 4, new Unit("Pascal", "Pa", 1m), new Unit("Kilopascal", "kPa", 1000m), new Unit("Bar", "bar", 100000m), new Unit("Atmosphere", "atm", 101325m), new Unit("Pound / sq inch", "psi", 6894.757293168361m), new Unit("Mm of mercury", "mmHg", 133.322387415m)),
                new Family("Angle", 0, 1, new Unit("Degree", "°", 1m), new Unit("Radian", "rad", 57.295779513082320876798154814m), new Unit("Gradian", "grad", 0.9m), new Unit("Arcminute", "′", 0.0166666666666666666666666667m), new Unit("Arcsecond", "″", 0.0002777777777777777777777778m)),
                Money(),
            };
        }

        /// <summary>Worth nothing until there are rates.</summary>
        static Family Money()
        {
            string[] all = ("EUR Euro|USD US dollar|GBP British pound|CHF Swiss franc|JPY Japanese yen|RSD Serbian dinar|AED UAE dirham|ARS Argentine peso|AUD Australian dollar|BAM Bosnian mark|BGN Bulgarian lev|BRL Brazilian real|CAD Canadian dollar|CLP Chilean peso|CNY Chinese yuan|COP Colombian peso|CZK Czech koruna|DKK Danish krone|EGP Egyptian pound|HKD Hong Kong dollar|HUF Hungarian forint|IDR Indonesian rupiah|ILS Israeli shekel|INR Indian rupee|ISK Icelandic króna|KRW South Korean won|MAD Moroccan dirham|MKD Macedonian denar|MXN Mexican peso|MYR Malaysian ringgit|NGN Nigerian naira|NOK Norwegian krone|NZD NZ dollar|PHP Philippine peso|PKR Pakistani rupee|PLN Polish złoty|RON Romanian leu|SAR Saudi riyal|SEK Swedish krona|SGD Singapore dollar|THB Thai baht|TRY Turkish lira|TWD Taiwan dollar|UAH Ukrainian hryvnia|VND Vietnamese dong|ZAR South African rand").Split('|');
            var u = new Unit[all.Length];
            for (int i = 0; i < u.Length; i++) u[i] = new Unit(all[i].Substring(4), all[i].Substring(0, 3), 0);
            string home = "EUR";
            try { home = RegionInfo.CurrentRegion.ISOCurrencySymbol; } catch (ArgumentException) { }
            int from = Math.Max(0, Array.FindIndex(u, x => x.Sign == home));
            return new Family("Currency", from, from == 0 ? 1 : 0, u);
        }
        public bool IsMoney { get { return Name == "Currency"; } }
    }
}

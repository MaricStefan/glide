// Programmer mode: whole numbers of 8 to 64 bits, in four bases. No UI code in here.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Calcmar
{
    public class BitCalc
    {
        class T
        {
            public string S; public ulong V;
            public bool Done;      // came out of something, so a digit does not add to it
            public bool Num { get { return S == "#"; } }
            public bool Ends { get { return S == "#" || S == ")"; } }
            public bool Op { get { return !Ends && S != "(" && S != "NOT " && S != "neg"; } }
        }
        // Loosest first, as in C.
        static readonly string[][] Levels = { new[] { " OR ", " NOR " }, new[] { " XOR " }, new[] { " AND ", " NAND " }, new[] { " << ", " >> ", " RoL ", " RoR " }, new[] { "+", "−" }, new[] { "×", "÷", " mod " } };

        List<T> toks = new List<T>(), before;
        bool fresh;
        public int Size { get; private set; }
        public int Base = 10;
        public string Error, Above = "", LastExpr = "";
        public NumberFormatInfo Format;

        public BitCalc() : this(CultureInfo.CurrentCulture.NumberFormat) { }
        public BitCalc(NumberFormatInfo f) { Format = f; Size = 64; }

        ulong Mask { get { return Size == 64 ? ulong.MaxValue : (1UL << Size) - 1; } }
        long Signed(ulong v) { int s = 64 - Size; return (long)(v << s) >> s; }
        ulong Cut(long v) { return unchecked((ulong)v) & Mask; }
        T Last { get { return toks.Count == 0 ? null : toks[toks.Count - 1]; } }
        bool AfterValue { get { return Last != null && Last.Ends; } }
        void Add(string s) { toks.Add(new T { S = s }); }

        public string Text { get { return toks.Count == 0 ? "0" : Render(toks); } }
        /// <summary>The value so far, as bits. Null when it cannot be worked out.</summary>
        public ulong? Current
        {
            get
            {
                if (toks.Count == 0) return 0;
                try { return Eval(toks); } catch (CalcError) { return null; } catch (Incomplete) { return null; }
            }
        }
        public long? Value { get { ulong? v = Current; return v.HasValue ? Signed(v.Value) : (long?)null; } }
        /// <summary>What the bit board and the four bases show: the number being typed, else the result so far.</summary>
        public ulong Bits { get { return Last != null && Last.Num ? Last.V : Current ?? 0; } }
        public string Preview { get { if (fresh || toks.Count < 2) return ""; ulong? v = Current; return v.HasValue ? Show(v.Value, Base) : ""; } }

        public string Show(ulong v, int b)
        {
            if (b == 10)
            {
                string d = Signed(v).ToString(CultureInfo.InvariantCulture);
                return d[0] == '-' ? "−" + Group(d.Substring(1), 3, Format.NumberGroupSeparator) : Group(d, 3, Format.NumberGroupSeparator);
            }
            string s = b == 16 ? v.ToString("X") : Convert.ToString(unchecked((long)v), b);
            return Group(s, b == 8 ? 3 : 4, " ");
        }
        static string Group(string s, int n, string sep)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++) { if (i > 0 && (s.Length - i) % n == 0) sb.Append(sep); sb.Append(s[i]); }
            return sb.ToString();
        }
        string Render(List<T> list)
        {
            var sb = new StringBuilder();
            foreach (T k in list)
                if (k.Num) { string v = Show(k.V, Base); sb.Append(v[0] == '−' && list.Count > 1 ? "(" + v + ")" : v); }
                else sb.Append(k.S == "neg" ? "−" : k.S);
            return sb.ToString();
        }

        public void SetSize(int size)
        {
            foreach (var list in new[] { toks, before }) if (list != null) foreach (T k in list) if (k.Num)
            {
                long v = Signed(k.V);
                k.V = unchecked((ulong)v) & (size == 64 ? ulong.MaxValue : (1UL << size) - 1);
            }
            Size = size; Above = ""; Error = null;
        }
        public void Toggle(int bit)
        {
            if (bit < 0 || bit >= Size) return;
            Error = null; Above = ""; fresh = false;
            if (Last != null && Last.Num) { Last.V ^= 1UL << bit; Last.Done = true; }
            else if (!AfterValue) toks.Add(new T { S = "#", V = 1UL << bit, Done = true });
        }
        public bool Insert(decimal v)
        {
            v = decimal.Truncate(v);
            decimal half = Size == 64 ? 9223372036854775808m : 1UL << (Size - 1);
            if (v < -half || v >= half) return false;
            Error = null; Start();
            if (AfterValue) Add("×");
            toks.Add(new T { S = "#", V = Cut((long)v), Done = true });
            return true;
        }

        void Start() { if (fresh) { toks = new List<T>(); fresh = false; Above = ""; } }

        /// <summary>One key. Digits above 9 are hA to hF. Returns false if it means nothing here.</summary>
        public bool Press(string c)
        {
            Error = null;
            switch (c)
            {
                case "C": toks = new List<T>(); fresh = false; Above = ""; return true;
                case "back": return Backspace();
                case "=": return Equals();
                case "+": return Binary("+");
                case "-": return Binary("−");
                case "*": return Binary("×");
                case "/": return Binary("÷");
                case "%": case "mod": return Binary(" mod ");
                case "AND": case "OR": case "XOR": case "NAND": case "NOR": case "RoL": case "RoR": return Binary(" " + c + " ");
                case "LSH": return Binary(" << ");
                case "RSH": return Binary(" >> ");
                case "NOT": return Prefix("NOT ");
                case "neg": return Prefix("neg");
                case "(": Start(); if (AfterValue) Add("×"); Add("("); return true;
                case ")":
                    int open = 0;
                    foreach (T k in toks) if (k.S == "(") open++; else if (k.S == ")") open--;
                    if (fresh || open < 1 || !AfterValue) return false;
                    Add(")"); return true;
            }
            int d = c.Length == 1 && c[0] >= '0' && c[0] <= '9' ? c[0] - '0' : c.Length == 2 && c[0] == 'h' && c[1] >= 'A' && c[1] <= 'F' ? c[1] - 'A' + 10 : -1;
            return d >= 0 && d < Base && Digit(d);
        }

        bool Digit(int d)
        {
            Start();
            if (Last != null && Last.Num && Last.Done) toks.RemoveAt(toks.Count - 1);
            if (Last != null && Last.S == ")") Add("×");
            if (Last == null || !Last.Num) { toks.Add(new T { S = "#", V = (ulong)d }); return true; }
            if (Base == 10)
            {
                decimal half = Size == 64 ? 9223372036854775808m : 1UL << (Size - 1), old = Signed(Last.V), v = old * 10 + (old < 0 ? -d : d);
                if (v < -half || v >= half) return false;
                Last.V = Cut((long)v);
            }
            else
            {
                decimal v = (decimal)Last.V * Base + d;
                if (v > Mask) return false;
                Last.V = (ulong)v;
            }
            return true;
        }
        bool Binary(string op)
        {
            if (fresh) { fresh = false; Above = ""; }
            if (toks.Count == 0) toks.Add(new T { S = "#" });
            if (Last.Op) toks.RemoveAt(toks.Count - 1);
            if (!AfterValue) return false;
            Last.Done = true;
            Add(op);
            return true;
        }
        /// <summary>NOT and change of sign work on what was just typed: a number at once, a bracket from outside.</summary>
        bool Prefix(string p)
        {
            if (toks.Count == 0 && p == "NOT ") toks.Add(new T { S = "#" });
            if (!AfterValue) return false;
            if (fresh) { fresh = false; Above = ""; }
            if (Last.Num) { Last.V = p == "neg" ? unchecked(0 - Last.V) & Mask : ~Last.V & Mask; if (p != "neg") Last.Done = true; return true; }
            int i = toks.Count - 1, depth = 0;
            for (; i >= 0; i--) { if (toks[i].S == ")") depth++; else if (toks[i].S == "(" && --depth == 0) break; }
            if (i > 0 && toks[i - 1].S == p) toks.RemoveAt(i - 1); else toks.Insert(i, new T { S = p });
            return true;
        }
        bool Backspace()
        {
            if (fresh)
            {
                fresh = false; Above = "";
                if (before != null) toks = before;
                before = null;
                return true;
            }
            if (toks.Count == 0) return false;
            if (Last.Num && !Last.Done)
            {
                Last.V = Base == 10 ? Cut(Signed(Last.V) / 10) : Last.V / (ulong)Base;
                if (Last.V != 0) return true;
            }
            toks.RemoveAt(toks.Count - 1);
            while (toks.Count > 0 && (Last.S == "NOT " || Last.S == "neg")) toks.RemoveAt(toks.Count - 1);
            return true;
        }
        bool Equals()
        {
            if (fresh || toks.Count < 2) return false;
            ulong r;
            var list = new List<T>(toks);
            while (list.Count > 0 && !list[list.Count - 1].Ends) list.RemoveAt(list.Count - 1);
            if (list.Count < 2) return false;
            try { r = Eval(list); }
            catch (CalcError e) { Error = e.Message; return true; }
            catch (Incomplete) { return false; }
            int depth = 0;
            foreach (T k in list) if (k.S == "(") depth++; else if (k.S == ")") depth--;
            for (; depth > 0; depth--) list.Add(new T { S = ")" });
            before = list; LastExpr = Render(list); Above = LastExpr + " =";
            toks = new List<T> { new T { S = "#", V = r, Done = true } };
            fresh = true;
            return true;
        }

        List<T> run; int at;
        string Now { get { return at < run.Count ? run[at].S : ""; } }
        ulong Eval(List<T> list)
        {
            run = new List<T>(list); at = 0;
            while (run.Count > 0 && !run[run.Count - 1].Ends) run.RemoveAt(run.Count - 1);
            if (run.Count == 0) throw new Incomplete();
            ulong r = Level(0);
            if (at < run.Count) throw new Incomplete();
            return r;
        }
        ulong Level(int n)
        {
            if (n == Levels.Length) return Atom();
            ulong a = Level(n + 1);
            while (Array.IndexOf(Levels[n], Now) >= 0) { string op = Now; at++; a = Work(a, op, Level(n + 1)) & Mask; }
            return a;
        }
        ulong Atom()
        {
            if (at >= run.Count) throw new Incomplete();
            T k = run[at++];
            if (k.Num) return k.V;
            if (k.S == "NOT ") return ~Atom() & Mask;
            if (k.S == "neg") return unchecked(0 - Atom()) & Mask;
            if (k.S != "(") throw new Incomplete();
            ulong r = Level(0);
            if (Now == ")") at++;
            return r;
        }
        ulong Work(ulong a, string op, ulong b)
        {
            unchecked
            {
                long x = Signed(a), y = Signed(b);
                switch (op)
                {
                    case "+": return a + b;
                    case "−": return a - b;
                    case "×": return a * b;
                    case "÷": case " mod ":
                        if (y == 0) throw new CalcError("Can’t divide by zero");
                        if (y == -1) return op == "÷" ? 0 - a : 0;      // the one division that overflows
                        return (ulong)(op == "÷" ? x / y : x % y);
                    case " AND ": return a & b;
                    case " NAND ": return ~(a & b);
                    case " OR ": return a | b;
                    case " NOR ": return ~(a | b);
                    case " XOR ": return a ^ b;
                }
                if (y < 0) throw new CalcError("Not defined");
                if (op == " << ") return y >= Size ? 0 : a << (int)y;
                if (op == " >> ") return (ulong)(x >> (int)Math.Min(63, y));
                int n = (int)(y % Size);
                if (op == " RoR ") n = (Size - n) % Size;
                return n == 0 ? a : (a << n) | (a >> (Size - n));
            }
        }
    }
}

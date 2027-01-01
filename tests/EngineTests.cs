using System;
using System.Globalization;
using Calcmar;

static class EngineTests
{
    static int bad, all;
    static void Is(string what, string got, string want)
    {
        all++;
        if (got == want) return;
        bad++;
        Console.WriteLine("FAIL " + what + ": got '" + got + "', want '" + want + "'");
    }
    static Calc New(string culture = "en-US") { return new Calc(new CultureInfo(culture, false).NumberFormat); }
    static Calc Keys(string keys, bool deg = true)
    {
        var c = New(); c.Degrees = deg;
        foreach (string k in keys.Split(' ')) c.Press(k);
        return c;
    }
    static void Sum(string keys, string want, bool deg = true)
    {
        var c = Keys(keys + " =", deg);
        Is(keys, c.Error ?? c.Text, want);
    }

    static void Bit(string keys, string want, int numberBase = 10, int size = 64)
    {
        var c = new BitCalc(new CultureInfo("en-US", false).NumberFormat) { Base = numberBase }; c.SetSize(size);
        foreach (string k in keys.Split(' ')) c.Press(k);
        c.Press("=");
        Is("bits " + size + ": " + keys, c.Error ?? c.Text, want);
    }
    static string At(string keys, double x) { var f = Keys(keys).Function(); return f == null ? "null" : Math.Round(f(x), 9).ToString(CultureInfo.InvariantCulture); }

    static void More()
    {
        Sum("4 inv", "0.25"); Sum("0 inv", "Can’t divide by zero"); Sum("2 7 root 3", "3");
        Sum("floor - 2 . 5", "−3"); Sum("ceil 2 . 1", "3");
        Sum("sinh 1", "1.1752011936438"); Sum("asinh sinh 2", "2"); Sum("acosh cosh 2", "2"); Sum("atanh 1", "Not defined"); Sum("acosh 0", "Not defined"); Sum("asinh 0", "0");
        Sum("3 + x", "3+x");

        var m = Keys("5"); m.Remember("MS"); m.Press("C"); m.Press("2"); m.Remember("M+"); m.Press("C"); m.Press("1"); m.Remember("M-"); m.Press("C"); m.Remember("MR");
        Is("memory", m.Text, "6"); m.Remember("MC"); Is("memory cleared", m.Remember("MR").ToString(), "False");

        Bit("6 AND 3", "2"); Bit("6 OR 3", "7"); Bit("6 XOR 3", "5"); Bit("6 NAND 3", "−3"); Bit("6 NOR 3", "−8");
        Bit("1 LSH 4", "16"); Bit("1 LSH 6 4", "0"); Bit("1 6 neg RSH 2", "−4"); Bit("1 RoR 1", "80", 16, 8); Bit("8 1 RoL 1", "3", 16, 8);
        Bit("1 + 2 * 3", "7"); Bit("( 1 + 2 ) * 3", "9"); Bit("( 1 + 2 ) NOT", "−4"); Bit("( 1 + 2 ) neg", "−3");
        Bit("7 / 2", "3"); Bit("7 neg % 3", "−1"); Bit("5 / 0", "Can’t divide by zero");
        Bit("1 2 7 + 1", "−128", 10, 8); Bit("1 2 8", "12", 10, 8); Bit("hF hF hF", "FF", 16, 8); Bit("1 2 8 neg / 1 neg", "12", 10, 8);
        Bit("hF hF hF hF AND hA hB", "AB", 16); Bit("1 2 1", "11", 2); Bit("7 7 + 1", "100", 8); Bit("0 NOT", "FFFF FFFF FFFF FFFF", 16);
        Bit("1 OR 2 AND 2 XOR 2", "1"); Bit("5 1 back", "5"); Bit("2 + 3 = back back 4", "6");
        var b = new BitCalc(new CultureInfo("en-US", false).NumberFormat); b.SetSize(8); b.Toggle(7); Is("top bit", b.Text, "−128"); b.SetSize(16); Is("wider keeps the value", b.Text, "−128");
        Is("too big to insert", b.Insert(40000m).ToString(), "False");

        Is("x²", At("x sq", 3), "9"); Is("2x+1", At("2 x + 1", 3), "7"); Is("sin in radians", At("sin x", Math.PI / 2), "1");
        Is("1/x at 0", At("1 / x", 0), "NaN"); Is("√ of a negative", At("sqrt x", -1), "NaN"); Is("unfinished", At("x +", 4), "4"); Is("nothing", At("C", 4), "null"); Is("no result with x", Keys("x + 1").Preview, "");

        var d = new DateTime(2024, 1, 31);
        Is("same day", Days.Between(d, d), "Same day"); Is("leap month", Days.Between(d, new DateTime(2024, 3, 1)), "1 month, 1 day");
        Is("backwards", Days.Between(new DateTime(2026, 2, 9), d), "2 years, 1 week, 2 days"); Is("date too far", Days.Add(d, 1e9).HasValue.ToString(), "False"); Is("days", Days.Add(d, 30).Value.ToString("yyyy-MM-dd"), "2024-03-01");

        var money = Array.Find(Family.All(), f => f.IsMoney);
        Unit eur = money.Units[0], usd = money.Units[1], yen = money.Units[4], dinar = money.Units[5];
        Is("not rates", Rates.Apply("<html>", money).ToString(), "False"); Is("untouched", eur.Factor.ToString(), "0");
        Is("rates", Rates.Apply("{\"result\":\"success\",\"time_last_update_unix\":1700000000,\"rates\":{\"EUR\":1,\"USD\":1.25,\"JPY\":160}}", money).ToString(), "True");
        Is("dollars to yen", New().Show(Unit.Convert(new Num(10m), usd, yen), 10), "1,280"); Is("no rate", dinar.Factor.ToString(), "0");
        string latest = "{\"tag_name\": \"v1.2\", \"name\": \"Calcmar 1.2\", \"assets\": [{\"name\": \"Calcmar.exe\", \"digest\": \"sha256:" + new string('a', 64) + "\"}]}";
        Release rel = Updates.Read(latest);
        Is("release", rel.Name + " " + rel.Digest.Length, "1.2 64"); Is("newer", Updates.Newer(rel, new Version(1, 1, 0, 0)).ToString(), "True");
        Is("the same is not newer", Updates.Newer(rel, new Version(1, 2, 0, 0)).ToString(), "False"); Is("older", Updates.Newer(rel, new Version(1, 10, 0, 0)).ToString(), "False");
        Is("no program in it", (Updates.Read(latest.Replace("Calcmar.exe", "notes.txt")) == null).ToString(), "True"); Is("odd tag", (Updates.Read(latest.Replace("v1.2", "../x")) == null).ToString(), "True"); Is("no answer", (Updates.Read(null) == null).ToString(), "True");
        var fam = Family.All();
        Is("kWh to MJ", New().Show(Unit.Convert(new Num(1m), fam[8].Units[4], fam[8].Units[1])), "3,600"); Is("turn", New().Show(Unit.Convert(new Num(180m), fam[11].Units[0], fam[11].Units[1])), "3.14159265358979");
    }

    static int Main()
    {
        Sum(". 1 + . 2", "0.3");
        Sum("2 + 3 * 4", "14");
        Sum("( 2 + 3 ) * 4", "20");
        Sum("( 2 + 3 * 4", "14");
        Sum("1 / 3 * 3", "1");
        Sum("1 / 3 * 3 - 1", "0");
        Sum("1 / 3", "0.333333333333333");
        Sum("2 / 3", "0.666666666666667");
        Sum("2 0 0 + 1 0 %", "220");
        Sum("2 0 0 - 1 0 %", "180");
        Sum("2 0 0 * 1 0 %", "20");
        Sum("5 0 %", "0.5");
        Sum("5 / 0", "Can’t divide by zero");
        Sum("0 / 0", "Can’t divide by zero");
        Sum("2 ^ 1 0", "1,024");
        Sum("2 ^ 6 4", "18,446,744,073,709,551,616");
        Sum("2 ^ 3 ^ 2", "512");
        Sum("2 ^ - 2", "0.25");
        Sum("- 3 sq", "−9");
        Sum("5 * - 3", "−15");
        Sum("5 + * 3", "15");
        Sum("sqrt 2 ) sq", "2");
        Sum("sqrt 2 ) sq - 2", "0");
        Sum("sqrt 8 1", "9");
        Sum("cbrt 2 7", "3");
        Sum("sin 3 0", "0.5");
        Sum("sin 1 8 0", "0");
        Sum("cos 6 0", "0.5");
        Sum("cos 9 0", "0");
        Sum("tan 4 5", "1");
        Sum("tan 9 0", "Not defined");
        Sum("sin pi", "0", false);
        Sum("tan pi / 2", "Not defined", false);
        Sum("asin 1", "90");
        Sum("acos 2", "Not defined");
        Sum("ln e", "1");
        Sum("exp ln 5", "5");
        Sum("log 1 0 0 0", "3");
        Sum("ln 0", "Not defined");
        Sum("5 !", "120");
        Sum("2 0 !", "2,432,902,008,176,640,000");
        Sum("1 7 1 !", "Too large");
        Sum("2 . 5 !", "Whole numbers only");
        Sum("2 pi", "6.28318530717959");
        Sum("5 ten 3", "5,000");
        Sum("1 7 mod 5", "2");
        Sum("sqrt - 1", "Not a real number");
        Sum("9 9 9 9 9 9 9 9 9 9 9 9 9 9 9 9 ^ 2 0", "Too large");
        Sum("1 0 ^ 5 0", "1E50");
        Sum("1 / 1 0 ^ 2 0", "1E−20");
        Sum("1 / 1 0 ^ 2 0 * 1 0 ^ 2 0", "1");
        Sum("1 2 3 4 5 6 7 * 1", "1,234,567");
        Sum("abs - 4", "4");

        Is("empty", New().Text, "0");
        Is("leading zero", Keys("0 0 7").Text, "7");
        Is("one point only", Keys("1 . 5 . 2").Text, "1.52");
        Is("operator on nothing", Keys("+ 5").Text, "0+5");
        Is("operator is replaced", Keys("5 + *").Text, "5×");
        Is("no stray bracket", Keys("5 )").Text, "5");
        Is("preview", Keys("5 + 3").Preview, "8");
        Is("preview, unfinished", Keys("5 + 3 *").Preview, "8");
        Is("no preview for a number", Keys("5 3").Preview, "");
        Is("digit starts over", Keys("2 + 3 = 7").Text, "7");
        Is("operator goes on", Keys("2 + 3 = * 2 =").Text, "10");
        Is("full precision goes on", Keys("1 / 3 = * 3 =").Text, "1");
        Is("= again", Keys("2 + 3 = = =").Text, "11");
        Is("backspace takes = back", Keys("2 + 3 = back").Text, "2+3");
        Is("function goes in one piece", Keys("5 + sin back").Text, "5+");
        Is("negate", Keys("5 neg").Text, "−5");
        Is("negate twice", Keys("5 neg neg").Text, "5");
        Is("negate in a sum", Keys("9 - 5 neg =").Text, "14");
        Is("negate a result", Keys("2 + 3 = neg").Text, "−5");
        Is("negate a bracket", Keys("( 2 + 3 ) neg =").Text, "−5");
        Is("squared negative result", Keys("2 - 5 = sq =").Text, "9");
        Is("above", Keys("2 * ( 3 + 4 =").Above, "2×(3+4) =");
        Is("history", Keys("1 + 1 = 2 + 2 =").History.Count.ToString(), "2");
        Is("error, then on", Keys("5 / 0 = back 2 =").Text, "2.5");

        var de = New("de-DE");
        foreach (string k in "1 2 3 4 . 5".Split(' ')) de.Press(k);
        Is("german", de.Text, "1.234,5");
        de.Press("C"); de.Paste("1.234,5"); Is("german paste", de.Text, "1.234,5");
        de.Press("C"); de.Paste("1.5"); Is("german paste, point", de.Text, "1,5");
        var en = New();
        Is("paste sum", en.Paste("12*(3+4)") ? en.Text : "", "12×(3+4)");
        Is("paste words", New().Paste("hello").ToString(), "False");
        en.Press("C"); en.Paste("-1,234.5"); Is("paste number", en.Text, "−1,234.5");

        foreach (var f in Family.All())
            if (!f.IsMoney) foreach (var a in f.Units) foreach (var b in f.Units)
                Is(a.Name + " and back", New().Show(Unit.Convert(Unit.Convert(new Num(12.5m), a, b), b, a)), "12.5");
        var fam = Family.All();
        Is("km to mi", New().Show(Unit.Convert(new Num(1m), fam[0].Units[3], fam[0].Units[6])), "0.621371192237334");
        Is("100C", New().Show(Unit.Convert(new Num(100m), fam[2].Units[0], fam[2].Units[1])), "212");
        Is("-40C", New().Show(Unit.Convert(new Num(-40m), fam[2].Units[0], fam[2].Units[1])), "−40");
        Is("0C in K", New().Show(Unit.Convert(new Num(0m), fam[2].Units[0], fam[2].Units[2])), "273.15");

        More();

        // Whatever is pressed, nothing but a CalcError may come out.
        string[] keys = "0 1 5 9 . + - * / ^ mod % ! sq cube ( ) pi e exp ten sin tan asin ln log sqrt cbrt abs neg back = C".Split(' ');
        var rnd = new Random(7);
        for (int n = 0; n < 20000; n++)
        {
            var c = New(); var log = "";
            try
            {
                for (int i = 0; i < 14; i++) { string k = keys[rnd.Next(keys.Length)]; log += k + " "; c.Press(k); string s = c.Text + c.Preview; }
            }
            catch (Exception e) { Is("random keys " + log, e.GetType().Name + " " + e.Message, "no exception"); if (bad > 15) break; }
        }
        string[] bitKeys = "0 1 7 9 hA hF + - * / % AND OR XOR NAND NOR NOT LSH RSH RoL RoR neg ( ) back = C".Split(' ');
        int[] sizes = { 8, 16, 32, 64 }, bases = { 2, 8, 10, 16 };
        for (int n = 0; n < 20000; n++)
        {
            var c = new BitCalc(new CultureInfo("en-US", false).NumberFormat); var log = "";
            try
            {
                for (int i = 0; i < 14; i++)
                {
                    if (rnd.Next(6) == 0) { c.SetSize(sizes[rnd.Next(4)]); c.Base = bases[rnd.Next(4)]; log += c.Size + "/" + c.Base + " "; }
                    if (rnd.Next(8) == 0) { int b = rnd.Next(64); log += "bit" + b + " "; c.Toggle(b); }
                    string k = bitKeys[rnd.Next(bitKeys.Length)]; log += k + " "; c.Press(k); string s = c.Text + c.Preview + c.Bits;
                }
            }
            catch (Exception e) { Is("random bits " + log, e.GetType().Name + " " + e.Message, "no exception"); if (bad > 15) break; }
        }
        all++;
        Console.WriteLine((all - bad) + " of " + all + " passed");
        return bad == 0 ? 0 : 1;
    }
}

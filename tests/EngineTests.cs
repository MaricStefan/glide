using System;
using System.Globalization;
using Glide;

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
            foreach (var a in f.Units) foreach (var b in f.Units)
                Is(a.Name + " and back", New().Show(Unit.Convert(Unit.Convert(new Num(12.5m), a, b), b, a)), "12.5");
        var fam = Family.All();
        Is("km to mi", New().Show(Unit.Convert(new Num(1m), fam[0].Units[3], fam[0].Units[6])), "0.621371192237334");
        Is("100C", New().Show(Unit.Convert(new Num(100m), fam[2].Units[0], fam[2].Units[1])), "212");
        Is("-40C", New().Show(Unit.Convert(new Num(-40m), fam[2].Units[0], fam[2].Units[1])), "−40");
        Is("0C in K", New().Show(Unit.Convert(new Num(0m), fam[2].Units[0], fam[2].Units[2])), "273.15");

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
        all++;
        Console.WriteLine((all - bad) + " of " + all + " passed");
        return bad == 0 ? 0 : 1;
    }
}

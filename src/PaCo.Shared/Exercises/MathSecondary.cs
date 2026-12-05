using System.Globalization;

namespace PaCo.Shared.Exercises;

/// <summary>
/// Mathematics, Klasse 5–10 (KMK Bildungsstandards Mittlerer Schulabschluss: Zahl, Messen, Raum und Form, funktionaler
/// Zusammenhang, Daten und Zufall). Numbers are random, results computed; where a result is not a whole number the task
/// says how to give it (fraction, or rounded to a number of decimals).
/// </summary>
public static class MathSecondary
{
    private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    private static Exercise Sheet(string topic, int level, int seed, string title, string instruction, Func<Random, Question> one) =>
        MathGenerators.Sheet(topic, level, seed, title, instruction, one);

    // ---------- helpers ----------
    internal static long Gcd(long a, long b) => b == 0 ? Math.Abs(a) : Gcd(b, a % b);

    /// <summary>"3/4" (reduced, sign in front, "5" for a whole number).</summary>
    internal static string Frac(long n, long d)
    {
        if (d < 0) (n, d) = (-n, -d);
        var g = Gcd(n, d);
        if (g > 1) (n, d) = (n / g, d / g);
        return d == 1 ? n.ToString(CultureInfo.InvariantCulture) : $"{n}/{d}";
    }

    /// <summary>A number as shown to the child: "3,5", "−2", "1 250".</summary>
    internal static string D(decimal v) => (v < 0 ? "−" : "") + Math.Abs(v).ToString("#,0.##########", De).Replace('.', ' ');

    /// <summary>A number in a term: negative ones in brackets ("5 − (−3)").</summary>
    internal static string P(decimal v) => v < 0 ? $"({D(v)})" : D(v);

    internal static string Sup(int n) => string.Concat(n.ToString(CultureInfo.InvariantCulture).Select(c => c switch
    {
        '-' => '⁻', '0' => '⁰', '1' => '¹', '2' => '²', '3' => '³', '4' => '⁴', '5' => '⁵', '6' => '⁶', '7' => '⁷', '8' => '⁸', _ => '⁹',
    }));

    /// <summary>"3x", "−x", "x" for a coefficient; with <paramref name="first"/> false a sign joins it ("+ 3x", "− 2").</summary>
    internal static string Term(long a, string variable, bool first)
    {
        var abs = Math.Abs(a);
        var body = variable.Length > 0 && abs == 1 ? variable : abs.ToString(CultureInfo.InvariantCulture) + variable;
        return first ? (a < 0 ? "−" + body : body) : (a < 0 ? " − " + body : " + " + body);
    }

    /// <summary>"2x + 3", "−x − 4", "5" (terms with coefficient 0 left out).</summary>
    internal static string Linear(long a, long b, string variable = "x")
    {
        if (a == 0) return D(b);
        return Term(a, variable, true) + (b == 0 ? "" : Term(b, "", false));
    }

    private static Question Num(string prompt, decimal answer, string skill) => Gen.Number(prompt, answer, skill);

    private static Question FracQ(string prompt, long n, long d, string skill) =>
        new() { Prompt = prompt, Kind = AnswerKind.Number, Answer = Frac(n, d), Skill = skill };

    private static decimal Round(double v, int decimals) => Math.Round((decimal)v, decimals, MidpointRounding.AwayFromZero);

    private static string Places(int decimals) => decimals switch { 0 => "auf ganze Zahlen", 1 => "auf eine Nachkommastelle", _ => $"auf {decimals} Nachkommastellen" };

    // ---------- Brüche (Klasse 5–6) ----------
    public const string Fractions = "de.mathe.brueche";

    /// <summary>1–2: kürzen · 3–4: gleichnamig addieren/subtrahieren · 5–6: ungleichnamig · 7–8: multiplizieren · 9–10: dividieren und gemischt.</summary>
    public static Exercise Brueche(int level, int seed) => Sheet(Fractions, level, seed, "Brüche",
        level <= 2 ? "Kürze so weit wie möglich und schreibe den Bruch als a/b." : "Rechne. Schreibe das Ergebnis als Bruch, z. B. 3/4 (gekürzt oder ungekürzt).", r =>
    {
        (long N, long D) Proper(int maxDen)
        {
            while (true)
            {
                var d = r.Next(2, maxDen + 1);
                var n = r.Next(1, d);
                if (Gcd(n, d) == 1) return (n, d);
            }
        }
        string F((long N, long D) f) => $"{f.N}/{f.D}";
        switch (level)
        {
            case <= 2:
            {
                var f = Proper(level == 1 ? 6 : 12);
                var k = r.Next(2, level == 1 ? 5 : 11);
                return new Question { Prompt = $"Kürze: {f.N * k}/{f.D * k}", Kind = AnswerKind.Text, Answer = Frac(f.N, f.D), Skill = "kuerzen" };
            }
            case <= 4:
            {
                var d = r.Next(3, level == 3 ? 10 : 16);
                var a = r.Next(1, d);
                var b = r.Next(1, d);
                var plus = r.Next(2) == 0;
                if (!plus && b > a) (a, b) = (b, a);
                return FracQ($"{a}/{d} {(plus ? "+" : "−")} {b}/{d} = ?", plus ? a + b : a - b, d, plus ? "bruch-plus" : "bruch-minus");
            }
            case <= 6:
            {
                var x = Proper(level == 5 ? 6 : 12);
                var y = Proper(level == 5 ? 6 : 12);
                var plus = r.Next(2) == 0;
                if (!plus && x.N * y.D < y.N * x.D) (x, y) = (y, x);
                return FracQ($"{F(x)} {(plus ? "+" : "−")} {F(y)} = ?", plus ? x.N * y.D + y.N * x.D : x.N * y.D - y.N * x.D, x.D * y.D,
                    plus ? "bruch-plus" : "bruch-minus");
            }
            case <= 8:
            {
                var x = Proper(10);
                if (level == 8 && r.Next(2) == 0)
                {
                    var whole = r.Next(2, 10);
                    return FracQ($"{whole} · {F(x)} = ?", whole * x.N, x.D, "bruch-mal");
                }
                var y = Proper(10);
                return FracQ($"{F(x)} · {F(y)} = ?", x.N * y.N, x.D * y.D, "bruch-mal");
            }
            default:
            {
                var x = Proper(10);
                var y = Proper(10);
                if (level == 10 && r.Next(2) == 0)
                {
                    var z = Proper(6);
                    // (x + y) · z
                    return FracQ($"({F(x)} + {F(y)}) · {F(z)} = ?", (x.N * y.D + y.N * x.D) * z.N, x.D * y.D * z.D, "bruch-gemischt");
                }
                return FracQ($"{F(x)} : {F(y)} = ?", x.N * y.D, x.D * y.N, "bruch-geteilt");
            }
        }
    });

    // ---------- Dezimalzahlen (Klasse 5–6) ----------
    public const string Decimals = "de.mathe.dezimalzahlen";

    /// <summary>1–2: runden · 3–4: addieren/subtrahieren · 5–6: mal/geteilt durch 10, 100, 1000 und einstellige Zahlen · 7–8: zwei Dezimalzahlen multiplizieren · 9–10: durch eine Dezimalzahl teilen.</summary>
    public static Exercise Dezimalzahlen(int level, int seed) => Sheet(Decimals, level, seed, "Dezimalzahlen", "Rechne. Schreibe Dezimalzahlen mit Komma, z. B. 3,25.", r =>
    {
        decimal Dec(int max, int places) => Math.Round((decimal)r.Next(1, max * (int)Math.Pow(10, places)) / (decimal)Math.Pow(10, places), places);
        switch (level)
        {
            case <= 2:
            {
                var v = Dec(level == 1 ? 20 : 500, 3);
                var to = level == 1 ? r.Next(0, 2) : r.Next(0, 3);
                return Num($"Runde {D(v)} {Places(to)}.", Math.Round(v, to, MidpointRounding.AwayFromZero), "runden");
            }
            case <= 4:
            {
                var a = Dec(level == 3 ? 20 : 200, level == 3 ? 1 : 2);
                var b = Dec(level == 3 ? 20 : 200, r.Next(1, 3));
                var plus = r.Next(2) == 0;
                if (!plus && b > a) (a, b) = (b, a);
                return Num($"{D(a)} {(plus ? "+" : "−")} {D(b)} = ?", plus ? a + b : a - b, plus ? "dezimal-plus" : "dezimal-minus");
            }
            case <= 6:
            {
                var a = Dec(100, 2);
                if (level == 6 && r.Next(2) == 0)
                {
                    var k = r.Next(2, 10);
                    return Num($"{D(a)} · {k} = ?", a * k, "dezimal-mal");
                }
                var p = new[] { 10, 100, 1000 }[r.Next(3)];
                return r.Next(2) == 0 ? Num($"{D(a)} · {D(p)} = ?", a * p, "zehnerpotenz") : Num($"{D(a)} : {D(p)} = ?", a / p, "zehnerpotenz");
            }
            case <= 8:
            {
                var a = Dec(level == 7 ? 10 : 50, 1);
                var b = Dec(level == 7 ? 10 : 20, level == 7 ? 1 : 2);
                return Num($"{D(a)} · {D(b)} = ?", a * b, "dezimal-mal");
            }
            default:
            {
                var result = Dec(level == 9 ? 20 : 100, level == 9 ? 1 : 2);
                decimal divisor;
                do divisor = Dec(level == 9 ? 5 : 10, 1); while (divisor == 1);
                return Num($"{D(result * divisor)} : {D(divisor)} = ?", result, "dezimal-geteilt");
            }
        }
    });

    // ---------- Ganze Zahlen (Klasse 6–7) ----------
    public const string Integers = "de.mathe.ganzezahlen";

    /// <summary>1–2: addieren bis ±10 · 3–4: plus und minus bis ±20 · 5–6: bis ±50, auch minus eine negative Zahl · 7–8: mal und geteilt · 9–10: Punkt vor Strich mit drei Zahlen.</summary>
    public static Exercise GanzeZahlen(int level, int seed) => Sheet(Integers, level, seed, "Negative Zahlen", "Rechne. Ein Minus schreibst du mit dem Bindestrich, z. B. -7.", r =>
    {
        int Z(int max) { int v; do v = r.Next(-max, max + 1); while (v == 0); return v; }
        switch (level)
        {
            case <= 2:
            {
                var (a, b) = (Z(10), Z(10));
                return Num($"{D(a)} + {P(b)} = ?", a + b, "negativ-plus");
            }
            case <= 6:
            {
                var max = level <= 4 ? 20 : 50;
                var (a, b) = (Z(max), Z(max));
                var plus = r.Next(2) == 0;
                if (level <= 4 && !plus) b = Math.Abs(b);
                return Num($"{D(a)} {(plus ? "+" : "−")} {P(b)} = ?", plus ? a + b : a - b, plus ? "negativ-plus" : "negativ-minus");
            }
            case <= 8:
            {
                var (a, b) = (Z(12), Z(12));
                return r.Next(2) == 0 ? Num($"{D(a)} · {P(b)} = ?", a * b, "negativ-mal") : Num($"{D(a * b)} : {P(b)} = ?", a, "negativ-geteilt");
            }
            default:
            {
                var (a, b, c) = (Z(20), Z(9), Z(9));
                return r.Next(2) == 0
                    ? Num($"{D(a)} + {P(b)} · {P(c)} = ?", a + b * c, "punkt-vor-strich")
                    : Num($"{D(a)} − {P(b)} · {P(c)} = ?", a - b * c, "punkt-vor-strich");
            }
        }
    });

    // ---------- Prozent (Klasse 6–8) ----------
    public const string Percent = "de.mathe.prozent";

    /// <summary>1–2: Prozentwert mit einfachen Prozentsätzen · 3–4: Prozentsatz · 5–6: Grundwert · 7–8: Rabatt und Mehrwertsteuer · 9–10: Zinsen und Zinseszins.</summary>
    public static Exercise Prozent(int level, int seed) => Sheet(Percent, level, seed, "Prozentrechnung", "Rechne. Schreibe nur die Zahl (ohne % und ohne €).", r =>
    {
        switch (level)
        {
            case <= 2:
            {
                var p = new[] { 10, 20, 25, 50, 75 }[r.Next(level == 1 ? 4 : 5)];
                var g = r.Next(1, 20) * 20;
                return Num($"Wie viel sind {p} % von {g}?", g * p / 100m, "prozentwert");
            }
            case <= 4:
            {
                var p = level == 3 ? r.Next(1, 10) * 10 : r.Next(1, 20) * 5;
                var g = r.Next(1, 30) * 20;
                return Num($"Wie viel Prozent sind {D(g * p / 100m)} von {g}?", p, "prozentsatz");
            }
            case <= 6:
            {
                var p = r.Next(1, 20) * 5;
                var g = r.Next(1, 40) * 20;
                return Num($"{p} % sind {D(g * p / 100m)}. Wie groß ist der Grundwert (100 %)?", g, "grundwert");
            }
            case <= 8:
            {
                var price = r.Next(10, 400) + (level == 8 ? r.Next(0, 100) / 100m : 0);
                if (r.Next(2) == 0)
                {
                    var p = r.Next(1, 10) * 5;
                    return Num($"Ein Artikel kostet {D(price)} €. Er wird um {p} % billiger. Was kostet er jetzt? (in €, auf 2 Nachkommastellen gerundet)",
                        Math.Round(price * (100 - p) / 100m, 2, MidpointRounding.AwayFromZero), "rabatt");
                }
                return Num($"Ein Fahrrad kostet ohne Mehrwertsteuer {D(price)} €. Was kostet es mit 19 % Mehrwertsteuer? (in €, auf 2 Nachkommastellen gerundet)",
                    Math.Round(price * 1.19m, 2, MidpointRounding.AwayFromZero), "mehrwertsteuer");
            }
            default:
            {
                var k = r.Next(1, 50) * 100;
                var p = r.Next(1, 9) / (level == 9 ? 1m : 2m) + (level == 9 ? 0 : 0.5m);
                if (level == 9)
                    return Num($"{D(k)} € werden ein Jahr lang mit {D(p)} % verzinst. Wie viele Euro Zinsen gibt es?", Math.Round(k * p / 100m, 2), "zinsen");
                var n = r.Next(2, 6);
                var end = (double)k * Math.Pow(1 + (double)p / 100, n);
                return Num($"{D(k)} € liegen {n} Jahre lang mit {D(p)} % Zinseszins auf dem Konto. Wie viel Geld ist es am Ende? (in €, auf 2 Nachkommastellen gerundet)",
                    Round(end, 2), "zinseszins");
            }
        }
    });

    // ---------- Gleichungen (Klasse 7–8) ----------
    public const string Equations = "de.mathe.gleichungen";

    /// <summary>1–2: x + b = c und ax = c · 3–4: ax + b = c · 5–6: x auf beiden Seiten · 7–8: mit Klammern · 9–10: mit Brüchen.</summary>
    public static Exercise Gleichungen(int level, int seed) => Sheet(Equations, level, seed, "Gleichungen lösen", "Löse die Gleichung. Wie groß ist x?", r =>
    {
        int Nz(int min, int max) { int v; do v = r.Next(min, max + 1); while (v == 0); return v; }
        var x = level <= 2 ? r.Next(1, 20) : Nz(-12, 12);
        switch (level)
        {
            case <= 2:
            {
                if (r.Next(2) == 0)
                {
                    var b = r.Next(1, 30);
                    return Num($"x + {b} = {x + b}", x, "gleichung-einfach");
                }
                var a = r.Next(2, 10);
                return Num($"{a}x = {a * x}", x, "gleichung-einfach");
            }
            case <= 4:
            {
                var a = Nz(level == 3 ? 2 : -9, 9);
                var b = Nz(-20, 20);
                return Num($"{Linear(a, b)} = {D(a * x + b)}", x, "gleichung-zweischritt");
            }
            case <= 6:
            {
                long a, c;
                do { a = Nz(-9, 9); c = Nz(-9, 9); } while (a == c);
                var b = Nz(-20, 20);
                var d = a * x + b - c * x;
                return Num($"{Linear(a, b)} = {Linear(c, d)}", x, "gleichung-beidseitig");
            }
            case <= 8:
            {
                long a, c;
                do { a = Nz(2, 6); c = Nz(-6, 6); } while (a == c);
                var b = Nz(-9, 9);
                var d = Nz(-9, 9);
                var e = a * (x + b) - c * (x + d);
                var factor = c switch { 1 => "", -1 => "−", _ => Term(c, "", true) };
                return Num($"{a}(x{Term(b, "", false)}) = {factor}(x{Term(d, "", false)}){(e == 0 ? "" : Term(e, "", false))}", x, "gleichung-klammern");
            }
            default:
            {
                var a = r.Next(2, 7);
                x = a * Nz(-8, 8);
                var b = Nz(-10, 10);
                if (level == 9 || r.Next(2) == 0)
                    return Num($"x/{a}{Term(b, "", false)} = {D(x / a + b)}", x, "gleichung-bruch");
                // (cx + b) / a = rhs with a whole right-hand side
                var c = Nz(-5, 5);
                var bb = a * Nz(-6, 6) - c * x % a;
                var rhs = (c * x + bb) / (decimal)a;
                return Num($"({Linear(c, bb)}) / {a} = {D(rhs)}", x, "gleichung-bruch");
            }
        }
    });

    // ---------- Potenzen und Wurzeln (Klasse 8–10) ----------
    public const string Powers = "de.mathe.potenzen";

    /// <summary>1–2: Quadratzahlen · 3–4: Quadrat- und Kubikwurzeln · 5–6: Potenzen und Potenzgesetze · 7–8: negative Exponenten · 9–10: wissenschaftliche Schreibweise.</summary>
    public static Exercise Potenzen(int level, int seed) => Sheet(Powers, level, seed, "Potenzen und Wurzeln", "Rechne. Brüche schreibst du als a/b.", r =>
    {
        switch (level)
        {
            case <= 2:
            {
                var n = r.Next(2, level == 1 ? 13 : 21);
                return Num($"{n}² = ?", n * n, "quadrat");
            }
            case <= 4:
            {
                if (level == 4 && r.Next(3) == 0)
                {
                    var c = r.Next(2, 11);
                    return Num($"∛{c * c * c} = ?", c, "kubikwurzel");
                }
                var n = r.Next(2, level == 3 ? 16 : 26);
                return Num($"√{n * n} = ?", n, "wurzel");
            }
            case <= 6:
            {
                if (r.Next(2) == 0)
                {
                    var b = r.Next(2, 6);
                    var e = r.Next(2, b == 2 ? 11 : b == 3 ? 7 : 5);
                    return Num($"{b}{Sup(e)} = ?", (decimal)Math.Pow(b, e), "potenz");
                }
                var (m, n) = (r.Next(2, 9), r.Next(2, 9));
                var letter = "abxy"[r.Next(4)];
                return r.Next(2) == 0 || m <= n
                    ? Num($"{letter}{Sup(m)} · {letter}{Sup(n)} = {letter}^?  Wie heißt der Exponent?", m + n, "potenzgesetz")
                    : Num($"{letter}{Sup(m)} : {letter}{Sup(n)} = {letter}^?  Wie heißt der Exponent?", m - n, "potenzgesetz");
            }
            case <= 8:
            {
                var b = r.Next(2, 6);
                var e = r.Next(1, b == 2 ? 6 : 4);
                return FracQ($"{b}{Sup(-e)} = ?", 1, (long)Math.Pow(b, e), "negativer-exponent");
            }
            default:
            {
                var mantissa = r.Next(11, 99) / 10m;
                var e = r.Next(-6, 8);
                if (e == 0) e = 3;
                var value = mantissa * (decimal)Math.Pow(10, e);
                return r.Next(2) == 0
                    ? Num($"Schreibe {D(value)} als {D(mantissa)} · 10ⁿ. Wie groß ist n?", e, "wissenschaftlich")
                    : Num($"{D(mantissa)} · 10{Sup(e)} = ?", value, "wissenschaftlich");
            }
        }
    });

    // ---------- Lineare Funktionen (Klasse 8) ----------
    public const string LinearFunctions = "de.mathe.linearefunktionen";

    /// <summary>1–2: Funktionswerte · 3–4: Steigung aus zwei Punkten · 5–6: y-Achsenabschnitt · 7–8: Nullstelle · 9–10: Schnittpunkt zweier Geraden.</summary>
    public static Exercise LineareFunktionen(int level, int seed) => Sheet(LinearFunctions, level, seed, "Lineare Funktionen", "Rechne. Brüche schreibst du als a/b.", r =>
    {
        int Nz(int min, int max) { int v; do v = r.Next(min, max + 1); while (v == 0); return v; }
        var m = Nz(-6, 6);
        var b = r.Next(-10, 11);
        switch (level)
        {
            case <= 2:
            {
                var x = level == 1 ? r.Next(0, 10) : r.Next(-10, 11);
                return Num($"f(x) = {Linear(m, b)}. Berechne f({D(x)}).", m * x + b, "funktionswert");
            }
            case <= 4:
            {
                var x1 = r.Next(-6, 6);
                var x2 = x1 + r.Next(1, 6);
                return Num($"Eine Gerade geht durch P({D(x1)} | {D(m * x1 + b)}) und Q({D(x2)} | {D(m * x2 + b)}). Wie groß ist die Steigung m?", m, "steigung");
            }
            case <= 6:
            {
                var x = Nz(-6, 6);
                return Num($"Eine Gerade hat die Steigung {D(m)} und geht durch P({D(x)} | {D(m * x + b)}). Wo schneidet sie die y-Achse (b = ?)", b, "achsenabschnitt");
            }
            case <= 8:
            {
                if (level == 7) b = m * Nz(-8, 8); // whole zero
                return FracQ($"f(x) = {Linear(m, b)}. Wo liegt die Nullstelle (x = ?)", -b, m, "nullstelle");
            }
            default:
            {
                int m2;
                do m2 = Nz(-6, 6); while (m2 == m);
                var x = Nz(-8, 8);
                var y = m * x + b;
                var b2 = y - m2 * x;
                return r.Next(2) == 0
                    ? Num($"f(x) = {Linear(m, b)} und g(x) = {Linear(m2, b2)}. An welcher Stelle x schneiden sich die Geraden?", x, "schnittpunkt")
                    : Num($"f(x) = {Linear(m, b)} und g(x) = {Linear(m2, b2)}. Welchen y-Wert hat der Schnittpunkt?", y, "schnittpunkt");
            }
        }
    });

    // ---------- Flächen und Körper (Klasse 5–10) ----------
    public const string Geometry = "de.mathe.flaechen";

    /// <summary>1–2: Rechteck · 3–4: Dreieck und Parallelogramm · 5–6: Trapez und Quader · 7: Kreis · 8: Prisma und Quaderoberfläche · 9: Zylinder · 10: Kegel und Kugel.</summary>
    public static Exercise Flaechen(int level, int seed) => Sheet(Geometry, level, seed, "Flächen und Körper", "Berechne. Schreibe nur die Zahl (ohne Einheit).", r =>
    {
        int L(int max) => r.Next(2, max + 1);
        switch (level)
        {
            case <= 2:
            {
                var (a, b) = (L(level == 1 ? 12 : 40), L(level == 1 ? 12 : 40));
                return r.Next(2) == 0
                    ? Num($"Ein Rechteck ist {a} cm lang und {b} cm breit. Wie groß ist sein Flächeninhalt in cm²?", a * b, "rechteck-flaeche")
                    : Num($"Ein Rechteck ist {a} cm lang und {b} cm breit. Wie lang ist sein Umfang in cm?", 2 * (a + b), "rechteck-umfang");
            }
            case <= 4:
            {
                var (g, h) = (L(20), L(20));
                return r.Next(2) == 0
                    ? Num($"Ein Dreieck hat die Grundseite g = {g} cm und die Höhe h = {h} cm. Wie groß ist der Flächeninhalt in cm²?", g * h / 2m, "dreieck")
                    : Num($"Ein Parallelogramm hat die Grundseite g = {g} cm und die Höhe h = {h} cm. Wie groß ist der Flächeninhalt in cm²?", g * h, "parallelogramm");
            }
            case <= 6:
            {
                if (level == 6 && r.Next(2) == 0)
                {
                    var (a, b, c) = (L(15), L(15), L(15));
                    return Num($"Ein Quader ist {a} cm lang, {b} cm breit und {c} cm hoch. Wie groß ist sein Volumen in cm³?", a * b * c, "quader-volumen");
                }
                var (x, y, hh) = (L(20), L(20), L(12));
                return Num($"Ein Trapez hat die parallelen Seiten a = {x} cm und c = {y} cm und die Höhe h = {hh} cm. Wie groß ist der Flächeninhalt in cm²?", (x + y) * hh / 2m, "trapez");
            }
            case 7:
            {
                var rad = L(20);
                return r.Next(2) == 0
                    ? Num($"Ein Kreis hat den Radius r = {rad} cm. Wie groß ist sein Flächeninhalt in cm²? (Runde auf eine Nachkommastelle.)", Round(Math.PI * rad * rad, 1), "kreis-flaeche")
                    : Num($"Ein Kreis hat den Radius r = {rad} cm. Wie lang ist sein Umfang in cm? (Runde auf eine Nachkommastelle.)", Round(2 * Math.PI * rad, 1), "kreis-umfang");
            }
            case 8:
            {
                var (a, b, c) = (L(15), L(15), L(15));
                if (r.Next(2) == 0)
                    return Num($"Ein Quader ist {a} cm lang, {b} cm breit und {c} cm hoch. Wie groß ist seine Oberfläche in cm²?", 2 * (a * b + a * c + b * c), "quader-oberflaeche");
                return Num($"Ein Prisma hat ein rechtwinkliges Dreieck mit den Katheten {a} cm und {b} cm als Grundfläche und ist {c} cm hoch. Wie groß ist sein Volumen in cm³?", a * b * c / 2m, "prisma");
            }
            case 9:
            {
                var (rad, h) = (L(12), L(20));
                return Num($"Ein Zylinder hat den Radius {rad} cm und die Höhe {h} cm. Wie groß ist sein Volumen in cm³? (Runde auf eine Nachkommastelle.)", Round(Math.PI * rad * rad * h, 1), "zylinder");
            }
            default:
            {
                var rad = L(12);
                if (r.Next(2) == 0)
                    return Num($"Eine Kugel hat den Radius {rad} cm. Wie groß ist ihr Volumen in cm³? (Runde auf eine Nachkommastelle.)", Round(4.0 / 3 * Math.PI * Math.Pow(rad, 3), 1), "kugel");
                var h = L(20);
                return Num($"Ein Kegel hat den Radius {rad} cm und die Höhe {h} cm. Wie groß ist sein Volumen in cm³? (Runde auf eine Nachkommastelle.)", Round(Math.PI * rad * rad * h / 3, 1), "kegel");
            }
        }
    });

    // ---------- Pythagoras und Trigonometrie (Klasse 9–10) ----------
    public const string Pythagoras = "de.mathe.pythagoras";

    private static readonly (int A, int B, int C)[] Triples = [(3, 4, 5), (5, 12, 13), (8, 15, 17), (7, 24, 25), (20, 21, 29), (9, 40, 41), (6, 8, 10)];

    /// <summary>1–3: Pythagoras mit ganzen Ergebnissen · 4–5: gerundet · 6–7: Seiten mit sin/cos/tan · 8–10: Winkel berechnen.</summary>
    public static Exercise PythagorasTrig(int level, int seed) => Sheet(Pythagoras, level, seed, "Pythagoras und Trigonometrie", "Das Dreieck hat bei C einen rechten Winkel. Schreibe nur die Zahl.", r =>
    {
        switch (level)
        {
            case <= 3:
            {
                var t = r.Pick(Triples);
                var k = r.Next(1, level == 1 ? 2 : 4);
                return level == 1 || r.Next(2) == 0
                    ? Num($"Die Katheten sind a = {t.A * k} cm und b = {t.B * k} cm lang. Wie lang ist die Hypotenuse c in cm?", t.C * k, "hypotenuse")
                    : Num($"Die Hypotenuse ist c = {t.C * k} cm lang, die Kathete a = {t.A * k} cm. Wie lang ist die Kathete b in cm?", t.B * k, "kathete");
            }
            case <= 5:
            {
                var (a, b) = (r.Next(2, 30), r.Next(2, 30));
                if (level == 5 && r.Next(2) == 0)
                {
                    var c = Math.Max(a, b) + r.Next(1, 15);
                    var leg = Math.Min(a, b);
                    return Num($"Die Hypotenuse ist c = {c} cm lang, die Kathete a = {leg} cm. Wie lang ist b in cm? (Runde auf eine Nachkommastelle.)", Round(Math.Sqrt(c * c - leg * leg), 1), "kathete");
                }
                return Num($"Die Katheten sind a = {a} cm und b = {b} cm lang. Wie lang ist c in cm? (Runde auf eine Nachkommastelle.)", Round(Math.Sqrt(a * a + b * b), 1), "hypotenuse");
            }
            case <= 7:
            {
                var alpha = r.Next(15, 76);
                var c = r.Next(5, 30);
                var rad = alpha * Math.PI / 180;
                return r.Next(3) switch
                {
                    0 => Num($"α = {alpha}°, die Hypotenuse c = {c} cm. Wie lang ist die Gegenkathete a in cm? (Runde auf eine Nachkommastelle.)", Round(c * Math.Sin(rad), 1), "sinus"),
                    1 => Num($"α = {alpha}°, die Hypotenuse c = {c} cm. Wie lang ist die Ankathete b in cm? (Runde auf eine Nachkommastelle.)", Round(c * Math.Cos(rad), 1), "kosinus"),
                    _ => Num($"α = {alpha}°, die Ankathete b = {c} cm. Wie lang ist die Gegenkathete a in cm? (Runde auf eine Nachkommastelle.)", Round(c * Math.Tan(rad), 1), "tangens"),
                };
            }
            default:
            {
                var (a, b) = (r.Next(3, 30), r.Next(3, 30));
                var c = Math.Sqrt(a * a + b * b);
                var cRounded = (double)Round(c, 1);
                return r.Next(level >= 9 ? 3 : 2) switch
                {
                    0 => Num($"Die Gegenkathete ist a = {a} cm, die Ankathete b = {b} cm lang. Wie groß ist der Winkel α in Grad? (Runde auf ganze Grad.)", Round(Math.Atan2(a, b) * 180 / Math.PI, 0), "winkel"),
                    1 => Num($"Die Gegenkathete ist a = {a} cm, die Hypotenuse c = {D((decimal)cRounded)} cm lang. Wie groß ist α in Grad? (Runde auf ganze Grad.)", Round(Math.Asin(a / cRounded) * 180 / Math.PI, 0), "winkel"),
                    _ => Num($"Die Ankathete ist b = {b} cm, die Hypotenuse c = {D((decimal)cRounded)} cm lang. Wie groß ist α in Grad? (Runde auf ganze Grad.)", Round(Math.Acos(b / cRounded) * 180 / Math.PI, 0), "winkel"),
                };
            }
        }
    });

    // ---------- Quadratische Gleichungen (Klasse 9–10) ----------
    public const string Quadratic = "de.mathe.quadratisch";

    /// <summary>1–2: x² = c · 3–4: Produkt gleich null · 5–6: x² + px + q = 0 · 7–8: ax² + bx + c = 0 · 9–10: Scheitelpunkt.</summary>
    public static Exercise Quadratisch(int level, int seed) => Sheet(Quadratic, level, seed, "Quadratische Gleichungen", "Löse. Gib die gefragte Lösung als Zahl an.", r =>
    {
        int Nz(int min, int max) { int v; do v = r.Next(min, max + 1); while (v == 0); return v; }
        string Which(long x1, long x2, out long answer)
        {
            var larger = r.Next(2) == 0;
            answer = larger ? Math.Max(x1, x2) : Math.Min(x1, x2);
            return larger ? "Wie heißt die größere Lösung?" : "Wie heißt die kleinere Lösung?";
        }
        string Poly(long a, long b, long c) => Term(a, "x²", true) + (b == 0 ? "" : Term(b, "x", false)) + (c == 0 ? "" : Term(c, "", false));
        switch (level)
        {
            case <= 2:
            {
                var x = r.Next(1, level == 1 ? 11 : 21);
                return Num($"x² = {x * x}. Wie heißt die positive Lösung?", x, "wurzelziehen");
            }
            case <= 4:
            {
                long x1 = Nz(-9, 9), x2;
                do x2 = Nz(-9, 9); while (x2 == x1);
                var q = Which(x1, x2, out var answer);
                return Num($"(x{Term(-x1, "", false)})(x{Term(-x2, "", false)}) = 0. {q}", answer, "nullprodukt");
            }
            case <= 8:
            {
                long x1 = Nz(-9, 9), x2;
                do x2 = Nz(-9, 9); while (x2 == x1);
                var a = level <= 6 ? 1 : Nz(-3, 3);
                var q = Which(x1, x2, out var answer);
                return Num($"{Poly(a, -a * (x1 + x2), a * x1 * x2)} = 0. {q}", answer, level <= 6 ? "pq-formel" : "abc-formel");
            }
            default:
            {
                var a = level == 9 ? 1 : Nz(-3, 3);
                var (d, e) = (Nz(-6, 6), r.Next(-9, 10));
                var poly = $"f(x) = {Poly(a, -2 * a * d, a * d * d + e)}";
                return r.Next(2) == 0
                    ? Num($"{poly}. Wie heißt die x-Koordinate des Scheitelpunkts?", d, "scheitelpunkt")
                    : Num($"{poly}. Wie heißt die y-Koordinate des Scheitelpunkts?", e, "scheitelpunkt");
            }
        }
    });

    // ---------- Wahrscheinlichkeit (Klasse 7–10) ----------
    public const string Probability = "de.mathe.wahrscheinlichkeit";

    /// <summary>1–2: ein Würfel · 3–4: Urne · 5–6: Augensumme zweier Würfel · 7–8: zweimal ziehen mit/ohne Zurücklegen · 9–10: Gegenereignis "mindestens einmal".</summary>
    public static Exercise Wahrscheinlichkeit(int level, int seed) => Sheet(Probability, level, seed, "Wahrscheinlichkeit", "Gib die Wahrscheinlichkeit als Bruch an, z. B. 1/6.", r =>
    {
        switch (level)
        {
            case <= 2:
            {
                var k = r.Next(2, 6);
                return r.Next(4) switch
                {
                    0 => FracQ("Ein Würfel wird einmal geworfen. Wie wahrscheinlich ist eine gerade Zahl?", 3, 6, "wuerfel"),
                    1 => FracQ($"Ein Würfel wird einmal geworfen. Wie wahrscheinlich ist die {k}?", 1, 6, "wuerfel"),
                    2 => FracQ($"Ein Würfel wird einmal geworfen. Wie wahrscheinlich ist eine Zahl größer als {k}?", 6 - k, 6, "wuerfel"),
                    _ => FracQ($"Ein Würfel wird einmal geworfen. Wie wahrscheinlich ist eine Zahl kleiner als {k}?", k - 1, 6, "wuerfel"),
                };
            }
            case <= 4:
            {
                var (red, blue, green) = (r.Next(1, 10), r.Next(1, 10), r.Next(level == 3 ? 0 : 1, 10));
                var total = red + blue + green;
                var colors = green > 0 ? $"{red} rote, {blue} blaue und {green} grüne" : $"{red} rote und {blue} blaue";
                return r.Next(2) == 0
                    ? FracQ($"In einer Urne liegen {colors} Kugeln. Wie wahrscheinlich ist es, eine rote zu ziehen?", red, total, "urne")
                    : FracQ($"In einer Urne liegen {colors} Kugeln. Wie wahrscheinlich ist es, keine blaue zu ziehen?", total - blue, total, "urne");
            }
            case <= 6:
            {
                var sum = r.Next(2, 13);
                var ways = 6 - Math.Abs(7 - sum);
                return FracQ($"Zwei Würfel werden geworfen. Wie wahrscheinlich ist die Augensumme {sum}?", ways, 36, "augensumme");
            }
            case <= 8:
            {
                var (red, blue) = (r.Next(2, 8), r.Next(2, 8));
                var n = red + blue;
                return r.Next(2) == 0
                    ? FracQ($"In einer Urne liegen {red} rote und {blue} blaue Kugeln. Es wird zweimal mit Zurücklegen gezogen. Wie wahrscheinlich sind zwei rote?", red * red, n * n, "mit-zuruecklegen")
                    : FracQ($"In einer Urne liegen {red} rote und {blue} blaue Kugeln. Es wird zweimal ohne Zurücklegen gezogen. Wie wahrscheinlich sind zwei rote?", red * (red - 1), n * (n - 1), "ohne-zuruecklegen");
            }
            default:
            {
                var n = r.Next(2, level == 9 ? 4 : 6);
                var (what, miss, outOf) = r.Next(3) switch
                {
                    0 => ($"Ein Würfel wird {n}-mal geworfen. Wie wahrscheinlich ist mindestens eine Sechs?", 5, 6),
                    1 => ($"Ein Würfel wird {n}-mal geworfen. Wie wahrscheinlich ist mindestens eine Eins oder Zwei?", 4, 6),
                    _ => ($"Eine Münze wird {n}-mal geworfen. Wie wahrscheinlich ist mindestens einmal Kopf?", 1, 2),
                };
                var none = (long)Math.Pow(miss, n);
                var all = (long)Math.Pow(outOf, n);
                return FracQ(what, all - none, all, "gegenereignis");
            }
        }
    });

    // ---------- Lineare Gleichungssysteme (Klasse 8–9) ----------
    public const string Systems = "de.mathe.gleichungssysteme";

    /// <summary>1–3: einfache Systeme (y oder x frei) · 4–7: allgemeine 2×2-Systeme · 8–10: größere Zahlen und negative Lösungen.</summary>
    public static Exercise Gleichungssysteme(int level, int seed) => Sheet(Systems, level, seed, "Gleichungssysteme", "Löse das Gleichungssystem und gib die gefragte Zahl an.", r =>
    {
        int Nz(int min, int max) { int v; do v = r.Next(min, max + 1); while (v == 0); return v; }
        var range = level <= 7 ? 8 : 15;
        var (x, y) = (level <= 3 ? r.Next(1, 10) : Nz(-range, range), level <= 3 ? r.Next(1, 10) : Nz(-range, range));
        long a1, b1, a2, b2;
        do
        {
            (a1, b1) = level <= 3 ? (Nz(1, 5), 1) : (Nz(-6, 6), Nz(-6, 6));
            (a2, b2) = level <= 3 ? (1, -1) : (Nz(-6, 6), Nz(-6, 6));
        } while (a1 * b2 - a2 * b1 == 0);
        string Eq(long a, long b, long c) => $"{Term(a, "x", true)}{Term(b, "y", false)} = {D(c)}";
        var system = $"I: {Eq(a1, b1, a1 * x + b1 * y)}   II: {Eq(a2, b2, a2 * x + b2 * y)}";
        return r.Next(2) == 0 ? Num($"{system}. x = ?", x, "lgs") : Num($"{system}. y = ?", y, "lgs");
    });
}

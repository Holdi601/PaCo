namespace PaCo.Shared.Exercises;

/// <summary>
/// Mathematics, Klasse 1–4 (KMK "Zahlen und Operationen", "Größen und Messen", "Muster und Strukturen"). All numbers
/// are random, the result is computed – no two exercise sheets are the same.
/// </summary>
public static class MathGenerators
{
    private const int Tasks = 6;

    internal static Exercise Sheet(string topic, int level, int seed, string title, string instruction, Func<Random, Question> one, int count = Tasks)
    {
        var r = new Random(seed);
        var qs = new List<Question>();
        for (var guard = 0; qs.Count < count && guard < count * 20; guard++)
        {
            var q = one(r);
            if (qs.All(x => x.Prompt != q.Prompt)) qs.Add(q);
        }
        return new Exercise { TopicId = topic, Level = level, Seed = seed, Title = title, Instruction = instruction, Questions = qs };
    }

    // ---------- Plus und Minus ----------
    public const string AddSub = "de.mathe.plusminus";

    /// <summary>1: bis 10 plus · 2: bis 10 · 3: bis 20 ohne Übergang · 4: bis 20 mit Übergang · 5: bis 100 ohne · 6: bis 100 mit ·
    /// 7: bis 1000 ohne · 8: bis 1000 mit · 9: bis 10 000 · 10: bis 1 000 000 (schriftlich).</summary>
    public static Exercise PlusMinus(int level, int seed) => Sheet(AddSub, level, seed, "Plus und Minus", "Rechne aus.", r =>
    {
        var (max, crossing) = level switch
        {
            1 or 2 => (10, true), 3 => (20, false), 4 => (20, true), 5 => (100, false), 6 => (100, true),
            7 => (1000, false), 8 => (1000, true), 9 => (10_000, true), _ => (1_000_000, true),
        };
        var plus = level == 1 || r.Next(2) == 0;
        int a, b;
        for (var tries = 0; ; tries++)
        {
            a = r.Next(level <= 2 ? 0 : max / 10, max + 1);
            b = r.Next(1, max + 1);
            if (plus && a + b > max) continue;
            if (!plus && b > a) continue;
            var carries = plus ? HasCarry(a, b) : HasBorrow(a, b);
            if (level <= 2 || tries > 200 || carries == crossing) break;
        }
        var result = plus ? a + b : a - b;
        var op = plus ? "+" : "−";
        // From level 3 sometimes a gap instead of the result ("34 + ? = 61").
        return level >= 3 && r.Next(3) == 0
            ? Gen.Number($"{Fmt(a)} {op} ? = {Fmt(result)}", b, plus ? "ergaenzen" : "abziehen")
            : Gen.Number($"{Fmt(a)} {op} {Fmt(b)} = ?", result, plus ? "plus" : "minus");
    });

    private static bool HasCarry(int a, int b) => (a % 10) + (b % 10) >= 10 || (a / 10 % 10) + (b / 10 % 10) >= 10;

    private static bool HasBorrow(int a, int b) => a % 10 < b % 10 || a / 10 % 10 < b / 10 % 10;

    internal static string Fmt(long n) => n.ToString("#,0", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));

    // ---------- Mal und geteilt ----------
    public const string MulDiv = "de.mathe.malgeteilt";

    /// <summary>1: 2er/5er/10er · 2: + 3er/4er · 3: kleines Einmaleins · 4: Teilen im Einmaleins · 5: gemischt mit Lücke ·
    /// 6: Teilen mit Rest · 7: zweistellig × einstellig · 8: dreistellig × einstellig · 9: zweistellig × zweistellig ·
    /// 10: vierstellig : einstellig.</summary>
    public static Exercise MalGeteilt(int level, int seed) => Sheet(MulDiv, level, seed, "Mal und geteilt", "Rechne aus.", r =>
    {
        int[] rows = level switch { 1 => [2, 5, 10], 2 => [2, 3, 4, 5, 10], _ => [2, 3, 4, 5, 6, 7, 8, 9, 10] };
        switch (level)
        {
            case <= 3:
                {
                    var a = r.Pick(rows); var b = r.Next(1, 11);
                    return Gen.Number($"{b} · {a} = ?", a * b, "mal");
                }
            case 4:
                {
                    var a = r.Pick(rows); var b = r.Next(1, 11);
                    return Gen.Number($"{a * b} : {a} = ?", b, "geteilt");
                }
            case 5:
                {
                    var a = r.Pick(rows); var b = r.Next(1, 11);
                    return r.Next(2) == 0 ? Gen.Number($"{b} · ? = {a * b}", a, "mal-luecke") : Gen.Number($"? : {a} = {b}", a * b, "geteilt-luecke");
                }
            case 6:
                {
                    var d = r.Next(2, 10); var q = r.Next(1, 10); var rest = r.Next(1, d);
                    return r.Next(2) == 0
                        ? Gen.Number($"{d * q + rest} : {d} = ? Rest {rest}", q, "rest")
                        : Gen.Number($"{d * q + rest} : {d} = {q} Rest ?", rest, "rest");
                }
            case 7:
                {
                    var a = r.Next(12, 100); var b = r.Next(2, 10);
                    return Gen.Number($"{a} · {b} = ?", a * b, "mal-gross");
                }
            case 8:
                {
                    var a = r.Next(101, 1000); var b = r.Next(2, 10);
                    return Gen.Number($"{a} · {b} = ?", a * b, "mal-schriftlich");
                }
            case 9:
                {
                    var a = r.Next(11, 100); var b = r.Next(11, 100);
                    return Gen.Number($"{a} · {b} = ?", a * b, "mal-schriftlich");
                }
            default:
                {
                    var d = r.Next(2, 10); var q = r.Next(1000 / d + 1, 9999 / d + 1);
                    return Gen.Number($"{Fmt(d * q)} : {d} = ?", q, "geteilt-schriftlich");
                }
        }
    });

    // ---------- Zahlenfolgen ----------
    public const string Sequences = "de.mathe.folgen";

    public static Exercise Folgen(int level, int seed) => Sheet(Sequences, level, seed, "Zahlenfolgen", "Wie geht es weiter? Finde die nächste Zahl.", r =>
    {
        var terms = new List<long>();
        string skill;
        switch (level)
        {
            case <= 2:
                { var step = r.Next(1, 3); var s = r.Next(0, 10); for (var i = 0; i < 5; i++) terms.Add(s + i * step); skill = "plus"; break; }
            case <= 4:
                { var step = r.Pick(new[] { 2, 3, 5, 10 }); var s = r.Next(0, 30); var down = level == 4 && r.Next(2) == 0; for (var i = 0; i < 5; i++) terms.Add(down ? s + 50 - i * step : s + i * step); skill = down ? "minus" : "plus"; break; }
            case <= 6:
                { var step = r.Next(4, 26); var s = r.Next(10, 200); var down = r.Next(2) == 0; for (var i = 0; i < 5; i++) terms.Add(down ? s + 200 - i * step : s + i * step); skill = "schritt"; break; }
            case <= 8:
                { var up = r.Next(3, 12); var downStep = r.Next(1, up); var v = (long)r.Next(5, 60); terms.Add(v); for (var i = 1; i < 6; i++) { v += i % 2 == 1 ? up : -downStep; terms.Add(v); } skill = "wechsel"; break; }
            default:
                {
                    if (r.Next(2) == 0) { var v = (long)r.Next(1, 8); for (var i = 0; i < 5; i++) { terms.Add(v); v *= 2; } skill = "verdoppeln"; }
                    else { var v = (long)r.Next(1, 20); var d = r.Next(1, 4); for (var i = 0; i < 5; i++) { terms.Add(v); v += d + i; } skill = "wachsende-schritte"; }
                    break;
                }
        }
        var next = terms[^1] + (terms[^1] - terms[^2]);
        if (skill == "verdoppeln") next = terms[^1] * 2;
        if (skill == "wachsende-schritte") next = terms[^1] + (terms[^1] - terms[^2]) + 1;
        if (skill == "wechsel") next = terms[^1] + (terms[^1] - terms[^2] < 0 ? terms[^2] - terms[^3] : terms[^2] - terms[^3]);
        return Gen.Number(string.Join(", ", terms.Select(Fmt)) + ", ?", next, skill);
    });

    // ---------- Stellenwerte ----------
    public const string PlaceValue = "de.mathe.stellenwert";

    public static Exercise Stellenwert(int level, int seed) => Sheet(PlaceValue, level, seed, "Stellenwerte", "Beantworte die Fragen.", r =>
    {
        var max = level switch { <= 2 => 20, <= 4 => 100, <= 7 => 1000, _ => 1_000_000 };
        var n = r.Next(max / 10 + 1, max);
        string[] names = ["Einer", "Zehner", "Hunderter", "Tausender", "Zehntausender", "Hunderttausender"];
        var digits = n.ToString().Length;
        if (r.Next(2) == 0)
        {
            var pos = r.Next(digits);
            var digit = (int)(n / Math.Pow(10, pos)) % 10;
            return Gen.Number($"Wie viele {names[pos]} hat die Zahl {Fmt(n)}? (Nur die Ziffer an dieser Stelle)", digit, "stelle");
        }
        var parts = Enumerable.Range(0, digits).Reverse().Select(p => (Digit: (int)(n / Math.Pow(10, p)) % 10, Name: names[p])).Where(x => x.Digit > 0);
        return Gen.Number("Schreibe als Zahl: " + string.Join(" + ", parts.Select(x => $"{x.Digit} {x.Name}")), n, "zusammensetzen");
    });

    // ---------- Geld ----------
    public const string Money = "de.mathe.geld";

    public static Exercise Geld(int level, int seed) => Sheet(Money, level, seed, "Rechnen mit Geld", "Rechne mit Euro und Cent. Schreibe Kommazahlen mit Komma, z. B. 3,50.", r =>
    {
        string[] goods = ["ein Heft", "einen Stift", "ein Eis", "eine Brezel", "ein Buch", "einen Ball", "eine Tüte Äpfel", "einen Radiergummi", "ein Puzzle", "eine Flasche Saft"];
        var g = r.PickDistinct(goods, 2);
        var name = r.Pick(new[] { "Mia", "Ben", "Lina", "Emil", "Aylin", "Jonas" });
        decimal Price(int maxEuro, int step) => r.Next(1, maxEuro * 100 / step + 1) * step / 100m;
        switch (level)
        {
            case <= 2:
                { var a = r.Next(1, 8); var b = r.Next(1, 9 - a + 1); return Gen.Number($"{name} kauft {g[0]} für {a} € und {g[1]} für {b} €. Wie viele Euro kostet beides?", a + b, "euro-plus"); }
            case <= 4:
                { var a = r.Next(1, 10) * 10; var b = r.Next(1, 10) * 10; return Gen.Number($"{name} hat {a + b} Cent. {name} kauft {g[0]} für {a} Cent. Wie viele Cent bleiben übrig?", b, "cent-minus"); }
            case <= 6:
                { var a = Price(5, 10); var b = Price(5, 10); return Gen.Number($"{name} kauft {g[0]} für {Gen.Euro(a)} und {g[1]} für {Gen.Euro(b)}. Wie viel kostet beides zusammen (in €)?", a + b, "euro-cent-plus"); }
            case <= 8:
                { var a = Price(8, 5); var b = Price(8, 5); var paid = r.Pick(new[] { 20, 50 }); return Gen.Number($"{name} kauft {g[0]} für {Gen.Euro(a)} und {g[1]} für {Gen.Euro(b)} und bezahlt mit einem {paid}-€-Schein. Wie viel Rückgeld bekommt {name} (in €)?", paid - a - b, "rueckgeld"); }
            default:
                { var a = Price(9, 5); var n = r.Next(3, 8); return Gen.Number($"Ein Stück kostet {Gen.Euro(a)}. {name} kauft {n} Stück. Wie viel muss {name} bezahlen (in €)?", a * n, "euro-mal"); }
        }
    });

    // ---------- Uhrzeit ----------
    public const string Clock = "de.mathe.uhrzeit";

    public static Exercise Uhrzeit(int level, int seed) => Sheet(Clock, level, seed, "Uhrzeiten und Zeitspannen", "Schreibe Uhrzeiten so: 16:15. Zeitspannen in Minuten.", r =>
    {
        string[] events = ["der Film", "das Fußballtraining", "die Schwimmstunde", "das Konzert", "die Geburtstagsfeier", "der Ausflug"];
        var ev = r.Pick(events);
        var Ev = char.ToUpperInvariant(ev[0]) + ev[1..];
        var (startStep, durStep, maxDur) = level switch { <= 2 => (60, 60, 180), <= 4 => (30, 30, 150), <= 6 => (15, 15, 135), <= 8 => (5, 5, 175), _ => (5, 5, 235) };
        var start = r.Next(8 * 60 / startStep, 18 * 60 / startStep) * startStep;
        var dur = r.Next(1, maxDur / durStep + 1) * durStep;
        var end = start + dur;
        string T(int m) => $"{m / 60}:{m % 60:00}";
        string D(int m) => m % 60 == 0 ? (m == 60 ? "1 Stunde" : $"{m / 60} Stunden") : m < 60 ? $"{m} Minuten" : $"{m / 60} Stunde{(m / 60 > 1 ? "n" : "")} und {m % 60} Minuten";
        if (level >= 7 && r.Next(2) == 0)
            return Gen.Number($"{Ev} beginnt um {T(start)} Uhr und endet um {T(end)} Uhr. Wie viele Minuten dauert {ev}?", dur, "dauer");
        return new Question { Prompt = $"{Ev} beginnt um {T(start)} Uhr und dauert {D(dur)}. Wann ist {ev} zu Ende?", Kind = AnswerKind.Time, Answer = T(end), Skill = "ende" };
    });

    // ---------- Sachaufgaben ----------
    public const string WordProblems = "de.mathe.sachaufgaben";

    public static Exercise Sachaufgaben(int level, int seed) => Sheet(WordProblems, level, seed, "Sachaufgaben", "Lies genau und rechne. Schreibe nur das Ergebnis.", r =>
    {
        string[] kids = ["Mia", "Ben", "Lina", "Emil", "Aylin", "Jonas", "Clara", "Yusuf", "Greta", "Theo"];
        var a = r.Pick(kids);
        var b = r.Pick(kids.Where(k => k != a).ToArray());
        // Dative plural after "mit je …": "mit je 6 Stiften", "Stickern", "Äpfeln".
        (string Plural, string Dative, string Container)[] things = [("Murmeln", "Murmeln", "Säckchen"), ("Sticker", "Stickern", "Hefte"), ("Äpfel", "Äpfeln", "Körbe"), ("Stifte", "Stiften", "Dosen"), ("Karten", "Karten", "Päckchen")];
        var (thing, thingDat, box) = r.Pick(things);
        int Big(int lo, int hi) => r.Next(lo, hi + 1);
        switch (level)
        {
            case <= 2:
                { var x = Big(1, 5); var y = Big(1, 5); return Gen.Number($"{a} hat {x} {thing}. {b} gibt {a} noch {y} {thing}. Wie viele {thing} hat {a} jetzt?", x + y, "dazu"); }
            case <= 4:
                { var x = Big(10, 20); var y = Big(1, x - 1); return Gen.Number($"{a} hat {x} {thing}. {a} verschenkt {y} {thing} an {b}. Wie viele {thing} hat {a} noch?", x - y, "weg"); }
            case 5:
                { var n = Big(2, 9); var per = Big(2, 10); return Gen.Number($"{a} hat {n} {box} mit je {per} {thingDat}. Wie viele {thing} sind das insgesamt?", n * per, "mal"); }
            case 6:
                { var n = Big(2, 9); var per = Big(2, 10); return Gen.Number($"{a} verteilt {n * per} {thing} gerecht an {n} Kinder. Wie viele {thing} bekommt jedes Kind?", per, "verteilen"); }
            case 7:
                { var x = Big(20, 80); var y = Big(10, 60); var z = Big(5, Math.Min(x + y - 1, 40)); return Gen.Number($"{a} hat {x} {thing}, {b} hat {y} {thing}. Zusammen geben sie {z} {thing} ab. Wie viele {thing} haben sie dann noch zusammen?", x + y - z, "zwei-schritte"); }
            case 8:
                { var n = Big(3, 9); var per = Big(6, 25); var extra = Big(2, 20); return Gen.Number($"{a} kauft {n} {box} mit je {per} {thingDat} und bekommt noch {extra} {thing} geschenkt. Wie viele {thing} hat {a} jetzt?", n * per + extra, "zwei-schritte"); }
            default:
                { var kidsN = Big(3, 9); var per = Big(12, 45); var left = Big(1, kidsN - 1); var total = kidsN * per + left; return Gen.Number($"{a} hat {total} {thing} und verteilt sie gerecht an {kidsN} Kinder. Wie viele {thing} bleiben übrig?", left, "rest"); }
        }
    });
}

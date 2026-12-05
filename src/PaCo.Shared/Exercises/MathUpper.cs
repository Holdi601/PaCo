namespace PaCo.Shared.Exercises;

/// <summary>
/// Mathematics, Oberstufe (Klasse 11–13; KMK Bildungsstandards Allgemeine Hochschulreife: Analysis, Analytische
/// Geometrie, Stochastik). Integer or fraction results where possible, otherwise the task says how to round.
/// </summary>
public static class MathUpper
{
    private static Exercise Sheet(string topic, int level, int seed, string title, string instruction, Func<Random, Question> one) =>
        MathGenerators.Sheet(topic, level, seed, title, instruction, one);

    private static string D(decimal v) => MathSecondary.D(v);
    private static string Sup(int n) => MathSecondary.Sup(n);
    private static string Term(long a, string v, bool first) => MathSecondary.Term(a, v, first);
    private static Question Num(string prompt, decimal answer, string skill) => Gen.Number(prompt, answer, skill);
    private static Question FracQ(string prompt, long n, long d, string skill) =>
        new() { Prompt = prompt, Kind = AnswerKind.Number, Answer = MathSecondary.Frac(n, d), Skill = skill };
    private static decimal Round(double v, int decimals) => Math.Round((decimal)v, decimals, MidpointRounding.AwayFromZero);
    private static int Nz(Random r, int min, int max) { int v; do v = r.Next(min, max + 1); while (v == 0); return v; }

    private static string Sub(int n) => string.Concat(n.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(c => c == '-' ? '₋' : (char)('₀' + (c - '0'))));

    /// <summary>Polynomial from coefficients (index = power): "2x³ − x + 4".</summary>
    internal static string Poly(params long[] c)
    {
        var parts = new List<string>();
        for (var p = c.Length - 1; p >= 0; p--)
        {
            if (c[p] == 0) continue;
            var v = p switch { 0 => "", 1 => "x", _ => "x" + Sup(p) };
            parts.Add(Term(c[p], v, parts.Count == 0));
        }
        return parts.Count == 0 ? "0" : string.Concat(parts);
    }

    private static long Eval(long[] c, long x)
    {
        long sum = 0, pow = 1;
        foreach (var k in c) { sum += k * pow; pow *= x; }
        return sum;
    }

    private static long[] Derive(long[] c) => c.Skip(1).Select((k, i) => k * (i + 1)).ToArray();

    // ---------- Ableitungen ----------
    public const string Derivatives = "de.mathe.ableitung";

    /// <summary>1–2: Potenzregel · 3–4: Polynome · 5–6: Tangente · 7–8: Extremstellen · 9–10: Wendestellen und sin/cos.</summary>
    public static Exercise Ableitung(int level, int seed) => Sheet(Derivatives, level, seed, "Ableitungen", "Leite ab und rechne. Schreibe nur die Zahl.", r =>
    {
        switch (level)
        {
            case <= 2:
            {
                var (a, n, x) = (Nz(r, -5, 5), r.Next(2, 5), r.Next(-3, 4));
                var c = new long[n + 1];
                c[n] = a;
                return Num($"f(x) = {Poly(c)}. Berechne f′({D(x)}).", Eval(Derive(c), x), "potenzregel");
            }
            case <= 4:
            {
                long[] c = [r.Next(-9, 10), r.Next(-9, 10), r.Next(-5, 6), Nz(r, -3, 3)];
                var x = r.Next(-3, 4);
                return Num($"f(x) = {Poly(c)}. Berechne f′({D(x)}).", Eval(Derive(c), x), "polynom");
            }
            case <= 6:
            {
                long[] c = [r.Next(-9, 10), r.Next(-6, 7), Nz(r, -3, 3)];
                var x0 = r.Next(-3, 4);
                var m = Eval(Derive(c), x0);
                var b = Eval(c, x0) - m * x0;
                return r.Next(2) == 0
                    ? Num($"f(x) = {Poly(c)}. Welche Steigung hat die Tangente an der Stelle x = {D(x0)}?", m, "tangente")
                    : Num($"f(x) = {Poly(c)}. Die Tangente an der Stelle x = {D(x0)} heißt t(x) = mx + b. Wie groß ist b?", b, "tangente");
            }
            case <= 8:
            {
                // f′(x) = 3(x − p)(x − q) with p + q even → whole coefficients.
                int p, q;
                do { p = r.Next(-5, 6); q = r.Next(-5, 6); } while (p == q || (p + q) % 2 != 0);
                long[] c = [r.Next(-9, 10), 3L * p * q, -3L * (p + q) / 2, 1];
                var max = r.Next(2) == 0;
                return Num($"f(x) = {Poly(c)}. An welcher Stelle x hat f ein lokales {(max ? "Maximum" : "Minimum")}?", max ? Math.Min(p, q) : Math.Max(p, q), "extremstelle");
            }
            default:
            {
                if (level == 10 && r.Next(2) == 0)
                {
                    var (a, b) = (Nz(r, -5, 5), Nz(r, -5, 5));
                    return r.Next(2) == 0
                        ? Num($"f(x) = {Term(a, "·sin(x)", true)}{Term(b, "x", false)}. Berechne f′(0).", a + b, "trigonometrisch")
                        : Num($"f(x) = {Term(a, "·cos(x)", true)}{Term(b, "x", false)}. Berechne f′(0).", b, "trigonometrisch");
                }
                // f(x) = a x³ + b x² + … with the inflection point at w: b = −3aw.
                var (aa, w) = (Nz(r, -2, 2), r.Next(-4, 5));
                long[] c = [r.Next(-9, 10), r.Next(-9, 10), -3L * aa * w, aa];
                return Num($"f(x) = {Poly(c)}. An welcher Stelle x hat f einen Wendepunkt?", w, "wendestelle");
            }
        }
    });

    // ---------- Integrale ----------
    public const string Integrals = "de.mathe.integral";

    /// <summary>1–3: Integrale von Polynomen bis Grad 2 · 4–6: bis Grad 3 · 7–8: Fläche unter einer Parabel · 9–10: Fläche zwischen zwei Graphen.</summary>
    public static Exercise Integral(int level, int seed) => Sheet(Integrals, level, seed, "Integrale", "Berechne. Brüche schreibst du als a/b.", r =>
    {
        switch (level)
        {
            case <= 6:
            {
                var degree = level <= 3 ? 2 : 3;
                var c = new long[degree + 1];
                for (var i = 0; i <= degree; i++) c[i] = r.Next(-4, 5);
                c[degree] = Nz(r, -3, 3);
                var a = r.Next(-2, 2);
                var b = a + r.Next(1, level <= 2 ? 3 : 4);
                // ∫ c_n x^n = c_n (b^(n+1) − a^(n+1)) / (n+1), summed over the common denominator 12.
                long num = 0;
                for (var n = 0; n <= degree; n++)
                    num += c[n] * ((long)Math.Pow(b, n + 1) - (long)Math.Pow(a, n + 1)) * (12 / (n + 1));
                return FracQ($"∫{Sub(a)}{Sup(b)} ({Poly(c)}) dx = ?", num, 12, "bestimmtes-integral");
            }
            case <= 8:
            {
                // f(x) = −(x − p)(x − q) ≥ 0 between its zeros: area = (q − p)³ / 6.
                var p = r.Next(-4, 3);
                var q = p + r.Next(1, 6);
                long[] c = [-(long)p * q, p + q, -1];
                return FracQ($"Wie groß ist die Fläche zwischen dem Graphen von f(x) = {Poly(c)} und der x-Achse (zwischen den Nullstellen)?", (long)Math.Pow(q - p, 3), 6, "flaeche");
            }
            default:
            {
                // Between y = x² and y = kx: area = k³ / 6 (k > 0).
                var k = r.Next(1, 8);
                var shift = level == 10 ? r.Next(-5, 6) : 0;
                var g = shift == 0 ? $"g(x) = {Term(k, "x", true)}" : $"g(x) = {Term(k, "x", true)}{Term(shift, "", false)}";
                var f = shift == 0 ? "f(x) = x²" : $"f(x) = x²{Term(shift, "", false)}";
                return FracQ($"Wie groß ist die Fläche zwischen den Graphen von {f} und {g}?", (long)Math.Pow(k, 3), 6, "flaeche-zwischen");
            }
        }
    });

    // ---------- Exponential- und Logarithmusfunktionen ----------
    public const string Exponential = "de.mathe.exponential";

    /// <summary>1–2: bˣ = n · 3–4: Logarithmen · 5–6: Wachstum · 7–8: Halbwertszeit · 9–10: Exponentialgleichungen mit e und ln.</summary>
    public static Exercise ExponentialLog(int level, int seed) => Sheet(Exponential, level, seed, "Exponential- und Logarithmusfunktionen", "Rechne. Schreibe nur die Zahl.", r =>
    {
        switch (level)
        {
            case <= 2:
            {
                var b = r.Next(2, 6);
                var x = r.Next(level == 1 ? 1 : -3, b == 2 ? 10 : 5);
                return x >= 0
                    ? Num($"{b}ˣ = {D((decimal)Math.Pow(b, x))}. x = ?", x, "exponentialgleichung")
                    : Num($"{b}ˣ = 1/{D((decimal)Math.Pow(b, -x))}. x = ?", x, "exponentialgleichung");
            }
            case <= 4:
            {
                var b = new[] { 2, 3, 5, 10 }[r.Next(4)];
                var x = r.Next(level == 3 ? 0 : -3, b == 2 ? 11 : 5);
                var arg = x >= 0 ? D((decimal)Math.Pow(b, x)) : $"1/{D((decimal)Math.Pow(b, -x))}";
                return Num(b == 10 ? $"lg({arg}) = ?" : $"log{Sub(b)}({arg}) = ?", x, "logarithmus");
            }
            case <= 6:
            {
                var a = r.Next(1, 20) * 100;
                var p = r.Next(1, 16);
                var t = r.Next(2, 11);
                return Num($"Ein Bestand von {D(a)} wächst jedes Jahr um {p} %. Wie groß ist er nach {t} Jahren? (Runde auf ganze Zahlen.)", Round(a * Math.Pow(1 + p / 100.0, t), 0), "wachstum");
            }
            case <= 8:
            {
                var halfLife = r.Next(2, 31);
                var halvings = r.Next(1, 6);
                var start = (long)Math.Pow(2, halvings) * r.Next(1, 20) * 10;
                return Num($"Ein Stoff hat eine Halbwertszeit von {halfLife} Jahren. Am Anfang sind es {D(start)} g. Wie viel Gramm sind nach {halfLife * halvings} Jahren noch da?", start >> halvings, "halbwertszeit");
            }
            default:
            {
                var a = r.Next(1, 10);
                var k = Nz(r, -5, 5) / 10.0;
                var c = a * r.Next(2, 30) / (k > 0 ? 1 : 10.0);
                var x = Math.Log(c / a) / k;
                return Num($"{a}·e^({D((decimal)k)}x) = {D((decimal)c)}. x = ? (Runde auf zwei Nachkommastellen.)", Round(x, 2), "ln");
            }
        }
    });

    // ---------- Vektoren ----------
    public const string Vectors = "de.mathe.vektoren";

    private static readonly (int A, int B, int C, int L)[] Quadruples = [(1, 2, 2, 3), (2, 3, 6, 7), (1, 4, 8, 9), (4, 4, 7, 9), (2, 6, 9, 11), (6, 6, 7, 11), (2, 10, 11, 15), (3, 4, 12, 13)];

    private static string V(long x, long y, long z) => $"({D(x)} | {D(y)} | {D(z)})";

    /// <summary>1–2: Addition · 3–4: Länge · 5–6: Skalarprodukt · 7–8: orthogonal machen · 9–10: Abstand zweier Punkte, Punkt auf einer Geraden.</summary>
    public static Exercise Vektoren(int level, int seed) => Sheet(Vectors, level, seed, "Vektoren", "Rechne. Schreibe nur die Zahl.", r =>
    {
        long C() => r.Next(-9, 10);
        switch (level)
        {
            case <= 2:
            {
                var (u, v) = ((C(), C(), C()), (C(), C(), C()));
                var i = r.Next(3);
                var name = "xyz"[i];
                var plus = level == 1 || r.Next(2) == 0;
                long[] uu = [u.Item1, u.Item2, u.Item3], vv = [v.Item1, v.Item2, v.Item3];
                return Num($"{V(uu[0], uu[1], uu[2])} {(plus ? "+" : "−")} {V(vv[0], vv[1], vv[2])}: Wie heißt die {name}-Koordinate des Ergebnisses?",
                    plus ? uu[i] + vv[i] : uu[i] - vv[i], "vektor-addition");
            }
            case <= 4:
            {
                var q = r.Pick(Quadruples);
                var k = level == 3 ? 1 : r.Next(1, 4);
                long[] c = r.Shuffled(new long[] { q.A * k, q.B * k, q.C * k }).Select(x => r.Next(2) == 0 ? -x : x).ToArray();
                return Num($"Wie lang ist der Vektor {V(c[0], c[1], c[2])}?", q.L * k, "laenge");
            }
            case <= 6:
            {
                var (a, b) = ((C(), C(), C()), (C(), C(), C()));
                return Num($"{V(a.Item1, a.Item2, a.Item3)} · {V(b.Item1, b.Item2, b.Item3)} = ? (Skalarprodukt)", a.Item1 * b.Item1 + a.Item2 * b.Item2 + a.Item3 * b.Item3, "skalarprodukt");
            }
            case <= 8:
            {
                // u · (v1, v2, t) = 0 → t = −(u1·v1 + u2·v2) / u3; with u3 = ±2, u1 is odd so one step of v1 makes it whole.
                var u3 = level == 7 ? (r.Next(2) == 0 ? 1 : -1) : (r.Next(2) == 0 ? 2 : -2);
                long u1 = C(), u2 = C(), v1 = C(), v2 = C();
                if (u3 % 2 == 0)
                {
                    if (u1 % 2 == 0) u1 += 1;
                    if ((u1 * v1 + u2 * v2) % 2 != 0) v1 += 1;
                }
                var t = -(u1 * v1 + u2 * v2) / u3;
                return Num($"Für welches t stehen {V(u1, u2, u3)} und ({D(v1)} | {D(v2)} | t) senkrecht aufeinander?", t, "orthogonal");
            }
            default:
            {
                if (r.Next(2) == 0)
                {
                    var q = r.Pick(Quadruples);
                    long[] a = [C(), C(), C()];
                    long[] d = r.Shuffled(new long[] { q.A, q.B, q.C }).Select(x => r.Next(2) == 0 ? -x : x).ToArray();
                    return Num($"Wie weit sind die Punkte A{V(a[0], a[1], a[2])} und B{V(a[0] + d[0], a[1] + d[1], a[2] + d[2])} voneinander entfernt?", q.L, "abstand");
                }
                long[] p = [C(), C(), C()], v = [Nz(r, -4, 4), Nz(r, -4, 4), Nz(r, -4, 4)];
                var tt = Nz(r, -5, 5);
                return Num($"g: x = {V(p[0], p[1], p[2])} + t·{V(v[0], v[1], v[2])}. Für welches t liegt der Punkt {V(p[0] + tt * v[0], p[1] + tt * v[1], p[2] + tt * v[2])} auf g?", tt, "gerade");
            }
        }
    });

    // ---------- Stochastik ----------
    public const string Stochastics = "de.mathe.stochastik";

    private static double Binomial(int n, double p, int k)
    {
        double c = 1;
        for (var i = 1; i <= k; i++) c = c * (n - k + i) / i;
        return c * Math.Pow(p, k) * Math.Pow(1 - p, n - k);
    }

    private static int NearMean(Random r, int n, double p)
    {
        var sd = Math.Sqrt(n * p * (1 - p));
        return Math.Clamp((int)Math.Round(n * p + (r.NextDouble() * 3 - 1.5) * sd), 0, n);
    }

    /// <summary>1–3: Erwartungswert und Standardabweichung · 4–7: P(X = k) · 8–10: P(X ≤ k) und P(X ≥ k).</summary>
    public static Exercise Stochastik(int level, int seed) => Sheet(Stochastics, level, seed, "Stochastik", "X ist binomialverteilt. Rechne und runde wie angegeben.", r =>
    {
        var n = r.Next(5, level <= 7 ? 21 : 31);
        var p = r.Next(1, 10) / 10.0;
        var pText = D((decimal)p);
        switch (level)
        {
            case <= 3:
                return level == 1 || r.Next(2) == 0
                    ? Num($"n = {n}, p = {pText}. Wie groß ist der Erwartungswert E(X)?", (decimal)Math.Round(n * p, 1), "erwartungswert")
                    : Num($"n = {n}, p = {pText}. Wie groß ist die Standardabweichung σ? (Runde auf zwei Nachkommastellen.)", Round(Math.Sqrt(n * p * (1 - p)), 2), "standardabweichung");
            case <= 7:
            {
                // k near the expected value, so the answer is not "0,000".
                int k;
                do k = NearMean(r, n, p); while (Binomial(n, p, k) < 0.005);
                return Num($"n = {n}, p = {pText}. Berechne P(X = {k}). (Runde auf drei Nachkommastellen.)", Round(Binomial(n, p, k), 3), "binomial");
            }
            default:
            {
                int k;
                double atMost;
                do
                {
                    k = Math.Min(NearMean(r, n, p), n - 1);
                    atMost = Enumerable.Range(0, k + 1).Sum(i => Binomial(n, p, i));
                } while (atMost is < 0.005 or > 0.995);
                return r.Next(2) == 0
                    ? Num($"n = {n}, p = {pText}. Berechne P(X ≤ {k}). (Runde auf drei Nachkommastellen.)", Round(atMost, 3), "kumuliert")
                    : Num($"n = {n}, p = {pText}. Berechne P(X ≥ {k + 1}). (Runde auf drei Nachkommastellen.)", Round(1 - atMost, 3), "kumuliert");
            }
        }
    });
}

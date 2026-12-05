namespace PaCo.Shared.Exercises;

/// <summary>
/// Naturwissenschaften, Klasse 7–12 (KMK Bildungsstandards Physik und Chemie, Kompetenzbereich Fachwissen/Erkenntnis-
/// gewinnung): calculations with formulas, so every answer is computed. Rounding is stated in the task.
/// </summary>
public static class ScienceGenerators
{
    private static Exercise Sheet(string topic, int level, int seed, string title, string instruction, Func<Random, Question> one) =>
        MathGenerators.Sheet(topic, level, seed, title, instruction, one);

    private static string D(decimal v) => MathSecondary.D(v);
    private static Question Num(string prompt, decimal answer, string skill) => Gen.Number(prompt, answer, skill);
    private static decimal Round(double v, int decimals) => Math.Round((decimal)v, decimals, MidpointRounding.AwayFromZero);

    // ---------- Physik ----------
    public const string Physics = "de.physik.formeln";

    /// <summary>
    /// 1–2: Geschwindigkeit · 3–4: Dichte · 5–6: Ohmsches Gesetz und elektrische Leistung · 7–8: Kraft, Gewichtskraft,
    /// Arbeit · 9–10: kinetische und potentielle Energie, Energie aus Leistung und Zeit.
    /// </summary>
    public static Exercise Physik(int level, int seed) => Sheet(Physics, level, seed, "Physik: mit Formeln rechnen",
        "Rechne mit der passenden Formel. Schreibe nur die Zahl in der angegebenen Einheit.", r =>
    {
        switch (level)
        {
            case <= 2:
            {
                var t = r.Next(1, 10);
                var v = r.Next(2, 30) * (level == 1 ? 10 : 1);
                return r.Next(3) switch
                {
                    0 => Num($"Ein Auto fährt {D(v * t)} km in {t} Stunden. Wie schnell ist es im Durchschnitt (in km/h)?", v, "geschwindigkeit"),
                    1 => Num($"Ein Zug fährt {t} Stunden lang mit {v} km/h. Wie weit kommt er (in km)?", v * t, "weg"),
                    _ => Num($"Ein Radfahrer fährt {D(v * t)} km mit {v} km/h. Wie lange braucht er (in Stunden)?", t, "zeit"),
                };
            }
            case <= 4:
            {
                var (name, rho) = r.Pick(new[] { ("Aluminium", 2.7m), ("Eisen", 7.9m), ("Wasser", 1.0m), ("Holz (Fichte)", 0.5m), ("Gold", 19.3m), ("Kupfer", 8.9m) });
                var volume = r.Next(2, 50) * 10;
                var mass = rho * volume;
                return r.Next(level == 3 ? 1 : 3) switch
                {
                    0 => Num($"Ein Körper aus {name} hat das Volumen {volume} cm³ und die Masse {D(mass)} g. Wie groß ist seine Dichte (in g/cm³)?", rho, "dichte"),
                    1 => Num($"{name} hat die Dichte {D(rho)} g/cm³. Wie schwer sind {volume} cm³ davon (in g)?", mass, "masse"),
                    _ => Num($"{name} hat die Dichte {D(rho)} g/cm³. Welches Volumen haben {D(mass)} g davon (in cm³)?", volume, "volumen"),
                };
            }
            case <= 6:
            {
                var i = r.Next(1, 20) / (level == 5 ? 1m : 10m);
                var res = r.Next(2, 50) * 10;
                var u = i * res;
                return r.Next(level == 5 ? 3 : 4) switch
                {
                    0 => Num($"An einem Widerstand von {res} Ω fließt ein Strom von {D(i)} A. Wie groß ist die Spannung (in V)?", u, "ohm"),
                    1 => Num($"An einem Widerstand liegt die Spannung {D(u)} V, es fließen {D(i)} A. Wie groß ist der Widerstand (in Ω)?", res, "ohm"),
                    2 => Num($"An einem Widerstand von {res} Ω liegt die Spannung {D(u)} V. Wie groß ist die Stromstärke (in A)?", i, "ohm"),
                    _ => Num($"Ein Gerät wird mit {D(u)} V betrieben und es fließen {D(i)} A. Wie groß ist seine Leistung (in W)?", u * i, "leistung"),
                };
            }
            case <= 8:
            {
                var m = r.Next(1, 100);
                var a = r.Next(1, 10);
                var s = r.Next(1, 20);
                return r.Next(3) switch
                {
                    0 => Num($"Ein Körper mit {m} kg wird mit {a} m/s² beschleunigt. Wie groß ist die Kraft (in N)?", m * a, "kraft"),
                    1 => Num($"Wie groß ist die Gewichtskraft eines Körpers mit {m} kg auf der Erde (g = 9,81 N/kg, in N, auf eine Nachkommastelle gerundet)?", Math.Round(m * 9.81m, 1, MidpointRounding.AwayFromZero), "gewichtskraft"),
                    _ => Num($"Eine Kiste wird mit {m * 10} N über {s} m geschoben. Wie viel Arbeit wird verrichtet (in J)?", m * 10 * s, "arbeit"),
                };
            }
            default:
            {
                var m = r.Next(1, 80);
                var v = r.Next(1, 30);
                var h = r.Next(1, 50);
                return r.Next(3) switch
                {
                    0 => Num($"Ein Körper mit {m} kg bewegt sich mit {v} m/s. Wie groß ist seine kinetische Energie (in J, auf eine Nachkommastelle gerundet)?", Round(0.5 * m * v * v, 1), "kinetische-energie"),
                    1 => Num($"Ein Körper mit {m} kg wird {h} m hochgehoben. Wie groß ist seine potentielle Energie (g = 9,81 N/kg, in J, auf eine Nachkommastelle gerundet)?", Round(m * 9.81 * h, 1), "potentielle-energie"),
                    _ => Num($"Ein Wasserkocher mit {m * 25} W läuft {v} Minuten. Wie viel Energie braucht er (in kJ, auf eine Nachkommastelle gerundet)?", Round(m * 25.0 * v * 60 / 1000, 1), "energie"),
                };
            }
        }
    });

    // ---------- Chemie ----------
    public const string Chemistry = "de.chemie.rechnen";

    private static readonly Dictionary<string, decimal> AtomicMass = new()
    {
        ["H"] = 1, ["C"] = 12, ["N"] = 14, ["O"] = 16, ["Na"] = 23, ["Mg"] = 24, ["S"] = 32, ["Cl"] = 35.5m, ["K"] = 39, ["Ca"] = 40, ["Fe"] = 56,
    };

    /// <summary>Formula as (element, count) parts, display text, German name.</summary>
    private static readonly ((string El, int N)[] Parts, string Formula, string Name)[] Compounds =
    [
        ([("H", 2), ("O", 1)], "H₂O", "Wasser"), ([("C", 1), ("O", 2)], "CO₂", "Kohlenstoffdioxid"), ([("Na", 1), ("Cl", 1)], "NaCl", "Natriumchlorid"),
        ([("O", 2)], "O₂", "Sauerstoff"), ([("N", 1), ("H", 3)], "NH₃", "Ammoniak"), ([("C", 1), ("H", 4)], "CH₄", "Methan"),
        ([("H", 2), ("S", 1), ("O", 4)], "H₂SO₄", "Schwefelsäure"), ([("Ca", 1), ("C", 1), ("O", 3)], "CaCO₃", "Calciumcarbonat"),
        ([("Mg", 1), ("O", 1)], "MgO", "Magnesiumoxid"), ([("H", 1), ("Cl", 1)], "HCl", "Chlorwasserstoff"), ([("K", 1), ("Cl", 1)], "KCl", "Kaliumchlorid"),
        ([("C", 6), ("H", 12), ("O", 6)], "C₆H₁₂O₆", "Traubenzucker (Glucose)"), ([("Fe", 2), ("O", 3)], "Fe₂O₃", "Eisen(III)-oxid"), ([("C", 2), ("H", 6), ("O", 1)], "C₂H₆O", "Ethanol"),
    ];

    private static decimal MolarMass(((string El, int N)[] Parts, string, string) c) => c.Parts.Sum(p => AtomicMass[p.El] * p.N);

    /// <summary>1–3: Atome zählen · 4–6: molare Masse · 7–8: Stoffmenge und Masse · 9–10: Konzentration und pH-Wert.</summary>
    public static Exercise Chemie(int level, int seed) => Sheet(Chemistry, level, seed, "Chemie: rechnen",
        "Rechne. Atommassen: H 1, C 12, N 14, O 16, Na 23, Mg 24, S 32, Cl 35,5, K 39, Ca 40, Fe 56 (in g/mol).", r =>
    {
        var c = r.Pick(Compounds);
        switch (level)
        {
            case <= 3:
            {
                var el = r.Pick(c.Parts);
                return level == 1 || r.Next(2) == 0
                    ? Num($"Wie viele {el.El}-Atome stecken in einem Teilchen {c.Formula} ({c.Name})?", el.N, "atome-zaehlen")
                    : Num($"Aus wie vielen Atomen besteht ein Teilchen {c.Formula} ({c.Name}) insgesamt?", c.Parts.Sum(p => p.N), "atome-zaehlen");
            }
            case <= 6:
                return Num($"Wie groß ist die molare Masse von {c.Formula} ({c.Name}) in g/mol?", MolarMass(c), "molare-masse");
            case <= 8:
            {
                var n = r.Next(1, 20) / (level == 7 ? 1m : 2m);
                var mm = MolarMass(c);
                return r.Next(2) == 0
                    ? Num($"Wie schwer sind {D(n)} mol {c.Formula} ({c.Name}) in g?", n * mm, "masse-aus-stoffmenge")
                    : Num($"Wie viel mol sind {D(n * mm)} g {c.Formula} ({c.Name})?", n, "stoffmenge");
            }
            default:
            {
                if (r.Next(2) == 0)
                {
                    var e = r.Next(1, 7);
                    return r.Next(2) == 0
                        ? Num($"Eine Salzsäure hat die Konzentration c(H₃O⁺) = 10⁻{MathSecondary.Sup(e).TrimStart('⁻')} mol/l. Welchen pH-Wert hat sie?", e, "ph-wert")
                        : Num($"Eine Lösung hat den pH-Wert {e}. Wie oft so viele H₃O⁺-Ionen hat sie wie eine Lösung mit pH {e + 2}?", 100, "ph-wert");
                }
                var mol = r.Next(1, 10) / 10m;
                var liters = r.Next(1, 5) / 2m;
                return Num($"{D(mol * liters)} mol Natriumchlorid werden in Wasser zu {D(liters)} l Lösung gelöst. Wie groß ist die Konzentration in mol/l?", mol, "konzentration");
            }
        }
    });
}

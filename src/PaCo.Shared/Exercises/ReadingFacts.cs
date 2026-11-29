namespace PaCo.Shared.Exercises;

/// <summary>
/// Reading comprehension with factual texts ("Sachtexte", Klasse 2–4) about native animals. Facts are fixed (and
/// checked: e.g. hedgehogs hibernate, squirrels only rest in winter), the selection and order of the sentences vary;
/// wrong answers come from the other animals, so guessing from general knowledge does not help.
/// </summary>
public static class ReadingFacts
{
    public const string TopicId = "de.lesen.sachtext";

    /// <param name="Night">Mainly out at night (else during the day) – the question only asks "tagsüber" or "nachts".</param>
    private sealed record Animal(string Name, string Article, string Lives, string Eats, bool Night, string Winter, string Feature);

    private static readonly Animal[] Animals =
    [
        new("Igel", "der", "in Gärten, Hecken und am Waldrand", "Käfer, Würmer und Schnecken", true, "hält Winterschlaf in einem Nest aus Laub", "hat auf dem Rücken viele tausend Stacheln"),
        new("Eichhörnchen", "das", "im Wald und in großen Parks", "Nüsse, Samen und Beeren", false, "hält nur Winterruhe und frisst von seinen versteckten Vorräten", "hat einen langen, buschigen Schwanz"),
        new("Fuchs", "der", "im Wald und am Feldrand in einem Bau", "Mäuse, Käfer und Früchte", true, "bleibt wach und jagt auch im Schnee", "hat ein rotbraunes Fell"),
        new("Marienkäfer", "der", "auf Wiesen und in Gärten", "Blattläuse", false, "versteckt sich mit vielen anderen unter Laub oder in Ritzen", "hat rote Flügel mit schwarzen Punkten"),
        new("Grasfrosch", "der", "an Teichen und auf feuchten Wiesen", "Insekten, Würmer und Schnecken", true, "fällt in eine Winterstarre", "legt seine Eier als Laich ins Wasser"),
        new("Waldkauz", "der", "in alten Bäumen mit Höhlen", "Mäuse und kleine Vögel", true, "bleibt hier und jagt weiter", "kann seinen Kopf sehr weit drehen"),
        new("Schwalbe", "die", "in Dörfern, oft in Ställen", "Insekten, die sie im Flug fängt", false, "fliegt im Herbst nach Afrika", "baut ihr Nest aus Lehm"),
        new("Honigbiene", "die", "in einem Bienenstock", "Nektar und Pollen von Blüten", false, "bleibt im Stock und wärmt sich mit den anderen Bienen", "macht aus Nektar Honig"),
    ];

    public static Exercise Generate(int level, int seed)
    {
        level = Levels.Clamp(level);
        var r = new Random(seed);
        var options = level <= 3 ? 3 : 4;
        var a = r.Pick(Animals);
        var others = Animals.Where(x => x != a).ToList();
        var The = char.ToUpperInvariant(a.Article[0]) + a.Article[1..];

        var sentences = new List<(string Key, string Text)>
        {
            ("lives", r.Next(2) == 0 ? $"{The} {a.Name} lebt {a.Lives}." : $"Man findet {(a.Article == "der" ? "den" : a.Article)} {a.Name} {a.Lives}."),
            ("eats", $"{The} {a.Name} frisst {a.Eats}."),
            ("active", $"Unterwegs ist {a.Article} {a.Name} vor allem {(a.Night ? "nachts" : "tagsüber")}."),
            ("winter", $"Und im Winter? {The} {a.Name} {a.Winter}."),
            ("feature", $"Das Besondere: {The} {a.Name} {a.Feature}."),
        };
        var count = level switch { <= 3 => 3, <= 6 => 4, _ => 5 };
        // "lives" first (introduces the animal), then a random selection in random order.
        var chosen = new List<(string Key, string Text)> { sentences[0] };
        chosen.AddRange(r.PickDistinct(sentences.Skip(1).ToList(), count - 1));
        chosen = [chosen[0], .. r.Shuffled(chosen.Skip(1))];

        var q = new List<Question>();
        foreach (var (key, _) in chosen)
        {
            q.Add(key switch
            {
                "lives" => Gen.Choice(r, $"Wo lebt {a.Article} {a.Name}?", a.Lives, Unlike(a.Lives, others.Select(o => o.Lives)), options, "wo"),
                "eats" => Gen.Choice(r, $"Was frisst {a.Article} {a.Name}?", a.Eats, Unlike(a.Eats, others.Select(o => o.Eats)), options, "was"),
                "active" => Gen.Choice(r, $"Wann ist {a.Article} {a.Name} vor allem unterwegs?", a.Night ? "nachts" : "tagsüber", ["nachts", "tagsüber"], 2, "wann"),
                "winter" => Gen.Choice(r, $"Was macht {a.Article} {a.Name} im Winter?", Cap(a.Winter), Unlike(a.Winter, others.Select(o => o.Winter)).Select(Cap), options, "winter"),
                _ => Gen.Choice(r, $"Was ist besonders {(a.Article == "die" ? "an der" : "am")} {a.Name}?", Cap(a.Feature), Unlike(a.Feature, others.Select(o => o.Feature)).Select(Cap), options, "merkmal"),
            });
        }
        if (level >= 5)
        {
            // True/false about a fact that belongs to a different animal (or the real one).
            var truth = r.Next(2) == 0;
            var fact = truth ? a.Eats : r.Pick(Unlike(a.Eats, others.Select(o => o.Eats)).ToList());
            q.Add(new Question
            {
                Prompt = $"Stimmt das? „{The} {a.Name} frisst {fact}.“", Kind = AnswerKind.Choice,
                Answer = truth && chosen.Any(c => c.Key == "eats") ? "richtig" : truth ? "steht nicht im Text" : "falsch",
                Options = level >= 8 ? ["richtig", "falsch", "steht nicht im Text"] : ["richtig", "falsch"],
                Skill = "richtig-falsch",
            });
            // Below level 8 there is no "not in the text" option: then only ask about facts in the text.
            if (level < 8 && q[^1].Answer == "steht nicht im Text") q.RemoveAt(q.Count - 1);
        }

        return new Exercise
        {
            TopicId = TopicId, Level = level, Seed = seed, Title = $"{The} {a.Name}",
            Instruction = "Lies den Sachtext. Beantworte dann die Fragen.",
            Passage = string.Join(" ", chosen.Select(c => c.Text)),
            Questions = q,
        };
    }

    private static string Cap(string s) => char.ToUpperInvariant(s[0]) + s[1..];

    /// <summary>
    /// Only wrong answers that share no content word with the right one – "Insekten, Würmer und Schnecken" is no
    /// fair wrong answer when the text says "Käfer, Würmer und Schnecken".
    /// </summary>
    private static IEnumerable<string> Unlike(string answer, IEnumerable<string> candidates)
    {
        static HashSet<string> Words(string s) => s.ToLowerInvariant().Split([' ', ',', '.'], StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length > 4).ToHashSet();
        var mine = Words(answer);
        return candidates.Where(c => !Words(c).Overlaps(mine));
    }
}

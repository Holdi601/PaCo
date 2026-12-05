namespace PaCo.Shared.Exercises;

/// <summary>
/// Deutsch "Sprache und Sprachgebrauch untersuchen" and "Rechtschreibung" (Klasse 1–4): word classes in freshly built
/// sentences, articles, plurals, tenses, spelling. Distractors are built by rules from the right answer, so there are
/// endless combinations – and real forms that could also be right (e.g. dative plural "Tellern") are never offered.
/// </summary>
public static class LanguageGenerators
{
    private sealed record Noun(string Article, string Word, string Plural);

    private static readonly Noun[] Nouns =
    [
        new("der", "Hund", "Hunde"), new("die", "Katze", "Katzen"), new("das", "Haus", "Häuser"), new("der", "Baum", "Bäume"),
        new("das", "Kind", "Kinder"), new("der", "Ball", "Bälle"), new("das", "Buch", "Bücher"), new("die", "Maus", "Mäuse"),
        new("der", "Apfel", "Äpfel"), new("der", "Vogel", "Vögel"), new("das", "Auto", "Autos"), new("die", "Blume", "Blumen"),
        new("der", "Tisch", "Tische"), new("der", "Stuhl", "Stühle"), new("die", "Schule", "Schulen"), new("der", "Fisch", "Fische"),
        new("die", "Hand", "Hände"), new("das", "Ei", "Eier"), new("das", "Pferd", "Pferde"), new("die", "Kuh", "Kühe"),
        new("die", "Biene", "Bienen"), new("die", "Brille", "Brillen"), new("der", "Teller", "Teller"), new("das", "Fenster", "Fenster"),
        new("die", "Tür", "Türen"), new("der", "Zug", "Züge"), new("das", "Schiff", "Schiffe"), new("die", "Nuss", "Nüsse"),
        new("der", "Fuß", "Füße"), new("die", "Straße", "Straßen"), new("der", "Stern", "Sterne"), new("das", "Bett", "Betten"),
        new("die", "Uhr", "Uhren"), new("der", "Löffel", "Löffel"), new("die", "Gabel", "Gabeln"), new("der", "Garten", "Gärten"),
        new("die", "Wiese", "Wiesen"), new("der", "Bruder", "Brüder"), new("die", "Mutter", "Mütter"), new("die", "Stadt", "Städte"),
        new("der", "Wald", "Wälder"), new("das", "Blatt", "Blätter"), new("die", "Mücke", "Mücken"), new("die", "Katze", "Katzen"),
        new("der", "Sack", "Säcke"), new("die", "Tasse", "Tassen"), new("die", "Brücke", "Brücken"), new("die", "Ziege", "Ziegen"),
    ];

    private static readonly Noun[] Subjects = Nouns.Where(n => n.Word is "Hund" or "Katze" or "Pferd" or "Vogel" or "Kind" or "Maus" or "Biene" or "Ziege" or "Kuh" or "Fisch").ToArray();

    private static readonly string[] Adjectives = ["kleine", "große", "müde", "fröhliche", "schnelle", "alte", "junge", "hungrige", "lustige", "freche"];

    private static readonly string[] SimpleVerbs = ["läuft", "springt", "schläft", "spielt", "sitzt", "wartet", "rennt", "schaut", "tanzt", "ruht"];

    private static readonly string[] Places = ["im Garten", "auf der Wiese", "am Teich", "im Stall", "unter dem Baum", "vor dem Haus", "neben dem Zaun", "hinter der Hecke"];

    // ---------- Wortarten ----------
    public const string WordClasses = "de.deutsch.wortarten";

    public static Exercise Wortarten(int level, int seed)
    {
        var r = new Random(seed);
        var qs = new List<Question>();
        var kinds = level <= 3 ? new[] { "Nomen" } : level <= 5 ? new[] { "Nomen", "Verb" } : new[] { "Nomen", "Verb", "Adjektiv" };
        for (var i = 0; i < 6; i++)
        {
            var n = r.Pick(Subjects);
            var adj = r.Pick(Adjectives);
            var verb = r.Pick(SimpleVerbs);
            var place = r.Pick(Places);
            var art = char.ToUpperInvariant(n.Article[0]) + n.Article[1..];
            var sentence = $"{art} {adj} {n.Word} {verb} {place}.";
            if (level >= 8 && r.Next(2) == 0)
            {
                // Count the nouns (subject + the one in the place phrase).
                qs.Add(Gen.Number($"Wie viele Nomen hat der Satz? „{sentence}“", 2, "nomen-zaehlen"));
                continue;
            }
            var kind = r.Pick(kinds);
            if (level >= 4 && i % 2 == 1)
            {
                // Tap all words of the kind in the sentence (several can be right: the noun in the place phrase too).
                var words = SentenceGenerators.Words(sentence);
                var right = kind switch { "Nomen" => [n.Word, words[^1]], "Verb" => [verb], _ => new[] { adj } };
                var plural = kind switch { "Nomen" => "Nomen", "Verb" => "Verben", _ => "Adjektive" };
                qs.Add(new Question
                {
                    Prompt = $"Tippe alle {plural} an.", Kind = AnswerKind.Choice, Multiple = true, Inline = true, Options = words,
                    Answer = Answers.Lines(right.Distinct()), Skill = kind.ToLowerInvariant() + "-alle",
                });
                continue;
            }
            var answer = kind switch { "Nomen" => n.Word, "Verb" => verb, _ => adj };
            // Options only from article/adjective/noun/verb – the noun in the place phrase would be a second right answer.
            var opts = new[] { art, adj, n.Word, verb }.Where(o => o != answer).ToList();
            var take = level <= 2 ? 2 : 3;
            var choice = Gen.Choice(r, $"Welches Wort ist ein {kind}? „{sentence}“", answer, opts, take + 1, kind.ToLowerInvariant());
            qs.Add(choice);
        }
        return new Exercise { TopicId = WordClasses, Level = level, Seed = seed, Title = "Wortarten", Instruction = "Lies den Satz und finde das richtige Wort.", Questions = qs };
    }

    // ---------- Artikel ----------
    public const string Articles = "de.deutsch.artikel";

    public static Exercise Artikel(int level, int seed)
    {
        var r = new Random(seed);
        var words = r.PickDistinct(Nouns.DistinctBy(n => n.Word).ToList(), 8);
        return new Exercise
        {
            TopicId = Articles, Level = level, Seed = seed, Title = "Der, die oder das?", Instruction = "Wähle den richtigen Begleiter.",
            Questions = words.Select(n => new Question { Prompt = $"___ {n.Word}", Kind = AnswerKind.Choice, Answer = n.Article, Options = ["der", "die", "das"], Skill = "artikel" }).ToList(),
        };
    }

    // ---------- Mehrzahl ----------
    public const string Plurals = "de.deutsch.mehrzahl";

    public static Exercise Mehrzahl(int level, int seed)
    {
        var r = new Random(seed);
        var words = r.PickDistinct(Nouns.DistinctBy(n => n.Word).ToList(), 6);
        var qs = words.Select(n =>
        {
            if (level >= 6 && r.Next(2) == 0)
                return new Question { Prompt = $"Schreibe die Mehrzahl: {n.Article} {n.Word} → die ___", Kind = AnswerKind.Text, Answer = n.Plural, Skill = "mehrzahl-schreiben" };
            return Gen.Choice(r, $"Wie heißt die Mehrzahl von „{n.Article} {n.Word}“?", "die " + n.Plural, WrongPlurals(n).Select(p => "die " + p), level <= 3 ? 3 : 4, "mehrzahl");
        }).ToList();
        return new Exercise { TopicId = Plurals, Level = level, Seed = seed, Title = "Einzahl und Mehrzahl", Instruction = "Finde die Mehrzahl.", Questions = qs };
    }

    private static IEnumerable<string> WrongPlurals(Noun n)
    {
        // Plausible mistakes only (no "Blumeer"); never forms that could also be right, like the dative plural "Tellern".
        var w = n.Word;
        var umlaut = Umlaut(w);
        List<string> list = w.EndsWith('e') ? [w + "s", umlaut + "n", w[..^1] + "er"]
            : w.EndsWith("el") || w.EndsWith("er") || w.EndsWith("en") ? [w + "s", w + "e", umlaut, umlaut + "s"]
            : [w + "e", w + "s", w + "er", w + "en", umlaut + "e", umlaut + "er"];
        return list.Where(p => p != n.Plural && p != w && !p.Contains("sss")).Distinct();
    }

    private static string Umlaut(string w)
    {
        var i = w.IndexOfAny(['a', 'o', 'u']);
        if (w.Contains("au")) return w.Replace("au", "äu");
        return i < 0 ? w : w[..i] + (w[i] switch { 'a' => 'ä', 'o' => 'ö', _ => 'ü' }) + w[(i + 1)..];
    }

    // ---------- Zeitformen ----------
    private sealed record Verb(string Present, string Past, string Participle, bool Sein, bool Strong);

    private static readonly Verb[] Verbs =
    [
        new("geht", "ging", "gegangen", true, true), new("läuft", "lief", "gelaufen", true, true), new("springt", "sprang", "gesprungen", true, true),
        new("schwimmt", "schwamm", "geschwommen", true, true), new("kommt", "kam", "gekommen", true, true), new("fährt", "fuhr", "gefahren", true, true),
        new("fliegt", "flog", "geflogen", true, true), new("singt", "sang", "gesungen", false, true), new("trinkt", "trank", "getrunken", false, true),
        new("isst", "aß", "gegessen", false, true), new("liest", "las", "gelesen", false, true), new("sieht", "sah", "gesehen", false, true),
        new("schreibt", "schrieb", "geschrieben", false, true), new("findet", "fand", "gefunden", false, true), new("ruft", "rief", "gerufen", false, true),
        new("schläft", "schlief", "geschlafen", false, true), new("spielt", "spielte", "gespielt", false, false), new("malt", "malte", "gemalt", false, false),
        new("lacht", "lachte", "gelacht", false, false), new("baut", "baute", "gebaut", false, false), new("kauft", "kaufte", "gekauft", false, false),
        new("holt", "holte", "geholt", false, false), new("tanzt", "tanzte", "getanzt", false, false), new("turnt", "turnte", "geturnt", false, false),
    ];

    public const string Tenses = "de.deutsch.zeitformen";

    /// <summary>1–4: Präteritum (Vergangenheit) wählen · 5–6: hat oder ist? · 7–8: Partizip wählen · 9–10: Präteritum selbst schreiben.</summary>
    public static Exercise Zeitformen(int level, int seed)
    {
        var r = new Random(seed);
        string[] names = ["Mia", "Ben", "Lina", "Emil", "Aylin", "Jonas", "Clara", "Yusuf"];
        var qs = new List<Question>();
        foreach (var v in r.PickDistinct(Verbs, 6))
        {
            var who = r.Pick(names);
            var stem = v.Present.EndsWith("t") ? v.Present[..^1] : v.Present;
            switch (level)
            {
                case <= 4:
                    qs.Add(Gen.Choice(r, $"Heute {v.Present} {who}. Gestern ___ {who}.", v.Past,
                        new[] { stem + "te", v.Present, v.Participle, v.Strong ? stem + "t" : stem + "elte" }.Where(x => x != v.Past), level <= 2 ? 3 : 4, "praeteritum"));
                    break;
                case <= 6:
                    qs.Add(new Question { Prompt = $"Gestern ___ {who} {v.Participle}.", Kind = AnswerKind.Choice, Answer = v.Sein ? "ist" : "hat", Options = ["hat", "ist"], Skill = "hilfsverb" });
                    break;
                case <= 8:
                    qs.Add(Gen.Choice(r, $"Gestern {(v.Sein ? "ist" : "hat")} {who} ___.", v.Participle,
                        new[] { "ge" + stem + "t", "ge" + stem + "en", v.Past, v.Present }.Where(x => x != v.Participle), 4, "partizip"));
                    break;
                default:
                    qs.Add(new Question { Prompt = $"Schreibe in der Vergangenheit: Heute {v.Present} {who}. Gestern ___ {who}.", Kind = AnswerKind.Text, Answer = v.Past, Skill = "praeteritum-schreiben" });
                    break;
            }
        }
        return new Exercise { TopicId = Tenses, Level = level, Seed = seed, Title = "Zeitformen", Instruction = "Setze das richtige Wort ein.", Questions = qs };
    }

    // ---------- Rechtschreibung ----------
    public const string Spelling = "de.deutsch.rechtschreibung";

    public static Exercise Rechtschreibung(int level, int seed)
    {
        var r = new Random(seed);
        var qs = new List<Question>();
        var pool = Nouns.DistinctBy(n => n.Word).Where(n => Misspell(n.Word).Count() >= 2).ToList();
        var picked = r.PickDistinct(pool, 6);
        for (var i = 0; i < picked.Count; i++)
        {
            var n = picked[i];
            if (level >= 6 && i % 2 == 1)
            {
                // Several words, some right, some wrong: pick all that are written correctly.
                var others = r.PickDistinct(pool, 3, [n]);
                var right = new List<string> { n.Word };
                var options = new List<string> { n.Word };
                foreach (var o in others)
                {
                    if (r.Next(2) == 0) { right.Add(o.Word); options.Add(o.Word); }
                    else options.Add(r.Pick(Misspell(o.Word).ToList()));
                }
                if (right.Count == options.Count) options[^1] = r.Pick(Misspell(others[^1].Word).ToList()); // at least one wrong
                right.RemoveAll(w => !options.Contains(w));
                qs.Add(new Question
                {
                    Prompt = "Welche Wörter sind richtig geschrieben? Wähle alle richtigen.", Kind = AnswerKind.Choice, Multiple = true,
                    Options = r.Shuffled(options), Answer = Answers.Lines(right), Skill = "schreibung-alle",
                });
                continue;
            }
            qs.Add(Gen.Choice(r, "Welches Wort ist richtig geschrieben?", n.Word, Misspell(n.Word), level <= 3 ? 3 : 4, "schreibung"));
        }
        return new Exercise { TopicId = Spelling, Level = level, Seed = seed, Title = "Richtig schreiben", Instruction = "Finde das richtig geschriebene Wort.", Questions = qs };
    }

    /// <summary>Typical spelling mistakes of the word (never the word itself).</summary>
    internal static IEnumerable<string> Misspell(string w)
    {
        var v = new List<string> { char.ToLowerInvariant(w[0]) + w[1..] }; // nouns are written with a capital letter
        if (w.Contains("ie")) v.Add(w.Replace("ie", "i"));
        if (w.Contains("ei")) v.Add(w.Replace("ei", "ie"));
        if (w.Contains("ck")) v.Add(w.Replace("ck", "k"));
        if (w.Contains("ß")) { v.Add(w.Replace("ß", "ss")); v.Add(w.Replace("ß", "s")); }
        if (w.Contains("tz")) v.Add(w.Replace("tz", "z"));
        if (w.Contains('ä')) v.Add(w.Replace('ä', 'e'));
        if (w.Contains("äu")) v.Add(w.Replace("äu", "eu"));
        foreach (var d in new[] { "ll", "nn", "mm", "tt", "ss", "pp", "ff" })
            if (w.Contains(d)) v.Add(w.Replace(d, d[..1]));
        if (w.Contains("uh")) v.Add(w.Replace("uh", "u"));
        if (w.EndsWith('d')) v.Add(w[..^1] + "t");
        if (w.EndsWith('g')) v.Add(w[..^1] + "k");
        if (w.EndsWith('b')) v.Add(w[..^1] + "p");
        return v.Where(x => x != w).Distinct();
    }
}

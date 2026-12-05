namespace PaCo.Shared.Exercises;

/// <summary>
/// Deutsch with whole sentences (Klasse 1–4): "Stolperwörter" (find the word that does not belong) and "Lückenwörter"
/// (fill in the missing word / the missing letters). The sentences are correct; the generators only ever insert or
/// hide words in ways that keep exactly one right answer.
/// </summary>
public static class SentenceGenerators
{
    /// <summary>Short sentences (levels 1–3).</summary>
    private static readonly string[] Short =
    [
        "Der Hund bellt laut.", "Die Katze trinkt Milch.", "Im Winter fällt Schnee.", "Wir gehen in die Schule.",
        "Der Ball ist rund.", "Mama backt einen Kuchen.", "Das Baby schläft im Bett.", "Die Sonne scheint hell.",
        "Der Fisch schwimmt im Wasser.", "Ich putze meine Zähne.", "Der Bus hält an.", "Die Kuh gibt Milch.",
        "Oma liest ein Buch.", "Autos haben vier Räder.", "Die Blume braucht Wasser.", "Der Vogel baut ein Nest.",
        "Im Sommer ist es warm.", "Der Apfel ist rot.", "Papa kocht heute Suppe.", "Die Biene sammelt Nektar.",
        "Wir spielen im Garten.", "Der Mond leuchtet nachts.", "Das Pferd frisst Heu.", "Ich trinke gern Kakao.",
        "Die Ente schwimmt im Teich.", "Der Bäcker backt Brot.", "Am Abend wird es dunkel.", "Mein Bruder spielt Fußball.",
        "Der Schnee ist kalt.", "Die Maus frisst den Käse.", "Das Kind malt ein Bild.", "Der Frosch springt ins Wasser.",
    ];

    /// <summary>Medium sentences (levels 4–6).</summary>
    private static readonly string[] Medium =
    [
        "Wir fahren jeden Morgen mit dem Bus zur Schule.", "Ein Flugzeug kann über die Wolken fliegen.",
        "Motorradfahrer müssen immer einen Helm tragen.", "Der Kapitän steuert das große Schiff in den Hafen.",
        "Ein Hubschrauber kann in der Luft stehen bleiben.", "Im Herbst fallen die bunten Blätter von den Bäumen.",
        "Die Kinder bauen im Winter einen großen Schneemann.", "Meine Schwester füttert jeden Tag ihre zwei Kaninchen.",
        "Nach der Schule machen wir zuerst unsere Hausaufgaben.", "Der Igel sucht im Laub nach Käfern und Würmern.",
        "Am Wochenende besuchen wir unsere Großeltern auf dem Land.", "Die Feuerwehr kommt mit Blaulicht und lauter Sirene.",
        "Im Zoo haben wir Elefanten und Giraffen gesehen.", "Der Bauer fährt mit dem Traktor auf das Feld.",
        "Vor dem Essen waschen wir uns die Hände.", "Die Lehrerin schreibt einen langen Satz an die Tafel.",
        "Im Sommer gehen wir oft ins Schwimmbad.", "Der Hund wartet vor der Tür auf sein Futter.",
        "Mein Freund hat heute Geburtstag und feiert eine Party.", "Im Frühling blühen auf der Wiese viele Blumen.",
        "Der Briefträger bringt jeden Morgen die Post.", "Die Eichhörnchen sammeln im Herbst Nüsse für den Winter.",
        "Unsere Katze schläft am liebsten auf dem warmen Sofa.", "Wir packen den Koffer für die Reise ans Meer.",
        "In der Pause spielen die Kinder auf dem Schulhof.", "Der Mond ist nachts am Himmel zu sehen.",
        "Beim Fahrradfahren muss man auf den Verkehr achten.", "Die Ärztin untersucht das kranke Kind ganz genau.",
    ];

    /// <summary>Long sentences (levels 7–10).</summary>
    private static readonly string[] Long =
    [
        "Wenn es dunkel ist, müssen am Fahrrad das Vorderlicht und das Rücklicht an sein.",
        "Der Chef auf einem Schiff heißt Kapitän und trägt die Verantwortung für alle.",
        "Bevor wir über die Straße gehen, schauen wir zuerst nach links und dann nach rechts.",
        "Die Raupe frisst viele Blätter, bevor sie sich in einen Schmetterling verwandelt.",
        "In der Bücherei darf man sich Bücher ausleihen und muss sie später zurückbringen.",
        "Mein Onkel arbeitet als Koch in einem großen Restaurant in der Stadt.",
        "Am Strand haben wir Muscheln gesammelt und eine Sandburg mit Graben gebaut.",
        "Die Zugvögel fliegen im Herbst in den warmen Süden und kommen im Frühling zurück.",
        "Nachdem wir den Kuchen gebacken hatten, durften wir die Schüssel auslecken.",
        "Der Förster kennt jeden Weg im Wald und weiß, wo die Rehe schlafen.",
        "Weil meine Oma Geburtstag hat, malen wir ihr ein schönes Bild.",
        "Im Museum haben wir das Skelett eines riesigen Dinosauriers bestaunt.",
        "Wer ein Haustier hat, muss jeden Tag für Futter und frisches Wasser sorgen.",
        "Die Feuerwehrleute tragen schwere Schutzanzüge, damit sie sich nicht verbrennen.",
        "Wenn die Ampel rot ist, müssen alle Autos und Fußgänger stehen bleiben.",
        "Unser Lehrer hat uns erklärt, warum die Blätter im Herbst bunt werden.",
        "Die Astronautin schaut aus dem Fenster der Raumstation auf die Erde hinunter.",
        "Im Winter halten Igel einen langen Winterschlaf in einem Haufen aus Laub.",
        "Am Sonntag frühstückt unsere ganze Familie gemeinsam mit frischen Brötchen.",
        "Die Bienen fliegen von Blüte zu Blüte und sammeln dabei süßen Nektar.",
        "Als das Gewitter kam, sind wir ganz schnell ins Haus gelaufen.",
        "Weil es die ganze Nacht geschneit hat, bauen wir heute einen Schneemann.",
        "Mein großer Bruder übt jeden Abend auf seiner Gitarre ein neues Lied.",
        "Auf dem Bauernhof haben wir gesehen, wie die Kühe gemolken werden.",
    ];

    /// <summary>Nouns that make no sense in any of the sentences – singular, and never with a plural of the same form ("die Kissen").</summary>
    private static readonly (string Article, string Word)[] OddNouns =
    [
        ("die", "Banane"), ("der", "Luftballon"), ("die", "Hupe"), ("die", "Rakete"), ("das", "Krokodil"), ("die", "Teekanne"),
        ("die", "Zahnbürste"), ("die", "Gurke"), ("die", "Trompete"), ("die", "Socke"), ("der", "Kaktus"), ("der", "Pinguin"),
        ("der", "Regenschirm"), ("das", "Zebra"), ("die", "Tomate"), ("die", "Schaukel"), ("der", "Löwe"), ("die", "Schnecke"),
        ("die", "Klingel"), ("der", "Kochtopf"), ("die", "Zitrone"), ("das", "Nilpferd"), ("das", "Sofa"), ("das", "Kamel"),
    ];

    /// <summary>Verbs for the higher levels: a second verb never fits into the sentence.</summary>
    private static readonly string[] OddVerbs = ["hüpft", "klebt", "niest", "quakt", "bellt", "gähnt", "brummt", "piepst", "wackelt", "kichert"];

    /// <summary>
    /// Words after which a noun must follow, with the genders a noun right behind them could have ("der" also stands for
    /// "in der Stadt"). A Stolperwort put there gets another gender – so it can never look like the right word and the
    /// sentence's own noun like the odd one ("Der Besen Mond …", "im Kochtopf Bett").
    /// </summary>
    private static readonly Dictionary<string, string[]> Determiners = new(StringComparer.OrdinalIgnoreCase)
    {
        ["der"] = ["der", "die"], ["die"] = ["die"], ["das"] = ["das"], ["den"] = ["der"], ["dem"] = ["der", "das"],
        ["des"] = ["der", "das"], ["ein"] = ["der", "das"], ["eine"] = ["die"], ["einen"] = ["der"], ["einem"] = ["der", "das"],
        ["eines"] = ["der", "das"], ["mein"] = ["der", "das"], ["meine"] = ["die"], ["unser"] = ["der", "das"], ["unsere"] = ["die"],
        ["ihre"] = ["die"], ["seiner"] = ["die"], ["im"] = ["der", "das"], ["am"] = ["der", "das"], ["zum"] = ["der", "das"],
        ["zur"] = ["die"], ["ins"] = ["das"], ["beim"] = ["der", "das"], ["vom"] = ["der", "das"],
    };

    private static string[] Pool(int level) => level <= 3 ? Short : level <= 6 ? Medium : Long;

    /// <summary>The words of a sentence without punctuation.</summary>
    public static string[] Words(string sentence) =>
        sentence.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => w.Trim('.', ',', '!', '?', ':', ';')).Where(w => w.Length > 0).ToArray();

    // ---------- Stolperwörter ----------
    public const string OddWord = "de.deutsch.stolperwoerter";

    /// <summary>
    /// "In jedem Satz ist ein Wort, das nicht passt." 1–3: short sentences, 4–6: longer ones, 7–10: long sentences and also
    /// verbs as Stolperwörter. The child taps the word (the sentence is shown as a row of word buttons).
    /// </summary>
    public static Exercise Stolperwoerter(int level, int seed)
    {
        var r = new Random(seed);
        var qs = new List<Question>();
        foreach (var sentence in r.PickDistinct(Pool(level), 6))
        {
            var words = Words(sentence).ToList();
            var useVerb = level >= 7 && r.Next(2) == 0;
            bool Unrelated(string o) => !words.Any(w => w.Contains(o, StringComparison.OrdinalIgnoreCase) || (w.Length >= 4 && o.Contains(w, StringComparison.OrdinalIgnoreCase)));
            string odd;
            int at;
            if (useVerb)
            {
                odd = r.Pick(OddVerbs.Where(Unrelated).ToList());
                at = 1 + r.Next(words.Count);
            }
            else
            {
                // Right behind an article with a gender that does not fit it (see Determiners), or at the very end
                // (a bare noun after the last word never fits either).
                at = r.Pick(Enumerable.Range(1, words.Count).Where(i => i == words.Count || Determiners.ContainsKey(words[i - 1])).ToList());
                var fits = at < words.Count ? Determiners[words[at - 1]] : [];
                odd = r.Pick(OddNouns.Where(o => Unrelated(o.Word) && !fits.Contains(o.Article)).Select(o => o.Word).ToList());
            }
            words.Insert(at, odd);
            qs.Add(new Question { Prompt = "Welches Wort passt nicht?", Kind = AnswerKind.Choice, Inline = true, Options = words, Answer = odd, Skill = useVerb ? "stolperwort-verb" : "stolperwort" });
        }
        return new Exercise
        {
            TopicId = OddWord, Level = level, Seed = seed, Title = "Stolperwörter",
            Instruction = "In jedem Satz steht ein Wort, das nicht hineinpasst. Tippe dieses Stolperwort an.", Questions = qs,
        };
    }

    // ---------- Lückenwörter ----------
    public const string Gaps = "de.deutsch.lueckenwoerter";

    /// <summary>
    /// A word is missing in the sentence. 1–4: pick the correctly written word (the others are typical mistakes),
    /// 5–6: one tricky spot is missing – write the whole word, 7–8: two spots, 9–10: all tricky spots.
    /// </summary>
    public static Exercise Lueckenwoerter(int level, int seed)
    {
        var r = new Random(seed);
        var qs = new List<Question>();
        foreach (var sentence in r.PickDistinct(Pool(level).Concat(level >= 5 ? Short : []).ToList(), 6))
        {
            var words = Words(sentence);
            // A noun inside the sentence (capital letter, not the first word) with at least two typical mistakes.
            var nouns = words.Skip(1).Where(w => w.Length >= 3 && char.IsUpper(w[0]) && LanguageGenerators.Misspell(w).Count() >= 2).Distinct().ToList();
            if (nouns.Count == 0) continue;
            var word = r.Pick(nouns);
            if (level <= 4)
            {
                var gapped = ReplaceWord(sentence, word, "___");
                qs.Add(Gen.Choice(r, gapped, word, LanguageGenerators.Misspell(word), level <= 2 ? 3 : 4, "lueckenwort"));
            }
            else
            {
                var masked = Mask(word, r, level <= 6 ? 1 : level <= 8 ? 2 : 9);
                qs.Add(new Question { Prompt = ReplaceWord(sentence, word, masked), Kind = AnswerKind.Text, Answer = word, Skill = "lueckenwort-schreiben" });
            }
        }
        return new Exercise
        {
            TopicId = Gaps, Level = level, Seed = seed, Title = "Lückenwörter",
            Instruction = level <= 4 ? "Welches Wort gehört in die Lücke? Achte darauf, wie es richtig geschrieben wird."
                : "Im Satz fehlen Buchstaben. Schreibe das ganze Wort richtig auf.",
            Questions = qs,
        };
    }

    private static string ReplaceWord(string sentence, string word, string with)
    {
        var parts = sentence.Split(' ');
        for (var i = 1; i < parts.Length; i++)
        {
            if (parts[i].Trim('.', ',', '!', '?', ':', ';') != word) continue;
            parts[i] = parts[i].Replace(word, with);
            break;
        }
        return string.Join(' ', parts);
    }

    /// <summary>The tricky spots (ie, ck, tz, ß, double letters, umlauts, stretching h, hard endings) replaced by "_".</summary>
    public static string Mask(string word, Random r, int spots)
    {
        var lower = word.ToLowerInvariant();
        var found = new List<(int At, int Length)>();
        foreach (var s in new[] { "ie", "ei", "eu", "äu", "au", "ck", "tz", "ß", "ah", "eh", "oh", "uh", "äh", "öh", "üh" })
            for (var i = lower.IndexOf(s, StringComparison.Ordinal); i >= 0; i = lower.IndexOf(s, i + 1, StringComparison.Ordinal))
                found.Add((i, s.Length));
        for (var i = 1; i < lower.Length; i++)
            if (lower[i] == lower[i - 1] && char.IsLetter(lower[i])) found.Add((i - 1, 2));
        for (var i = 0; i < lower.Length; i++)
            if (lower[i] is 'ä' or 'ö' or 'ü') found.Add((i, 1));
        if (lower[^1] is 'd' or 'g' or 'b') found.Add((lower.Length - 1, 1));
        // Overlapping spots (e.g. "ie" inside "eie") would hide too much: keep the first of each.
        var chosen = new List<(int At, int Length)>();
        foreach (var f in r.Shuffled(found.Distinct()))
            if (chosen.Count < spots && !chosen.Any(c => f.At < c.At + c.Length && c.At < f.At + f.Length))
                chosen.Add(f);
        if (chosen.Count == 0)
        {
            var vowels = Enumerable.Range(1, word.Length - 1).Where(i => "aeiou".Contains(lower[i])).ToList();
            chosen.Add((vowels.Count > 0 ? r.Pick(vowels) : word.Length - 1, 1));
        }
        var chars = word.ToCharArray();
        foreach (var (at, len) in chosen)
            for (var i = at; i < at + len; i++) chars[i] = '_';
        return new string(chars);
    }
}

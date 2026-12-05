namespace PaCo.Shared.Exercises;

/// <summary>
/// Englisch als erste Fremdsprache (Klasse 5–10; KMK Bildungsstandards erste Fremdsprache, Verfügbarkeit sprachlicher
/// Mittel): irregular verbs, tenses with signal words, comparison of adjectives, if-clauses, vocabulary. Instructions
/// in German, content in English – never machine-translated.
/// </summary>
public static class EnglishGenerators
{
    private static Exercise Make(string topic, int level, int seed, string title, string instruction, Func<Random, Question?> one, int count = 6)
    {
        var r = new Random(seed);
        var qs = new List<Question>();
        var seen = new HashSet<string>();
        for (var guard = 0; qs.Count < count && guard < count * 30; guard++)
            if (one(r) is { } q && seen.Add(q.Prompt))
                qs.Add(q);
        return new Exercise { TopicId = topic, Level = level, Seed = seed, Title = title, Instruction = instruction, Questions = qs };
    }

    // ---------- Irregular verbs ----------
    public const string IrregularVerbs = "de.englisch.verben";

    private static readonly (string Base, string Past, string Participle, string German)[] Irregular =
    [
        ("be", "was", "been", "sein"), ("begin", "began", "begun", "beginnen"), ("break", "broke", "broken", "brechen"),
        ("bring", "brought", "brought", "bringen"), ("build", "built", "built", "bauen"), ("buy", "bought", "bought", "kaufen"),
        ("catch", "caught", "caught", "fangen"), ("choose", "chose", "chosen", "wählen"), ("come", "came", "come", "kommen"),
        ("do", "did", "done", "tun"), ("drink", "drank", "drunk", "trinken"), ("drive", "drove", "driven", "fahren"),
        ("eat", "ate", "eaten", "essen"), ("fall", "fell", "fallen", "fallen"), ("feel", "felt", "felt", "fühlen"),
        ("find", "found", "found", "finden"), ("fly", "flew", "flown", "fliegen"), ("forget", "forgot", "forgotten", "vergessen"),
        ("get", "got", "got", "bekommen"), ("give", "gave", "given", "geben"), ("go", "went", "gone", "gehen"),
        ("have", "had", "had", "haben"), ("hear", "heard", "heard", "hören"), ("know", "knew", "known", "wissen"),
        ("leave", "left", "left", "verlassen"), ("lose", "lost", "lost", "verlieren"), ("make", "made", "made", "machen"),
        ("meet", "met", "met", "treffen"), ("pay", "paid", "paid", "bezahlen"), ("read", "read", "read", "lesen"),
        ("ride", "rode", "ridden", "reiten"), ("run", "ran", "run", "rennen"), ("say", "said", "said", "sagen"),
        ("see", "saw", "seen", "sehen"), ("sell", "sold", "sold", "verkaufen"), ("send", "sent", "sent", "schicken"),
        ("sing", "sang", "sung", "singen"), ("sit", "sat", "sat", "sitzen"), ("sleep", "slept", "slept", "schlafen"),
        ("speak", "spoke", "spoken", "sprechen"), ("spend", "spent", "spent", "ausgeben"), ("stand", "stood", "stood", "stehen"),
        ("swim", "swam", "swum", "schwimmen"), ("take", "took", "taken", "nehmen"), ("teach", "taught", "taught", "unterrichten"),
        ("tell", "told", "told", "erzählen"), ("think", "thought", "thought", "denken"), ("throw", "threw", "thrown", "werfen"),
        ("understand", "understood", "understood", "verstehen"), ("wear", "wore", "worn", "tragen"), ("win", "won", "won", "gewinnen"),
        ("write", "wrote", "written", "schreiben"),
    ];

    private static string Regularised(string b) => b.EndsWith('e') ? b + "d" : b + "ed";

    /// <summary>1–3: simple past auswählen · 4–6: simple past schreiben · 7–8: past participle schreiben · 9–10: beide Formen.</summary>
    public static Exercise Verben(int level, int seed) => Make(IrregularVerbs, level, seed, "Irregular verbs", "Unregelmäßige Verben: Finde oder schreibe die richtige Form.", r =>
    {
        var v = r.Pick(Irregular);
        if (level <= 3)
        {
            var wrong = new[] { Regularised(v.Base), v.Participle, v.Base + "s", r.Pick(Irregular).Past }.Where(w => w != v.Past);
            return Gen.Choice(r, $"{v.Base} ({v.German}) – simple past?", v.Past, wrong, 3, "simple-past");
        }
        if (level <= 6) return new Question { Prompt = $"{v.Base} ({v.German}) – simple past: ___", Kind = AnswerKind.Text, Answer = v.Past, Skill = "simple-past" };
        if (level <= 8 || r.Next(2) == 0)
            return new Question { Prompt = $"{v.Base} – {v.Past} – ___ (past participle)", Kind = AnswerKind.Text, Answer = v.Participle, Skill = "past-participle" };
        return new Question { Prompt = $"{v.German}: {v.Base} – ___ – {v.Participle}", Kind = AnswerKind.Text, Answer = v.Past, Skill = "simple-past" };
    });

    // ---------- Tenses with signal words ----------
    public const string Tenses = "de.englisch.zeiten";

    private sealed record EV(string Base, string S3, string Ing, string Past, string Participle, string Object);

    private static readonly EV[] Verbs =
    [
        new("play", "plays", "playing", "played", "played", "football"), new("watch", "watches", "watching", "watched", "watched", "a film"),
        new("cook", "cooks", "cooking", "cooked", "cooked", "dinner"), new("clean", "cleans", "cleaning", "cleaned", "cleaned", "the kitchen"),
        new("visit", "visits", "visiting", "visited", "visited", "our grandma"), new("read", "reads", "reading", "read", "read", "a comic"),
        new("write", "writes", "writing", "wrote", "written", "an email"), new("eat", "eats", "eating", "ate", "eaten", "pizza"),
        new("ride", "rides", "riding", "rode", "ridden", "a bike"), new("do", "does", "doing", "did", "done", "the homework"),
        new("make", "makes", "making", "made", "made", "a cake"), new("drink", "drinks", "drinking", "drank", "drunk", "orange juice"),
    ];

    private static readonly (string Word, bool Third, string Be, string Have)[] Subjects =
    [
        ("I", false, "am", "have"), ("You", false, "are", "have"), ("He", true, "is", "has"), ("She", true, "is", "has"),
        ("We", false, "are", "have"), ("They", false, "are", "have"), ("My brother", true, "is", "has"), ("Tom and Lisa", false, "are", "have"),
    ];

    private static readonly string[] TenseNames = ["simple present", "present progressive", "simple past", "present perfect", "will-future"];

    /// <summary>Signal words per tense (index as in <see cref="TenseNames"/>); position: true = start of the sentence.</summary>
    private static readonly (string Text, bool Start)[][] Signals =
    [
        [("every day", false), ("on Sundays", false), ("usually", true), ("every weekend", false), ("always", true)],
        [("now", false), ("at the moment", false), ("Look!", true), ("right now", false), ("Listen!", true)],
        [("yesterday", false), ("last week", false), ("two days ago", false), ("in 2019", false), ("last summer", false)],
        [("already", false), ("before", false), ("three times so far", false), ("twice so far", false), ("many times so far", false)],
        [("tomorrow", false), ("next week", false), ("next year", false), ("in two days", false), ("next summer", false)],
    ];

    private static string Form(EV v, (string Word, bool Third, string Be, string Have) s, int tense) => tense switch
    {
        0 => s.Third ? v.S3 : v.Base,
        1 => $"{s.Be} {v.Ing}",
        2 => v.Past,
        3 => $"{s.Have} {v.Participle}",
        _ => $"will {v.Base}",
    };

    /// <summary>1–3: simple present, present progressive, simple past · 4–6: dazu present perfect · 7–10: alle fünf, ab 8 auch die Zeitform benennen.</summary>
    public static Exercise Zeiten(int level, int seed) => Make(Tenses, level, seed, "Tenses", "Achte auf die Signalwörter und wähle die richtige Verbform.", r =>
    {
        var tenses = level <= 3 ? 3 : level <= 6 ? 4 : 5;
        var t = r.Next(tenses);
        var v = r.Pick(Verbs);
        var s = r.Pick(Subjects);
        var (signal, start) = r.Pick(Signals[t]);
        // "always/usually" stand before the verb: "He always plays football."
        string Sentence(string verb) => start && signal.EndsWith('!') ? $"{signal} {s.Word} {verb} {v.Object}."
            : start ? $"{s.Word} {signal} {verb} {v.Object}." : $"{s.Word} {verb} {v.Object} {signal}.";
        if (level >= 8 && r.Next(2) == 0)
            return new Question { Prompt = Sentence(Form(v, s, t)) + "  Welche Zeitform ist das?", Kind = AnswerKind.Choice, Answer = TenseNames[t], Options = TenseNames[..tenses], Skill = "tense-name" };
        // With a future signal "am visiting" (a fixed plan) would be right as well – so it is not offered then.
        var offered = Enumerable.Range(0, tenses).Where(i => !(t == 4 && i == 1)).ToList();
        var options = offered.Select(i => Form(v, s, i)).Distinct().ToList();
        if (options.Count < offered.Count) return null; // e.g. read/read: two forms look the same
        return new Question { Prompt = Sentence("___") + $"  ({v.Base})", Kind = AnswerKind.Choice, Answer = Form(v, s, t), Options = r.Shuffled(options), Skill = "tense-" + TenseNames[t].Replace(' ', '-') };
    });

    // ---------- Comparison of adjectives ----------
    public const string Comparison = "de.englisch.steigerung";

    private static readonly (string Pos, string Comp, string Sup)[] Adjectives =
    [
        ("big", "bigger", "biggest"), ("small", "smaller", "smallest"), ("old", "older", "oldest"), ("young", "younger", "youngest"),
        ("fast", "faster", "fastest"), ("hot", "hotter", "hottest"), ("happy", "happier", "happiest"), ("easy", "easier", "easiest"),
        ("funny", "funnier", "funniest"), ("nice", "nicer", "nicest"), ("tall", "taller", "tallest"), ("cheap", "cheaper", "cheapest"),
        ("beautiful", "more beautiful", "most beautiful"), ("expensive", "more expensive", "most expensive"), ("interesting", "more interesting", "most interesting"),
        ("difficult", "more difficult", "most difficult"), ("dangerous", "more dangerous", "most dangerous"), ("good", "better", "best"),
        ("bad", "worse", "worst"), ("thin", "thinner", "thinnest"), ("busy", "busier", "busiest"),
    ];

    /// <summary>1–3: comparative auswählen · 4–6: comparative schreiben · 7–10: superlative schreiben, auch unregelmäßige.</summary>
    public static Exercise Steigerung(int level, int seed) => Make(Comparison, level, seed, "Comparison of adjectives", "Steigere das Adjektiv.", r =>
    {
        var a = r.Pick(Adjectives.Where(x => level >= 5 || x.Pos is not ("good" or "bad")).ToList());
        var regularComp = a.Pos.Length > 6 ? "more " + a.Pos : a.Pos + "er";
        if (level <= 3)
        {
            var wrong = new[] { regularComp, "more " + a.Pos, a.Sup, a.Pos + "er" }.Where(w => w != a.Comp);
            return Gen.Choice(r, $"Tom is ___ than Ben. ({a.Pos})", a.Comp, wrong, 3, "comparative");
        }
        if (level <= 6) return new Question { Prompt = $"This one is ___ than that one. ({a.Pos})", Kind = AnswerKind.Text, Answer = a.Comp, Skill = "comparative" };
        return new Question { Prompt = $"It is the ___ of all. ({a.Pos})", Kind = AnswerKind.Text, Answer = a.Sup, Skill = "superlative" };
    });

    // ---------- If-clauses ----------
    public const string IfClauses = "de.englisch.ifclauses";

    private static readonly (string Present, string Past, string PastPerfect)[] Conditions =
    [
        ("it rains", "it rained", "it had rained"), ("I have time", "I had time", "I had had time"), ("you study", "you studied", "you had studied"),
        ("the bus is late", "the bus was late", "the bus had been late"), ("we find the key", "we found the key", "we had found the key"),
        ("she asks me", "she asked me", "she had asked me"), ("the weather is nice", "the weather was nice", "the weather had been nice"),
    ];

    private static readonly (string Subject, string Base, string Participle, string Tail)[] Results =
    [
        ("we", "stay", "stayed", "at home"), ("I", "help", "helped", "you"), ("you", "pass", "passed", "the test"),
        ("they", "go", "gone", "to the beach"), ("she", "call", "called", "her friend"), ("we", "have", "had", "a picnic"),
    ];

    /// <summary>1–3: type 1 · 4–6: type 1 und 2 · 7–10: alle drei Typen.</summary>
    public static Exercise IfSaetze(int level, int seed) => Make(IfClauses, level, seed, "If-clauses", "Setze die richtige Verbform im Hauptsatz ein (if-clauses type 1, 2, 3).", r =>
    {
        var type = level <= 3 ? 1 : level <= 6 ? r.Next(1, 3) : r.Next(1, 4);
        var c = r.Pick(Conditions);
        var res = r.Pick(Results);
        var cond = type switch { 1 => c.Present, 2 => c.Past, _ => c.PastPerfect };
        var forms = new[] { $"will {res.Base}", $"would {res.Base}", $"would have {res.Participle}" };
        // Not the plain base form: "If it rains, we stay at home" (zero conditional) would be right as well.
        var options = level <= 3 ? new[] { forms[0], forms[1], res.Participle } : forms;
        return new Question
        {
            Prompt = $"If {cond}, {res.Subject} ___ {res.Tail}. ({res.Base})", Kind = AnswerKind.Choice, Answer = forms[type - 1],
            Options = r.Shuffled(options.Distinct()), Skill = $"if-type-{type}",
        };
    });

    // ---------- Vocabulary ----------
    public const string Vocabulary = "de.englisch.vokabeln";

    private static readonly (string German, string English, int Grade)[] Words =
    [
        ("der Hund", "dog", 5), ("die Katze", "cat", 5), ("das Haus", "house", 5), ("der Baum", "tree", 5), ("das Buch", "book", 5),
        ("die Schule", "school", 5), ("das Fenster", "window", 5), ("die Tür", "door", 5), ("der Tisch", "table", 5), ("der Stuhl", "chair", 5),
        ("der Apfel", "apple", 5), ("das Wasser", "water", 5), ("das Brot", "bread", 5), ("die Milch", "milk", 5), ("der Käse", "cheese", 5),
        ("das Ei", "egg", 5), ("das Pferd", "horse", 5), ("der Vogel", "bird", 5), ("der Fisch", "fish", 5), ("die Mutter", "mother", 5),
        ("der Vater", "father", 5), ("der Bruder", "brother", 5), ("die Schwester", "sister", 5), ("der Kopf", "head", 5), ("die Hand", "hand", 5),
        ("der Fuß", "foot", 5), ("das Auge", "eye", 5), ("das Ohr", "ear", 5), ("die Nase", "nose", 5), ("der Mund", "mouth", 5),
        ("rot", "red", 5), ("blau", "blue", 5), ("grün", "green", 5), ("gelb", "yellow", 5), ("schwarz", "black", 5), ("weiß", "white", 5),
        ("Montag", "Monday", 5), ("Mittwoch", "Wednesday", 5), ("Donnerstag", "Thursday", 5), ("der Januar", "January", 5), ("der Februar", "February", 5),
        ("die Großmutter", "grandmother", 6), ("der Onkel", "uncle", 6), ("die Tante", "aunt", 6), ("die Kartoffel", "potato", 6), ("der Zucker", "sugar", 6),
        ("das Salz", "salt", 6), ("das Krankenhaus", "hospital", 6), ("die Kirche", "church", 6), ("der Strand", "beach", 6), ("die Brücke", "bridge", 6),
        ("das Dorf", "village", 6), ("der Bauernhof", "farm", 6), ("der Berg", "mountain", 6), ("der Fluss", "river", 6), ("die Insel", "island", 6),
        ("der Regen", "rain", 6), ("der Schnee", "snow", 6), ("die Wolke", "cloud", 6), ("die Kuh", "cow", 6), ("das Schwein", "pig", 6),
        ("das Schaf", "sheep", 6), ("die Ente", "duck", 6), ("die Biene", "bee", 6), ("die Spinne", "spider", 6), ("die Schlange", "snake", 6),
        ("der Elefant", "elephant", 6), ("der Löwe", "lion", 6), ("schwimmen", "swim", 6), ("singen", "sing", 6), ("tanzen", "dance", 6),
        ("kaufen", "buy", 7), ("verkaufen", "sell", 7), ("öffnen", "open", 7), ("helfen", "help", 7), ("vergessen", "forget", 7),
        ("lernen", "learn", 7), ("lachen", "laugh", 7), ("weinen", "cry", 7), ("schlafen", "sleep", 7), ("langsam", "slow", 7),
        ("glücklich", "happy", 7), ("traurig", "sad", 7), ("müde", "tired", 7), ("hungrig", "hungry", 7), ("leer", "empty", 7),
        ("voll", "full", 7), ("teuer", "expensive", 7), ("billig", "cheap", 7), ("laut", "loud", 7), ("sauber", "clean", 7),
        ("schmutzig", "dirty", 7), ("stark", "strong", 7), ("schwach", "weak", 7), ("die Umwelt", "environment", 8), ("die Regierung", "government", 8),
        ("die Erfahrung", "experience", 8), ("die Gesundheit", "health", 8), ("das Wissen", "knowledge", 8), ("die Freiheit", "freedom", 8),
        ("die Wissenschaft", "science", 8), ("die Gesellschaft", "society", 8), ("der Nachbar", "neighbour", 8), ("das Gebäude", "building", 8),
        ("überzeugen", "convince", 9), ("vermeiden", "avoid", 9), ("verbessern", "improve", 9), ("beschreiben", "describe", 9),
        ("die Verantwortung", "responsibility", 9), ("die Bevölkerung", "population", 9), ("zuverlässig", "reliable", 9), ("notwendig", "necessary", 9),
    ];

    /// <summary>1–3: Klasse 5, auswählen · 4–5: bis Klasse 6 · 6–7: bis Klasse 7, schreiben · 8–10: alle Wörter, schreiben.</summary>
    public static Exercise Vokabeln(int level, int seed) => Make(Vocabulary, level, seed, "Vocabulary", "Wie heißt das Wort auf Englisch (oder auf Deutsch)?", r =>
    {
        var maxGrade = level <= 3 ? 5 : level <= 5 ? 6 : level <= 7 ? 7 : 9;
        var pool = Words.Where(w => w.Grade <= maxGrade).ToList();
        var w = r.Pick(pool);
        if (level >= 6) return new Question { Prompt = $"{w.German} = ___", Kind = AnswerKind.Text, Answer = w.English, Skill = "vokabel-schreiben" };
        if (r.Next(2) == 0) return Gen.Choice(r, $"{w.German} = ?", w.English, pool.Select(x => x.English), level <= 2 ? 3 : 4, "vokabel-englisch");
        return Gen.Choice(r, $"{w.English} = ?", w.German, pool.Select(x => x.German), level <= 2 ? 3 : 4, "vokabel-deutsch");
    });
}

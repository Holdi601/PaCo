namespace PaCo.Shared.Exercises;

/// <summary>
/// Deutsch, Klasse 5–10 (KMK Bildungsstandards Mittlerer Schulabschluss, "Sprache und Sprachgebrauch untersuchen",
/// Rechtschreibung und Zeichensetzung): das/dass, Kommas, die vier Fälle, die sechs Zeitformen, Konjunktiv I in der
/// indirekten Rede, Aktiv und Passiv. Sentences are written by hand or built from tables, so every answer is certain.
/// </summary>
public static class GermanSecondary
{
    private static Exercise Make(string topic, int level, int seed, string title, string instruction, Func<Random, Question?> one, int count = 6)
    {
        var r = new Random(seed);
        var qs = new List<Question>();
        var seen = new HashSet<string>();
        for (var guard = 0; qs.Count < count && guard < count * 30; guard++)
            if (one(r) is { } q && seen.Add(q.Inline ? q.Prompt + "|" + string.Join("|", q.Options) : q.Prompt))
                qs.Add(q);
        return new Exercise { TopicId = topic, Level = level, Seed = seed, Title = title, Instruction = instruction, Questions = qs };
    }

    // ---------- das oder dass ----------
    public const string DasDass = "de.deutsch.dasdass";

    /// <summary>Easy: article, "das" as pointer word, "dass" after verbs of saying/thinking. Hard: relative pronoun, "so …, dass".</summary>
    private static readonly (string Sentence, string Answer, bool Hard)[] DasDassItems =
    [
        ("Ich hoffe, ___ du morgen kommst.", "dass", false), ("Sie weiß, ___ die Prüfung schwer wird.", "dass", false),
        ("Es ist schön, ___ ihr gewonnen habt.", "dass", false), ("Er sagt, ___ er keine Zeit hat.", "dass", false),
        ("Wir glauben, ___ es heute noch regnet.", "dass", false), ("Mama freut sich, ___ wir aufgeräumt haben.", "dass", false),
        ("Der Lehrer erklärt, ___ die Erde um die Sonne kreist.", "dass", false), ("Ich bin sicher, ___ wir den Bus noch erreichen.", "dass", false),
        ("Es ist wichtig, ___ du genug trinkst.", "dass", false), ("Sie hat vergessen, ___ heute Sport ist.", "dass", false),
        ("Ich wünsche mir, ___ es bald schneit.", "dass", false), ("Wusstest du, ___ Delfine Säugetiere sind?", "dass", false),
        ("Ich finde es gut, ___ du ehrlich bist.", "dass", false), ("Hast du gehört, ___ morgen schulfrei ist?", "dass", false),
        ("___ Fahrrad steht im Keller.", "Das", false), ("Ist ___ dein Buch?", "das", false), ("___ glaube ich nicht!", "Das", false),
        ("Wo ist ___ Handy?", "das", false), ("Ich habe ___ schon gewusst.", "das", false), ("___ Wetter ist heute schön.", "Das", false),
        ("Das ist ___ beste Eis der Stadt.", "das", false), ("Kannst du mir ___ Salz geben?", "das", false),
        ("Es regnete so stark, ___ das Spiel abgebrochen wurde.", "dass", true), ("Er rannte so schnell, ___ ihn niemand einholen konnte.", "dass", true),
        ("Das Haus, ___ am Ende der Straße steht, ist sehr alt.", "das", true), ("Ich lese das Buch, ___ du mir geschenkt hast.", "das", true),
        ("Das Pferd, ___ im Stall steht, heißt Blitz.", "das", true), ("Das Spiel, ___ wir gestern gesehen haben, war spannend.", "das", true),
        ("Kennst du das Lied, ___ gerade im Radio läuft?", "das", true), ("Das Mädchen, ___ neben mir sitzt, heißt Lena.", "das", true),
        ("Schließ bitte das Fenster, ___ noch offen steht.", "das", true), ("Das Auto, ___ vor dem Haus parkt, gehört uns.", "das", true),
        ("Sie sprach so leise, ___ wir kaum etwas verstanden.", "dass", true), ("Das Problem ist, ___ niemand den Schlüssel hat.", "dass", true),
        ("Das Lied, ___ sie gesungen hat, war wunderschön.", "das", true), ("Ich verstehe nicht, ___ das so schwer ist.", "dass", true),
    ];

    public static Exercise DasOderDass(int level, int seed) => Make(DasDass, level, seed, "das oder dass?",
        "Setze „das“ oder „dass“ ein. Tipp: Passt „dieses“ oder „welches“, schreibst du „das“.", r =>
    {
        var pool = DasDassItems.Where(i => level <= 3 ? !i.Hard : level >= 8 ? i.Hard : true).ToList();
        var item = r.Pick(pool);
        var capital = item.Answer[0] == 'D';
        return new Question
        {
            Prompt = item.Sentence, Kind = AnswerKind.Choice, Answer = item.Answer,
            Options = capital ? ["Das", "Dass"] : ["das", "dass"], Skill = item.Answer.Equals("dass", StringComparison.OrdinalIgnoreCase) ? "dass" : item.Hard ? "das-relativ" : "das",
        };
    });

    // ---------- Kommas ----------
    public const string Commas = "de.deutsch.kommas";

    /// <summary>Sentences with exactly one comma; the comma follows the word before "|".</summary>
    private static readonly (string Sentence, int Level)[] CommaItems =
    [
        ("Ich komme mit| wenn ich Zeit habe.", 1), ("Weil es regnet| bleiben wir zu Hause.", 1), ("Sie lachte| als sie den Witz hörte.", 1),
        ("Ich weiß nicht| ob er heute kommt.", 1), ("Wenn du Hilfe brauchst| ruf mich an.", 1), ("Ich glaube| dass morgen die Sonne scheint.", 1),
        ("Bevor du gehst| mach bitte das Licht aus.", 2), ("Obwohl er müde war| spielte er weiter.", 2), ("Wir gehen schwimmen| sobald die Sonne scheint.", 2),
        ("Er fragte| warum der Zug Verspätung hatte.", 2), ("Nachdem wir gegessen hatten| spielten wir Karten.", 2), ("Ich kaufe Äpfel| Birnen und Bananen.", 2),
        ("Sie ist klug| aber manchmal zu ungeduldig.", 3), ("Das ist der Hund| den ich gestern gesehen habe.", 3), 
        ("Ich mag keinen Spinat| sondern lieber Nudeln.", 3), ("Er rannte los| um den Bus noch zu erwischen.", 3), ("Je länger ich lerne| desto mehr verstehe ich.", 3),
        ("Ja| das habe ich verstanden.", 3), ("Lena| kommst du bitte mal?", 3), ("Hallo Tom| wie geht es dir?", 3), ("Sie ging nach Hause| ohne sich zu verabschieden.", 3),
        ("Er kam zu spät| weil der Bus ausgefallen war.", 2), ("Wer das liest| ist schlau.", 3), 
        ("Morgen schreiben wir eine Arbeit| deshalb lerne ich heute.", 3), ("Ich trinke Tee| während du Kaffee kochst.", 2),
        ("Anstatt zu lernen| spielte er Fußball.", 3), ("Sie hat gewonnen| obwohl sie krank war.", 2),
    ];

    public static Exercise Kommas(int level, int seed) => Make(Commas, level, seed, "Kommas setzen",
        "In jedem Satz fehlt genau ein Komma. Tippe das Wort an, nach dem das Komma stehen muss.", r =>
    {
        var max = level <= 3 ? 1 : level <= 6 ? 2 : 3;
        var item = r.Pick(CommaItems.Where(i => i.Level <= max && (level < 7 || i.Level >= 2)).ToList());
        var before = item.Sentence[..item.Sentence.IndexOf('|')].Split(' ')[^1];
        var words = SentenceGenerators.Words(item.Sentence.Replace("|", ""));
        if (words.Count(w => w == before) != 1) return null;
        return new Question { Prompt = "Wo fehlt das Komma?", Kind = AnswerKind.Choice, Inline = true, Options = words, Answer = before, Skill = "komma" };
    });

    // ---------- Die vier Fälle ----------
    public const string Cases = "de.deutsch.faelle";

    private sealed record N(char G, string Word, string Genitive);

    private static readonly N[] People =
    [
        new('m', "Lehrer", "Lehrers"), new('f', "Lehrerin", "Lehrerin"), new('n', "Kind", "Kindes"), new('m', "Vater", "Vaters"),
        new('f', "Mutter", "Mutter"), new('n', "Mädchen", "Mädchens"), new('m', "Freund", "Freundes"), new('f', "Freundin", "Freundin"),
        new('m', "Opa", "Opas"), new('f', "Oma", "Oma"), new('m', "Onkel", "Onkels"), new('f', "Ärztin", "Ärztin"),
    ];

    private static readonly N[] Things =
    [
        new('m', "Ball", "Balles"), new('n', "Buch", "Buches"), new('f', "Blume", "Blume"), new('m', "Brief", "Briefes"),
        new('n', "Geschenk", "Geschenkes"), new('f', "Tasche", "Tasche"), new('m', "Schlüssel", "Schlüssels"), new('n', "Foto", "Fotos"),
    ];

    private static readonly string[] CaseNames = ["Nominativ", "Genitiv", "Dativ", "Akkusativ"];

    /// <summary>Definite article + noun in a case (0 Nom, 1 Gen, 2 Dat, 3 Akk).</summary>
    private static string NP(N n, int c)
    {
        var art = n.G switch
        {
            'm' => new[] { "der", "des", "dem", "den" }[c],
            'f' => new[] { "die", "der", "der", "die" }[c],
            _ => new[] { "das", "des", "dem", "das" }[c],
        };
        return $"{art} {(c == 1 ? n.Genitive : n.Word)}";
    }

    private static string Cap(string s) => char.ToUpperInvariant(s[0]) + s[1..];

    /// <summary>1–3: Nominativ/Akkusativ · 4–6: mit Dativ · 7–10: alle vier Fälle, auch nach der Frage ("Wessen?").</summary>
    public static Exercise Faelle(int level, int seed) => Make(Cases, level, seed, "Die vier Fälle",
        "In welchem Fall steht der markierte Satzteil?", r =>
    {
        var (a, b) = (r.Pick(People), r.Pick(People));
        if (a == b) return null;
        var thing = r.Pick(Things);
        string sentence;
        (string Phrase, int Case)[] parts;
        var frame = level <= 3 ? 0 : level <= 6 ? r.Next(3) : r.Next(4);
        switch (frame)
        {
            case 0: // besuchen + Akk
                var verb0 = r.Pick(new[] { "besucht", "ruft", "sucht", "fragt" });
                var tail0 = verb0 == "ruft" ? " an" : "";
                sentence = $"{Cap(NP(a, 0))} {verb0} {NP(b, 3)}{tail0}.";
                parts = [(Cap(NP(a, 0)), 0), (NP(b, 3), 3)];
                break;
            case 1: // helfen + Dat
                var verb1 = r.Pick(new[] { "hilft", "dankt", "antwortet", "folgt" });
                sentence = $"{Cap(NP(a, 0))} {verb1} {NP(b, 2)}.";
                parts = [(Cap(NP(a, 0)), 0), (NP(b, 2), 2)];
                break;
            case 2: // geben + Dat + Akk
                var verb2 = r.Pick(new[] { "gibt", "schenkt", "zeigt", "bringt" });
                sentence = $"{Cap(NP(a, 0))} {verb2} {NP(b, 2)} {NP(thing, 3)}.";
                parts = [(Cap(NP(a, 0)), 0), (NP(b, 2), 2), (NP(thing, 3), 3)];
                break;
            default: // Genitiv attribute
                var place = r.Pick(new[] { "liegt auf dem Tisch", "ist neu", "ist verschwunden", "gefällt mir" });
                sentence = $"{Cap(NP(thing, 0))} {NP(a, 1)} {place}.";
                parts = [(Cap(NP(thing, 0)), 0), (NP(a, 1), 1)];
                break;
        }
        var (phrase, c) = frame == 3 && level >= 7 ? parts[1] : r.Pick(parts);
        var marked = sentence.Replace(phrase + " ", $"»{phrase}« ").Replace(phrase + ".", $"»{phrase}«.");
        if (level >= 9 && r.Next(2) == 0)
        {
            var asks = new[] { "Wer oder was?", "Wessen?", "Wem?", "Wen oder was?" };
            return new Question { Prompt = $"{marked}  Mit welcher Frage findest du den markierten Satzteil?", Kind = AnswerKind.Choice, Answer = asks[c], Options = asks, Skill = "fall-frage" };
        }
        var options = level <= 3 ? new[] { "Nominativ", "Akkusativ" } : level <= 6 ? new[] { "Nominativ", "Dativ", "Akkusativ" } : CaseNames;
        return new Question { Prompt = marked, Kind = AnswerKind.Choice, Answer = CaseNames[c], Options = options, Skill = "fall-" + CaseNames[c].ToLowerInvariant() };
    });

    // ---------- Die sechs Zeitformen ----------
    public const string Tenses = "de.deutsch.zeitformen6";

    private sealed record V(string Infinitive, string Present, string Past, string Participle, bool Sein, string Rest);

    private static readonly V[] Verbs =
    [
        new("gehen", "geht", "ging", "gegangen", true, "nach Hause"), new("fahren", "fährt", "fuhr", "gefahren", true, "nach Berlin"),
        new("laufen", "läuft", "lief", "gelaufen", true, "durch den Park"), new("schwimmen", "schwimmt", "schwamm", "geschwommen", true, "im See"),
        new("lesen", "liest", "las", "gelesen", false, "ein Buch"), new("schreiben", "schreibt", "schrieb", "geschrieben", false, "einen Brief"),
        new("spielen", "spielt", "spielte", "gespielt", false, "Fußball"), new("kochen", "kocht", "kochte", "gekocht", false, "eine Suppe"),
        new("singen", "singt", "sang", "gesungen", false, "ein Lied"), new("malen", "malt", "malte", "gemalt", false, "ein Bild"),
        new("fliegen", "fliegt", "flog", "geflogen", true, "nach Spanien"), new("essen", "isst", "aß", "gegessen", false, "einen Apfel"),
        new("bauen", "baut", "baute", "gebaut", false, "eine Sandburg"), new("kommen", "kommt", "kam", "gekommen", true, "zu spät"),
    ];

    private static readonly string[] TenseNames = ["Präsens", "Präteritum", "Perfekt", "Plusquamperfekt", "Futur I", "Futur II"];

    private static string InTense(V v, string who, int t) => t switch
    {
        0 => $"{who} {v.Present} {v.Rest}.",
        1 => $"{who} {v.Past} {v.Rest}.",
        2 => $"{who} {(v.Sein ? "ist" : "hat")} {v.Rest} {v.Participle}.",
        3 => $"{who} {(v.Sein ? "war" : "hatte")} {v.Rest} {v.Participle}.",
        4 => $"{who} wird {v.Rest} {v.Infinitive}.",
        _ => $"{who} wird {v.Rest} {v.Participle} {(v.Sein ? "sein" : "haben")}.",
    };

    /// <summary>1–3: Präsens, Präteritum, Perfekt · 4–6: dazu Plusquamperfekt und Futur I · 7–10: alle sechs, ab 9 auch selbst bilden.</summary>
    public static Exercise Zeitformen6(int level, int seed) => Make(Tenses, level, seed, "Die sechs Zeitformen", "Bestimme die Zeitform.", r =>
    {
        var v = r.Pick(Verbs);
        var who = r.Pick(new[] { "Tom", "Lena", "Mein Bruder", "Unsere Lehrerin", "Der Junge", "Oma" });
        var n = level <= 3 ? 3 : level <= 6 ? 5 : 6;
        var t = r.Next(n);
        if (level >= 9 && r.Next(2) == 0)
        {
            var target = r.Next(1, 6);
            return new Question
            {
                Prompt = $"„{InTense(v, who, 0)}“ Wie heißt der Satz im {TenseNames[target]}?", Kind = AnswerKind.Choice, Answer = InTense(v, who, target),
                Options = r.Shuffled(Enumerable.Range(0, 6).Select(i => InTense(v, who, i))), Skill = "zeitform-bilden",
            };
        }
        return new Question { Prompt = InTense(v, who, t), Kind = AnswerKind.Choice, Answer = TenseNames[t], Options = TenseNames[..n], Skill = "zeitform" };
    });

    // ---------- Konjunktiv I ----------
    public const string Subjunctive = "de.deutsch.konjunktiv";

    /// <summary>Sentence with gap, Konjunktiv I, Indikativ, Konjunktiv II, Präteritum (may repeat – options are made distinct).</summary>
    private static readonly (string Sentence, string K1, string Ind, string K2, string Past)[] SubjunctiveItems =
    [
        ("Er sagt, er ___ müde.", "sei", "ist", "wäre", "war"), ("Sie behauptet, sie ___ keine Zeit.", "habe", "hat", "hätte", "hatte"),
        ("Der Trainer meint, die Mannschaft ___ gewinnen.", "könne", "kann", "könnte", "konnte"), ("Die Lehrerin sagt, man ___ leise sein.", "müsse", "muss", "müsste", "musste"),
        ("Der Arzt sagt, er ___ viel trinken.", "solle", "soll", "sollte", "sollte"), ("Im Radio heißt es, es ___ morgen regnen.", "werde", "wird", "würde", "wurde"),
        ("Sie sagt, sie ___ die Antwort.", "wisse", "weiß", "wüsste", "wusste"), ("Er schreibt, er ___ am Freitag.", "komme", "kommt", "käme", "kam"),
        ("Anna meint, sie ___ gern Pizza.", "esse", "isst", "äße", "aß"), ("Der Zeuge sagt, er ___ nichts gesehen.", "habe", "hat", "hätte", "hatte"),
        ("Die Zeitung berichtet, der Minister ___ zurückgetreten.", "sei", "ist", "wäre", "war"), ("Mia erzählt, sie ___ jeden Tag Klavier.", "spiele", "spielt", "spielte", "spielte"),
        ("Der Schüler behauptet, er ___ die Hausaufgaben vergessen.", "habe", "hat", "hätte", "hatte"), ("Der Wetterdienst meldet, es ___ kälter.", "werde", "wird", "würde", "wurde"),
        ("Paul sagt, er ___ heute länger aufbleiben.", "dürfe", "darf", "dürfte", "durfte"), ("Die Ärztin meint, das Kind ___ gesund.", "sei", "ist", "wäre", "war"),
        ("Lisa sagt, sie ___ morgen ins Kino.", "gehe", "geht", "ginge", "ging"), ("Tim sagt, er ___ das Spiel langweilig.", "finde", "findet", "fände", "fand"),
        ("Der Bürgermeister erklärt, die Stadt ___ eine neue Schule.", "baue", "baut", "baute", "baute"), ("Er behauptet, er ___ schneller als alle anderen.", "laufe", "läuft", "liefe", "lief"),
    ];

    /// <summary>1–6: Konjunktiv I auswählen · 7–10: selbst schreiben.</summary>
    public static Exercise Konjunktiv(int level, int seed) => Make(Subjunctive, level, seed, "Indirekte Rede (Konjunktiv I)",
        "Setze das Verb im Konjunktiv I ein – so gibt man wieder, was jemand gesagt hat.", r =>
    {
        var i = r.Pick(SubjunctiveItems);
        if (level >= 7 && r.Next(level >= 9 ? 1 : 2) == 0)
            return new Question { Prompt = $"{i.Sentence}  (Indikativ: {i.Ind})", Kind = AnswerKind.Text, Answer = i.K1, Skill = "konjunktiv-schreiben" };
        var options = new[] { i.K1, i.Ind, i.K2, i.Past }.Distinct().ToList();
        if (level <= 3) options = options.Take(2).ToList();
        return new Question { Prompt = i.Sentence, Kind = AnswerKind.Choice, Answer = i.K1, Options = r.Shuffled(options), Skill = "konjunktiv" };
    });

    // ---------- Aktiv und Passiv ----------
    public const string Passive = "de.deutsch.aktivpassiv";

    private sealed record Act(string Agent, string AgentDative, string Infinitive, string Present, string Past, string Participle, string ObjectNom, string ObjectAcc);

    private static readonly Act[] Actions =
    [
        new("Der Bäcker", "vom Bäcker", "backen", "backt", "backte", "gebacken", "das Brot", "das Brot"),
        new("Die Künstlerin", "von der Künstlerin", "malen", "malt", "malte", "gemalt", "das Bild", "das Bild"),
        new("Der Mechaniker", "vom Mechaniker", "reparieren", "repariert", "reparierte", "repariert", "das Auto", "das Auto"),
        new("Die Köchin", "von der Köchin", "kochen", "kocht", "kochte", "gekocht", "die Suppe", "die Suppe"),
        new("Der Bauer", "vom Bauern", "bauen", "baut", "baute", "gebaut", "der Zaun", "den Zaun"),
        new("Die Lehrerin", "von der Lehrerin", "korrigieren", "korrigiert", "korrigierte", "korrigiert", "der Test", "den Test"),
        new("Der Hausmeister", "vom Hausmeister", "öffnen", "öffnet", "öffnete", "geöffnet", "das Tor", "das Tor"),
        new("Die Schüler", "von den Schülern", "schreiben", "schreiben", "schrieben", "geschrieben", "der Aufsatz", "den Aufsatz"),
        new("Der Gärtner", "vom Gärtner", "pflanzen", "pflanzt", "pflanzte", "gepflanzt", "der Baum", "den Baum"),
        new("Die Polizei", "von der Polizei", "suchen", "sucht", "suchte", "gesucht", "der Dieb", "den Dieb"),
    ];

    /// <summary>1–4: Aktiv oder Passiv? · 5–10: die richtige Passivform des Satzes finden (ab 8 auch im Präteritum).</summary>
    public static Exercise AktivPassiv(int level, int seed) => Make(Passive, level, seed, "Aktiv und Passiv",
        "Im Aktiv steht, wer etwas tut. Im Passiv steht, was mit etwas geschieht.", r =>
    {
        var a = r.Pick(Actions);
        var past = level >= 8 && r.Next(2) == 0;
        var obj = Cap(a.ObjectNom);
        var active = $"{a.Agent} {(past ? a.Past : a.Present)} {a.ObjectAcc}.";
        var passive = $"{obj} {(past ? "wurde" : "wird")} {a.AgentDative} {a.Participle}.";
        if (level <= 4)
        {
            var isPassive = r.Next(2) == 0;
            return new Question { Prompt = isPassive ? passive : active, Kind = AnswerKind.Choice, Answer = isPassive ? "Passiv" : "Aktiv", Options = ["Aktiv", "Passiv"], Skill = "aktiv-passiv" };
        }
        var wrong = new[]
        {
            $"{obj} {(past ? "wird" : "wurde")} {a.AgentDative} {a.Participle}.",
            $"{Cap(a.ObjectAcc)} {(a.Agent == "Die Schüler" ? "haben" : "hat")} {char.ToLowerInvariant(a.Agent[0]) + a.Agent[1..]} {a.Participle}.",
            $"{a.Agent} {(a.Agent == "Die Schüler" ? "werden" : "wird")} {a.ObjectAcc} {a.Infinitive}.",
        };
        return new Question
        {
            Prompt = $"„{active}“ Welcher Satz ist die richtige Passivform?", Kind = AnswerKind.Choice, Answer = passive,
            Options = r.Shuffled(wrong.Prepend(passive).Distinct()), Skill = "passiv-bilden",
        };
    });
}

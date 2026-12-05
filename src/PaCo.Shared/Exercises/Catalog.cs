namespace PaCo.Shared.Exercises;

/// <summary>
/// A generator: makes exercises of one topic in one content language. Id = "{language}.{subject}.{topic}", e.g.
/// "de.lesen.geschichte" – an English reading generator would be "en.reading.story", next to it.
/// </summary>
/// <param name="Translatable">Content can be machine-translated into other languages (reading, maths) – not grammar or
/// spelling of the generator's own language (German articles make no sense in French).</param>
public sealed record ExerciseGenerator(string Id, string Language, Func<int, int, Exercise> Generate, bool Translatable = false);

/// <summary>A topic of a curriculum; <see cref="GeneratorId"/> null = not generated yet (e.g. needs pictures).</summary>
public sealed record CurriculumTopic(string Id, string Title, string Description, int FromGrade, int ToGrade, string? GeneratorId = null);

public sealed record CurriculumArea(string Name, IReadOnlyList<CurriculumTopic> Topics);

public sealed record CurriculumSubject(string Id, string Name, IReadOnlyList<CurriculumArea> Areas);

/// <summary>
/// The curriculum of one school type in one country and language, e.g. Germany / German / Grundschule.
/// Austria ("AT","de"), Switzerland ("CH","de" – e.g. no "ß"), England ("GB","en") … are added as further entries with
/// their own grades and topics; topics point to generators of their language.
/// </summary>
public sealed record Curriculum(string Id, string Country, string Language, string Name, int FromGrade, int ToGrade, string Source,
    IReadOnlyList<CurriculumSubject> Subjects)
{
    public IEnumerable<CurriculumTopic> Topics => Subjects.SelectMany(s => s.Areas).SelectMany(a => a.Topics);

    public IEnumerable<CurriculumTopic> TopicsForGrade(int grade) => Topics.Where(t => grade >= t.FromGrade && grade <= t.ToGrade);
}

/// <summary>
/// All generators and curricula. To add a language: write its generators (own texts, own word lists, own grammar),
/// register them here with their language code, and add the curricula of the countries that speak it. The child's
/// language setting (already on every child) picks the curriculum – see <see cref="CurriculumFor"/>.
/// </summary>
public static class ExerciseCatalog
{
    public static IReadOnlyList<ExerciseGenerator> Generators { get; } =
    [
        new(ReadingStories.TopicId, "de", ReadingStories.Generate, Translatable: true),
        new(ReadingFacts.TopicId, "de", ReadingFacts.Generate, Translatable: true),
        new(LanguageGenerators.WordClasses, "de", LanguageGenerators.Wortarten),
        new(LanguageGenerators.Articles, "de", LanguageGenerators.Artikel),
        new(LanguageGenerators.Plurals, "de", LanguageGenerators.Mehrzahl),
        new(LanguageGenerators.Tenses, "de", LanguageGenerators.Zeitformen),
        new(LanguageGenerators.Spelling, "de", LanguageGenerators.Rechtschreibung),
        new(SentenceGenerators.OddWord, "de", SentenceGenerators.Stolperwoerter),
        new(SentenceGenerators.Gaps, "de", SentenceGenerators.Lueckenwoerter),
        new(GermanSecondary.DasDass, "de", GermanSecondary.DasOderDass),
        new(GermanSecondary.Commas, "de", GermanSecondary.Kommas),
        new(GermanSecondary.Cases, "de", GermanSecondary.Faelle),
        new(GermanSecondary.Tenses, "de", GermanSecondary.Zeitformen6),
        new(GermanSecondary.Subjunctive, "de", GermanSecondary.Konjunktiv),
        new(GermanSecondary.Passive, "de", GermanSecondary.AktivPassiv),
        new(EnglishGenerators.IrregularVerbs, "de", EnglishGenerators.Verben),
        new(EnglishGenerators.Tenses, "de", EnglishGenerators.Zeiten),
        new(EnglishGenerators.Comparison, "de", EnglishGenerators.Steigerung),
        new(EnglishGenerators.IfClauses, "de", EnglishGenerators.IfSaetze),
        new(EnglishGenerators.Vocabulary, "de", EnglishGenerators.Vokabeln),
        new(MathGenerators.AddSub, "de", MathGenerators.PlusMinus, Translatable: true),
        new(MathGenerators.MulDiv, "de", MathGenerators.MalGeteilt, Translatable: true),
        new(MathGenerators.Sequences, "de", MathGenerators.Folgen, Translatable: true),
        new(MathGenerators.PlaceValue, "de", MathGenerators.Stellenwert, Translatable: true),
        new(MathGenerators.Money, "de", MathGenerators.Geld, Translatable: true),
        new(MathGenerators.Clock, "de", MathGenerators.Uhrzeit, Translatable: true),
        new(MathGenerators.WordProblems, "de", MathGenerators.Sachaufgaben, Translatable: true),
        new(MathSecondary.Fractions, "de", MathSecondary.Brueche, Translatable: true),
        new(MathSecondary.Decimals, "de", MathSecondary.Dezimalzahlen, Translatable: true),
        new(MathSecondary.Integers, "de", MathSecondary.GanzeZahlen, Translatable: true),
        new(MathSecondary.Percent, "de", MathSecondary.Prozent, Translatable: true),
        new(MathSecondary.Equations, "de", MathSecondary.Gleichungen, Translatable: true),
        new(MathSecondary.Powers, "de", MathSecondary.Potenzen, Translatable: true),
        new(MathSecondary.LinearFunctions, "de", MathSecondary.LineareFunktionen, Translatable: true),
        new(MathSecondary.Systems, "de", MathSecondary.Gleichungssysteme, Translatable: true),
        new(MathSecondary.Quadratic, "de", MathSecondary.Quadratisch, Translatable: true),
        new(MathSecondary.Geometry, "de", MathSecondary.Flaechen, Translatable: true),
        new(MathSecondary.Pythagoras, "de", MathSecondary.PythagorasTrig, Translatable: true),
        new(MathSecondary.Probability, "de", MathSecondary.Wahrscheinlichkeit, Translatable: true),
        new(MathUpper.Derivatives, "de", MathUpper.Ableitung, Translatable: true),
        new(MathUpper.Integrals, "de", MathUpper.Integral, Translatable: true),
        new(MathUpper.Exponential, "de", MathUpper.ExponentialLog, Translatable: true),
        new(MathUpper.Vectors, "de", MathUpper.Vektoren, Translatable: true),
        new(MathUpper.Stochastics, "de", MathUpper.Stochastik, Translatable: true),
        new(ScienceGenerators.Physics, "de", ScienceGenerators.Physik, Translatable: true),
        new(ScienceGenerators.Chemistry, "de", ScienceGenerators.Chemie, Translatable: true),
    ];

    public static IReadOnlyList<Curriculum> Curricula { get; } = [GermanySchool.Curriculum];

    public static ExerciseGenerator? Generator(string id) => Generators.FirstOrDefault(g => g.Id == id);

    /// <summary>A generator writes directly in this language (otherwise translated exercises from the bank are used).</summary>
    public static bool GeneratesIn(string generatorId, string language) =>
        Generator(generatorId)?.Language == language.Split('-')[0].ToLowerInvariant();

    /// <summary>
    /// Topics for a language without own generators: the translatable topics of the German curriculum (exercises come
    /// translated from the exercise bank, see tools/exercises/build_bank.py).
    /// </summary>
    public static Curriculum TranslatedCurriculum { get; } = GermanySchool.Curriculum with
    {
        Id = "translated-schule",
        Subjects = GermanySchool.Curriculum.Subjects.Select(s => s with
        {
            Areas = s.Areas.Select(a => a with { Topics = a.Topics.Where(t => t.GeneratorId is { } g && Generator(g)?.Translatable == true).ToList() })
                .Where(a => a.Topics.Count > 0).ToList(),
        }).Where(s => s.Areas.Count > 0).ToList(),
    };

    /// <summary>Same (id, level, seed) → same exercise: the solution is re-computed for checking, never stored.</summary>
    public static Exercise Generate(string id, int level, int seed) =>
        (Generator(id) ?? throw new ArgumentException($"Unbekannter Aufgabentyp: {id}", nameof(id))).Generate(Levels.Clamp(level), seed);

    /// <summary>
    /// Curriculum for a country and language ("DE","de"); without a match for the country one of the same language,
    /// otherwise null (no exercises in that language yet).
    /// </summary>
    public static Curriculum? CurriculumFor(string? country, string language)
    {
        var lang = language.Split('-')[0].ToLowerInvariant();
        return Curricula.FirstOrDefault(c => c.Language == lang && string.Equals(c.Country, country, StringComparison.OrdinalIgnoreCase))
               ?? Curricula.FirstOrDefault(c => c.Language == lang);
    }
}

/// <summary>
/// Germany, primary school (Grundschule, Klasse 1–4), structured by the KMK Bildungsstandards Primarbereich for
/// Deutsch and Mathematik (competence areas). The 16 Länder curricula follow these standards and differ mostly in
/// the order within the grades – the grade ranges here are the usual ones, parents can pick any topic and level.
/// </summary>
public static class GermanyPrimary
{
    public static Curriculum Curriculum { get; } = new(
        "DE-de-grundschule", "DE", "de", "Grundschule (Deutschland)", 1, 4,
        "KMK-Bildungsstandards Primarbereich Deutsch und Mathematik (Kompetenzbereiche); Klassenstufen nach üblicher Reihenfolge der Länder-Lehrpläne",
        [
            new("deutsch", "Deutsch",
            [
                new("Lesen – mit Texten und Medien umgehen",
                [
                    new("de-lesen-geschichten", "Geschichten verstehen", "Kurze Geschichten lesen und Fragen dazu beantworten: wer, wo, wann, was, Reihenfolge, Gründe, Gefühle; später Rechnen im Text und Ablenker.", 1, 4, ReadingStories.TopicId),
                    new("de-lesen-sachtexte", "Sachtexte verstehen", "Kurze Sachtexte über Tiere lesen, Informationen finden und prüfen (richtig, falsch, steht nicht im Text).", 2, 4, ReadingFacts.TopicId),
                    new("de-stolperwoerter", "Stolperwörter", "Genau lesen: in jedem Satz das Wort finden, das nicht hineinpasst.", 1, 4, SentenceGenerators.OddWord),
                    new("de-lesen-gedichte", "Gedichte und Medien", "Gedichte, Bilderbücher, Kindermedien erschließen.", 2, 4),
                ]),
                new("Schreiben",
                [
                    new("de-rechtschreibung", "Richtig schreiben", "Großschreibung von Nomen, ie/i, ei, Doppelkonsonanten, ck, tz, ß, Auslautverhärtung (d/t, g/k, b/p), ä/e.", 1, 4, LanguageGenerators.Spelling),
                    new("de-lueckenwoerter", "Lückenwörter", "Fehlende Wörter und Buchstaben im Satz ergänzen und richtig schreiben.", 1, 4, SentenceGenerators.Gaps),
                    new("de-texte-schreiben", "Texte schreiben", "Eigene Texte planen, schreiben und überarbeiten (nicht automatisch prüfbar).", 1, 4),
                ]),
                new("Sprache und Sprachgebrauch untersuchen",
                [
                    new("de-artikel", "Der, die, das", "Begleiter (Artikel) zu Nomen finden.", 1, 2, LanguageGenerators.Articles),
                    new("de-mehrzahl", "Einzahl und Mehrzahl", "Mehrzahl bilden, auch mit Umlaut.", 1, 3, LanguageGenerators.Plurals),
                    new("de-wortarten", "Wortarten", "Nomen, Verben und Adjektive im Satz erkennen.", 2, 4, LanguageGenerators.WordClasses),
                    new("de-zeitformen", "Zeitformen", "Gegenwart, Präteritum und Perfekt (hat/ist, Partizip).", 3, 4, LanguageGenerators.Tenses),
                    new("de-satzglieder", "Satzglieder", "Subjekt, Prädikat, Ergänzungen (Umstellprobe).", 3, 4),
                    new("de-wortfamilien", "Wortfamilien und Wortbildung", "Wortstamm, zusammengesetzte Nomen, Vor- und Nachsilben.", 2, 4),
                ]),
                new("Sprechen und Zuhören",
                [
                    new("de-sprechen", "Sprechen und Zuhören", "Erzählen, zuhören, Gespräche führen (nicht am PC prüfbar).", 1, 4),
                ]),
            ]),
            new("mathematik", "Mathematik",
            [
                new("Zahlen und Operationen",
                [
                    new("ma-stellenwert", "Zahlen und Stellenwerte", "Zahlenraum bis 20, 100, 1000, 1 000 000; Einer, Zehner, Hunderter, Tausender.", 1, 4, MathGenerators.PlaceValue),
                    new("ma-plusminus", "Plus und Minus", "Addieren und subtrahieren, Zehnerübergang, Ergänzen; ab Klasse 3 schriftlich.", 1, 4, MathGenerators.AddSub),
                    new("ma-malgeteilt", "Mal und geteilt", "Einmaleins, Teilen, Teilen mit Rest; ab Klasse 3/4 schriftlich multiplizieren und dividieren.", 2, 4, MathGenerators.MulDiv),
                    new("ma-sachaufgaben", "Sachaufgaben", "Rechengeschichten verstehen und lösen, später in mehreren Schritten.", 1, 4, MathGenerators.WordProblems),
                ]),
                new("Muster und Strukturen",
                [
                    new("ma-folgen", "Zahlenfolgen", "Regeln in Zahlenfolgen erkennen und fortsetzen.", 1, 4, MathGenerators.Sequences),
                ]),
                new("Größen und Messen",
                [
                    new("ma-geld", "Geld", "Euro und Cent, Preise addieren, Rückgeld.", 1, 4, MathGenerators.Money),
                    new("ma-zeit", "Zeit", "Uhrzeiten und Zeitspannen.", 2, 4, MathGenerators.Clock),
                    new("ma-laengen", "Längen, Gewichte, Rauminhalte", "m, cm, mm, km; kg, g; l, ml – umrechnen und vergleichen.", 2, 4),
                ]),
                new("Raum und Form",
                [
                    new("ma-geometrie", "Flächen, Körper, Symmetrie", "Formen erkennen, spiegeln, Würfelgebäude (braucht Bilder).", 1, 4),
                ]),
                new("Daten und Zufall",
                [
                    new("ma-daten", "Daten und Zufall", "Tabellen und Diagramme lesen, Wahrscheinlichkeiten vergleichen.", 2, 4),
                ]),
            ]),
        ]);
}

/// <summary>
/// Germany, Gymnasium (Klasse 5–13, G9) – areas added to the subjects of <see cref="GermanyPrimary"/>. Structured by the
/// KMK Bildungsstandards Mathematik für den Mittleren Schulabschluss (Leitideen Zahl, Messen, Raum und Form,
/// funktionaler Zusammenhang, Daten und Zufall) and für die Allgemeine Hochschulreife (Analysis, Analytische Geometrie,
/// Stochastik). Grade ranges are the usual order in the Länder; parents can pick any topic.
/// </summary>
public static class GermanySecondary
{
    public static IReadOnlyList<CurriculumSubject> Subjects { get; } =
    [
        new("deutsch", "Deutsch",
        [
            new("Rechtschreibung und Zeichensetzung (Klasse 5–10)",
            [
                new("de-dasdass", "das oder dass", "Artikel, Relativpronomen oder Konjunktion – mit Ersatzprobe.", 5, 7, GermanSecondary.DasDass),
                new("de-kommas", "Kommas setzen", "Nebensätze, Aufzählungen, Relativsätze, Infinitivgruppen, Anreden.", 5, 8, GermanSecondary.Commas),
            ]),
            new("Grammatik (Klasse 5–10)",
            [
                new("de-faelle", "Die vier Fälle", "Nominativ, Genitiv, Dativ, Akkusativ bestimmen.", 5, 7, GermanSecondary.Cases),
                new("de-zeitformen6", "Die sechs Zeitformen", "Präsens bis Futur II bestimmen und bilden.", 5, 7, GermanSecondary.Tenses),
                new("de-aktivpassiv", "Aktiv und Passiv", "Erkennen und das Vorgangspassiv bilden.", 7, 8, GermanSecondary.Passive),
                new("de-konjunktiv", "Indirekte Rede", "Konjunktiv I in der indirekten Rede.", 8, 10, GermanSecondary.Subjunctive),
            ]),
        ]),
        new("englisch", "Englisch",
        [
            new("Wortschatz und Grammatik (Klasse 5–10)",
            [
                new("en-vokabeln", "Vocabulary", "Grundwortschatz Klasse 5–9: Deutsch ↔ Englisch.", 5, 9, EnglishGenerators.Vocabulary),
                new("en-verben", "Irregular verbs", "Simple past und past participle der unregelmäßigen Verben.", 5, 8, EnglishGenerators.IrregularVerbs),
                new("en-zeiten", "Tenses", "Simple present, present progressive, simple past, present perfect, will-future mit Signalwörtern.", 5, 8, EnglishGenerators.Tenses),
                new("en-steigerung", "Comparison of adjectives", "Comparative und superlative, auch unregelmäßig.", 5, 7, EnglishGenerators.Comparison),
                new("en-ifclauses", "If-clauses", "Bedingungssätze Typ 1, 2 und 3.", 7, 9, EnglishGenerators.IfClauses),
            ]),
        ]),
        new("mathematik", "Mathematik",
        [
            new("Zahlen und Rechnen (Klasse 5–10)",
            [
                new("ma-brueche", "Brüche", "Kürzen, erweitern, addieren, subtrahieren, multiplizieren, dividieren.", 5, 6, MathSecondary.Fractions),
                new("ma-dezimal", "Dezimalzahlen", "Runden, rechnen mit Dezimalzahlen, mal und geteilt durch Zehnerpotenzen.", 5, 6, MathSecondary.Decimals),
                new("ma-negativ", "Negative Zahlen", "Rechnen mit ganzen Zahlen, Vorzeichenregeln, Punkt vor Strich.", 6, 7, MathSecondary.Integers),
                new("ma-prozent", "Prozentrechnung", "Prozentwert, Prozentsatz, Grundwert, Rabatt, Mehrwertsteuer, Zinsen und Zinseszins.", 6, 8, MathSecondary.Percent),
                new("ma-potenzen", "Potenzen und Wurzeln", "Quadratzahlen, Wurzeln, Potenzgesetze, negative Exponenten, wissenschaftliche Schreibweise.", 8, 10, MathSecondary.Powers),
            ]),
            new("Gleichungen und Funktionen (Klasse 7–10)",
            [
                new("ma-gleichungen", "Gleichungen lösen", "Lineare Gleichungen, auch mit Klammern und Brüchen.", 7, 8, MathSecondary.Equations),
                new("ma-linear", "Lineare Funktionen", "Funktionswerte, Steigung, y-Achsenabschnitt, Nullstelle, Schnittpunkt.", 8, 9, MathSecondary.LinearFunctions),
                new("ma-lgs", "Gleichungssysteme", "Zwei Gleichungen mit zwei Unbekannten.", 8, 9, MathSecondary.Systems),
                new("ma-quadratisch", "Quadratische Gleichungen", "Nullprodukt, p-q-Formel, abc-Formel, Scheitelpunkt.", 9, 10, MathSecondary.Quadratic),
            ]),
            new("Geometrie (Klasse 5–10)",
            [
                new("ma-flaechen", "Flächen und Körper", "Rechteck, Dreieck, Trapez, Kreis; Quader, Prisma, Zylinder, Kegel, Kugel.", 5, 10, MathSecondary.Geometry),
                new("ma-pythagoras", "Pythagoras und Trigonometrie", "Satz des Pythagoras, Sinus, Kosinus, Tangens im rechtwinkligen Dreieck.", 9, 10, MathSecondary.Pythagoras),
            ]),
            new("Daten und Zufall (Klasse 7–10)",
            [
                new("ma-wahrscheinlichkeit", "Wahrscheinlichkeit", "Laplace-Experimente, Urnen, zweistufige Zufallsexperimente, Gegenereignis.", 7, 10, MathSecondary.Probability),
            ]),
            new("Oberstufe (Klasse 11–13)",
            [
                new("ma-ableitung", "Ableitungen", "Ableitungsregeln, Tangentensteigung, Extrem- und Wendepunkte.", 11, 13, MathUpper.Derivatives),
                new("ma-integral", "Integrale", "Stammfunktionen, bestimmte Integrale, Flächen.", 11, 13, MathUpper.Integrals),
                new("ma-exponential", "Exponential- und Logarithmusfunktionen", "Wachstum und Zerfall, Exponentialgleichungen, Logarithmen.", 11, 13, MathUpper.Exponential),
                new("ma-vektoren", "Vektoren und analytische Geometrie", "Vektoren, Skalarprodukt, Längen, Abstände, Geraden.", 11, 13, MathUpper.Vectors),
                new("ma-stochastik", "Stochastik", "Binomialverteilung, Erwartungswert, Standardabweichung.", 11, 13, MathUpper.Stochastics),
            ]),
        ]),
        new("naturwissenschaften", "Naturwissenschaften",
        [
            new("Physik (Klasse 7–12)",
            [
                new("ph-formeln", "Mit Formeln rechnen", "Geschwindigkeit, Dichte, Ohmsches Gesetz, Leistung, Kraft, Arbeit, Energie.", 7, 12, ScienceGenerators.Physics),
            ]),
            new("Chemie (Klasse 8–12)",
            [
                new("ch-rechnen", "Chemisches Rechnen", "Atome zählen, molare Masse, Stoffmenge, Konzentration, pH-Wert.", 8, 12, ScienceGenerators.Chemistry),
            ]),
        ]),
    ];
}

/// <summary>School in Germany from Klasse 1 to the Abitur: <see cref="GermanyPrimary"/> plus <see cref="GermanySecondary"/>.</summary>
public static class GermanySchool
{
    public static Curriculum Curriculum { get; } = GermanyPrimary.Curriculum with
    {
        Id = "DE-de-schule",
        Name = "Schule in Deutschland (Klasse 1–13)",
        ToGrade = 13,
        Source = GermanyPrimary.Curriculum.Source + "; KMK-Bildungsstandards Mittlerer Schulabschluss und Allgemeine Hochschulreife (Mathematik, Deutsch, erste Fremdsprache)",
        Subjects = GermanyPrimary.Curriculum.Subjects
            .Select(s => GermanySecondary.Subjects.FirstOrDefault(x => x.Id == s.Id) is { } more ? s with { Areas = [.. s.Areas, .. more.Areas] } : s)
            .Concat(GermanySecondary.Subjects.Where(x => GermanyPrimary.Curriculum.Subjects.All(s => s.Id != x.Id)))
            .ToList(),
    };
}


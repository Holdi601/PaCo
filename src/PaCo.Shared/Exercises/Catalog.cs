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
        new(MathGenerators.AddSub, "de", MathGenerators.PlusMinus, Translatable: true),
        new(MathGenerators.MulDiv, "de", MathGenerators.MalGeteilt, Translatable: true),
        new(MathGenerators.Sequences, "de", MathGenerators.Folgen, Translatable: true),
        new(MathGenerators.PlaceValue, "de", MathGenerators.Stellenwert, Translatable: true),
        new(MathGenerators.Money, "de", MathGenerators.Geld, Translatable: true),
        new(MathGenerators.Clock, "de", MathGenerators.Uhrzeit, Translatable: true),
        new(MathGenerators.WordProblems, "de", MathGenerators.Sachaufgaben, Translatable: true),
    ];

    public static IReadOnlyList<Curriculum> Curricula { get; } = [GermanyPrimary.Curriculum];

    public static ExerciseGenerator? Generator(string id) => Generators.FirstOrDefault(g => g.Id == id);

    /// <summary>A generator writes directly in this language (otherwise translated exercises from the bank are used).</summary>
    public static bool GeneratesIn(string generatorId, string language) =>
        Generator(generatorId)?.Language == language.Split('-')[0].ToLowerInvariant();

    /// <summary>
    /// Topics for a language without own generators: the translatable topics of the German curriculum (exercises come
    /// translated from the exercise bank, see tools/exercises/build_bank.py).
    /// </summary>
    public static Curriculum TranslatedCurriculum { get; } = GermanyPrimary.Curriculum with
    {
        Id = "translated-grundschule",
        Subjects = GermanyPrimary.Curriculum.Subjects.Select(s => s with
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
                    new("de-lesen-gedichte", "Gedichte und Medien", "Gedichte, Bilderbücher, Kindermedien erschließen.", 2, 4),
                ]),
                new("Schreiben",
                [
                    new("de-rechtschreibung", "Richtig schreiben", "Großschreibung von Nomen, ie/i, ei, Doppelkonsonanten, ck, tz, ß, Auslautverhärtung (d/t, g/k, b/p), ä/e.", 1, 4, LanguageGenerators.Spelling),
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

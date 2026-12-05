using PaCo.Shared;
using PaCo.Shared.Exercises;

namespace PaCo.Tests;

public class ExerciseTests
{
    public static IEnumerable<object[]> AllGenerators() => ExerciseCatalog.Generators.Select(g => new object[] { g.Id });

    [Theory]
    [MemberData(nameof(AllGenerators))]
    public void EveryExerciseIsDeterministicAndKnowsItsAnswers(string id)
    {
        for (var level = Levels.Min; level <= Levels.Max; level++)
        {
            for (var seed = 0; seed < 300; seed++)
            {
                var e = ExerciseCatalog.Generate(id, level, seed);
                Assert.Equal(PaCoJson.Serialize(e), PaCoJson.Serialize(ExerciseCatalog.Generate(id, level, seed)));
                Assert.NotEmpty(e.Questions);
                foreach (var q in e.Questions)
                {
                    Assert.False(string.IsNullOrWhiteSpace(q.Prompt), $"{id} L{level} S{seed}: empty prompt");
                    Assert.True(q.Check(q.Answer), $"{id} L{level} S{seed}: answer '{q.Answer}' fails its own check ({q.Prompt})");
                    if (q.Kind == AnswerKind.Choice && q.Multiple)
                    {
                        var right = Answers.SetOf(q.Answer);
                        Assert.NotEmpty(right);
                        Assert.All(right, a => Assert.Contains(a, q.Options));
                        Assert.Contains(q.Options, o => !right.Contains(o));
                        if (!q.Inline) Assert.Equal(q.Options.Count, q.Options.Distinct().Count());
                        // Every single wrong option is wrong, and so is "all right ones plus one wrong one".
                        Assert.All(q.Options.Where(o => !right.Contains(o)), o => Assert.False(q.Check(o)));
                        Assert.False(q.Check(Answers.Lines(right.Append(q.Options.First(o => !right.Contains(o))))));
                        if (right.Count > 1) Assert.False(q.Check(right.First()));
                    }
                    else if (q.Kind == AnswerKind.Choice)
                    {
                        Assert.True(q.Options.Count >= 2, $"{id} L{level} S{seed}: too few options ({q.Prompt})");
                        // Inline: the words of a sentence ("das … das") may repeat – but never the answer.
                        if (!q.Inline) Assert.Equal(q.Options.Count, q.Options.Distinct().Count());
                        Assert.Single(q.Options, o => o == q.Answer);
                        Assert.All(q.Options.Where(o => o != q.Answer), o => Assert.False(q.Check(o)));
                    }
                    if (q.Kind == AnswerKind.Number) Assert.NotNull(Answers.ParseNumber(q.Answer));
                }
            }
        }
    }

    [Fact]
    public void StoriesAreAlwaysNewAndContainTheirAnswers()
    {
        for (var level = 1; level <= 10; level++)
        {
            var texts = new HashSet<string>();
            for (var seed = 0; seed < 300; seed++)
            {
                var e = ReadingStories.Generate(level, seed);
                texts.Add(e.Passage!);
                foreach (var q in e.Questions.Where(q => q.Skill is "wer" or "farbe" or "zahl" or "zuordnung" or "farbe2" or "nebendetail" or "name" or "wo-genau"))
                    Assert.Contains(q.Answer, e.Passage!, StringComparison.OrdinalIgnoreCase);
                foreach (var q in e.Questions.Where(q => q.Skill == "wo"))
                    Assert.Contains(q.Answer, e.Passage!, StringComparison.OrdinalIgnoreCase);
            }
            Assert.True(texts.Count >= 295, $"level {level}: only {texts.Count} different stories in 300");
        }
    }

    [Fact]
    public void HigherLevelsMeanLongerTextsAndMoreQuestions()
    {
        double Avg(int level, Func<Exercise, int> f) => Enumerable.Range(0, 100).Select(s => f(ReadingStories.Generate(level, s))).Average();
        Assert.True(Avg(10, e => e.Passage!.Length) > Avg(5, e => e.Passage!.Length));
        Assert.True(Avg(5, e => e.Passage!.Length) > Avg(1, e => e.Passage!.Length));
        Assert.True(Avg(10, e => e.Questions.Count) > Avg(1, e => e.Questions.Count));
        // Hard question types only on higher levels.
        Assert.DoesNotContain(Enumerable.Range(0, 100).SelectMany(s => ReadingStories.Generate(3, s).Questions), q => q.Skill is "warum" or "reihenfolge" or "nicht");
        Assert.Contains(Enumerable.Range(0, 100).SelectMany(s => ReadingStories.Generate(9, s).Questions), q => q.Skill == "nicht");
    }

    /// <summary>Higher levels ask for more precise details (not just longer texts): who did what, where exactly, small details.</summary>
    [Fact]
    public void HigherLevelsAskForFinerDetails()
    {
        string[] fine = ["zuordnung", "vergleich", "wo-genau", "warum", "reihenfolge", "farbe2", "nebendetail", "rechnen", "unterschied", "nicht", "richtig-falsch-genau"];
        double Share(int level) => Enumerable.Range(0, 200).SelectMany(s => ReadingStories.Generate(level, s).Questions).Average(q => fine.Contains(q.Skill) ? 1.0 : 0.0);
        Assert.Equal(0, Share(1));
        Assert.Equal(0, Share(2));
        Assert.True(Share(6) > Share(4));
        Assert.True(Share(8) >= 0.5, $"level 8: only {Share(8):P0} detail questions");
        Assert.True(Share(10) >= Share(7));
        // From level 9 some answers must be written (no options to guess from).
        Assert.Contains(Enumerable.Range(0, 50).SelectMany(s => ReadingStories.Generate(9, s).Questions), q => q.Kind == AnswerKind.Text);
        // The text stops growing at level 7 – level 10 is harder because of the questions, not because it is longer.
        double Len(int level) => Enumerable.Range(0, 100).Average(s => ReadingStories.Generate(level, s).Passage!.Length);
        Assert.True(Math.Abs(Len(10) - Len(7)) < Len(7) * 0.05);
    }

    [Theory]
    [InlineData("3,50", "3,5", true)]
    [InlineData("3.50", "3,5", true)]
    [InlineData("3,50 €", "3,5", true)]
    [InlineData("1.000", "1000", true)]
    [InlineData("12", "13", false)]
    [InlineData("0,125", "0,125", true)]
    [InlineData("0.125", "0,125", true)]
    [InlineData("0,125", "125", false)]
    [InlineData("6/8", "3/4", true)]
    [InlineData("0,75", "3/4", true)]
    [InlineData("4/6", "2/3", true)]
    [InlineData("-3/4", "-3/4", true)]
    [InlineData("−5", "-5", true)]
    [InlineData("1.234,5", "1234,5", false)]
    public void NumbersAreCheckedTolerantly(string input, string answer, bool ok) =>
        Assert.Equal(ok, new Question { Kind = AnswerKind.Number, Answer = answer }.Check(input));

    [Theory]
    [InlineData("16:15", true)]
    [InlineData("16.15", true)]
    [InlineData("16 Uhr 15", true)]
    [InlineData("16:50", false)]
    public void TimesAreCheckedTolerantly(string input, bool ok) =>
        Assert.Equal(ok, new Question { Kind = AnswerKind.Time, Answer = "16:15" }.Check(input));

    [Fact]
    public void LevelAdaptsToResults()
    {
        Assert.Equal(5, Levels.Next(4, 5, 5));   // 100 % → up
        Assert.Equal(4, Levels.Next(4, 3, 5));   // 60 % → stay
        Assert.Equal(3, Levels.Next(4, 2, 5));   // 40 % → down
        Assert.Equal(10, Levels.Next(10, 5, 5)); // never above 10
        Assert.Equal(1, Levels.Next(1, 0, 5));
    }

    [Fact]
    public void CurriculumPointsToExistingGeneratorsAndIsFoundByLanguage()
    {
        var de = ExerciseCatalog.CurriculumFor("DE", "de-DE");
        Assert.NotNull(de);
        Assert.All(de!.Topics.Where(t => t.GeneratorId is not null), t => Assert.NotNull(ExerciseCatalog.Generator(t.GeneratorId!)));
        Assert.All(ExerciseCatalog.Generators, g => Assert.StartsWith(g.Language + ".", g.Id));
        Assert.Same(de, ExerciseCatalog.CurriculumFor("AT", "de")); // no Austrian one yet → German of Germany
        Assert.Null(ExerciseCatalog.CurriculumFor("GB", "en"));     // no English exercises yet
        Assert.Contains(de.TopicsForGrade(2), t => t.GeneratorId == ReadingStories.TopicId);
    }
}

public class SentenceExerciseTests
{
    [Fact]
    public void StolperwortIsInsertedIntoAnOtherwiseUnchangedSentence()
    {
        for (var level = Levels.Min; level <= Levels.Max; level++)
            for (var seed = 0; seed < 100; seed++)
                foreach (var q in SentenceGenerators.Stolperwoerter(level, seed).Questions)
                {
                    Assert.True(q.Inline);
                    var rest = q.Options.ToList();
                    rest.RemoveAt(rest.IndexOf(q.Answer));
                    // Without the odd word the sentence's own words remain, starting with a capital letter.
                    Assert.True(char.IsUpper(rest[0][0]), string.Join(' ', q.Options));
                    Assert.NotEqual(0, q.Options.ToList().IndexOf(q.Answer));
                }
    }

    [Fact]
    public void LetterGapsKeepTheWordRecognisable()
    {
        var r = new Random(1);
        foreach (var w in new[] { "Fahrrad", "Schneemann", "Brücke", "Straße", "Bus", "Eichhörnchen" })
        {
            var m = SentenceGenerators.Mask(w, r, 1);
            Assert.Equal(w.Length, m.Length);
            Assert.Contains('_', m);
            Assert.True(m.Count(c => c != '_') >= w.Length / 2, m);
        }
    }

    [Fact]
    public void MultipleChoiceNeedsExactlyTheRightOptions()
    {
        var q = new Question { Kind = AnswerKind.Choice, Multiple = true, Options = ["Hund", "läuft", "Garten"], Answer = "Hund\nGarten" };
        Assert.True(q.Check("Garten\nHund"));
        Assert.False(q.Check("Hund"));
        Assert.False(q.Check("Hund\nGarten\nläuft"));
        Assert.False(q.Check(""));
    }
}

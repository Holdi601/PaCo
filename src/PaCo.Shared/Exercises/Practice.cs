namespace PaCo.Shared.Exercises;

/// <summary>
/// The parents' exercise settings for a child: which topics, which level (fixed or adapting), and how many minutes
/// a solved block earns. A block = one generated exercise (e.g. one story with its questions).
/// </summary>
public sealed record PracticeSettings
{
    /// <summary>Generator ids (see <see cref="ExerciseCatalog"/>); empty = exercises off.</summary>
    public IReadOnlyList<string> Topics { get; init; } = [];

    /// <summary>Fixed level, or the start level when <see cref="Adaptive"/>.</summary>
    public int Level { get; init; } = 3;

    /// <summary>Level goes up after ≥ 80 % and down after &lt; 50 % (per topic).</summary>
    public bool Adaptive { get; init; } = true;

    public int MinutesPerBlock { get; init; } = 10;

    public int BlocksPerDay { get; init; } = 3;

    /// <summary>Exercises to solve before the day's PC time starts (0 = off).</summary>
    public int FirstBlocks { get; init; }

    /// <summary>Share of correct answers needed for the minutes.</summary>
    public int PassPercent { get; init; } = 80;

    public bool Enabled => Topics.Count > 0 && MinutesPerBlock > 0 && BlocksPerDay > 0;
}

/// <summary>A ready (machine-translated, checked) exercise from the server's exercise bank, with its answers.</summary>
public sealed record BankExercise(string Id, Exercise Exercise);

/// <summary>Result of one block, reported to the server for the parents' statistics.</summary>
public sealed record PracticeResult
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid ChildId { get; init; }

    public DateTimeOffset TimeUtc { get; init; }

    public string TopicId { get; init; } = "";

    public int Level { get; init; }

    public int Correct { get; init; }

    public int Total { get; init; }

    public int Seconds { get; init; }

    /// <summary>Minutes earned (0 = not passed).</summary>
    public int Minutes { get; init; }

    /// <summary>Id of the translated exercise from the bank (null = generated on the PC).</summary>
    public string? BankId { get; init; }

    /// <summary>Per question: skill and whether it was right (which kinds of questions are hard).</summary>
    public IReadOnlyList<SkillResult> Skills { get; init; } = [];
}

public sealed record SkillResult(string Skill, bool Correct);

public static class Practice
{
    /// <summary>Earned minutes are booked like unlock codes, with nonces above the real code range (0–999).</summary>
    public const int RewardNonceBase = 100_000;

    public static bool IsReward(RedeemedCode c) => c.Nonce >= RewardNonceBase;

    public static int BlocksToday(DayUsage usage) => usage.Codes.Count(IsReward);

    /// <summary>Wait after a failed block – no clicking through answers.</summary>
    public static readonly TimeSpan RetryWait = TimeSpan.FromMinutes(2);

    /// <summary>
    /// Topics the child can practise now: generated directly in the child's language, or translated ones in the
    /// exercise bank the server sent with the policy.
    /// </summary>
    public static IReadOnlyList<string> UsableTopics(ChildPolicy child) =>
        child.Practice.Topics.Where(t => ExerciseCatalog.Generator(t) is not null
                && (ExerciseCatalog.GeneratesIn(t, child.Language) || child.PracticeBank.Any(b => b.Exercise.TopicId == t)))
            .Distinct().ToList();

    /// <summary>A bank exercise of the topic: closest to the level, not yet used if possible.</summary>
    public static BankExercise? PickFromBank(ChildPolicy child, string topic, int level, ICollection<string> used, Random random) =>
        child.PracticeBank.Where(b => b.Exercise.TopicId == topic)
            .OrderBy(b => used.Contains(b.Id))
            .ThenBy(b => Math.Abs(b.Exercise.Level - level))
            .ThenBy(_ => random.Next())
            .FirstOrDefault();

    /// <summary>The exercise as shown to the child: without the answers (they are re-computed for checking).</summary>
    public static Exercise WithoutAnswers(Exercise e) => e with { Questions = e.Questions.Select(q => q with { Answer = "" }).ToList() };

    /// <summary>Checks the child's answers against the re-generated exercise.</summary>
    public static (int Correct, List<SkillResult> Skills) Check(Exercise e, IReadOnlyList<string?> answers)
    {
        var skills = e.Questions.Select((q, i) => new SkillResult(q.Skill, q.Check(i < answers.Count ? answers[i] : null))).ToList();
        return (skills.Count(s => s.Correct), skills);
    }

    /// <summary>Exercises required before the PC time are not yet solved today.</summary>
    /// <summary>"Practise first" still open – never when no topic can be practised (e.g. no exercises in the child's language yet).</summary>
    public static bool FirstStillOpen(ChildPolicy child, DayUsage usage)
    {
        var s = child.Practice;
        return s.Enabled && s.FirstBlocks > 0 && BlocksToday(usage) < Math.Min(s.FirstBlocks, s.BlocksPerDay) && UsableTopics(child).Count > 0;
    }

    public static bool Passed(PracticeSettings s, int correct, int total) => total > 0 && correct * 100 >= s.PassPercent * total;
}

/// <summary>Days in a row with at least one passed exercise block (shown to the child as a little reward).</summary>
public sealed class PracticeStreak
{
    public DateOnly LastDay { get; set; }

    public int Days { get; set; }

    /// <summary>Counts a passed block on <paramref name="day"/>; returns the streak length.</summary>
    public int Passed(DateOnly day)
    {
        if (LastDay == day) return Days;
        Days = LastDay == day.AddDays(-1) ? Days + 1 : 1;
        LastDay = day;
        return Days;
    }
}

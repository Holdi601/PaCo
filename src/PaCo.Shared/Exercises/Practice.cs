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

    /// <summary>The exercise as shown to the child: without the answers (they are re-computed for checking).</summary>
    public static Exercise WithoutAnswers(Exercise e) => e with { Questions = e.Questions.Select(q => q with { Answer = "" }).ToList() };

    /// <summary>Checks the child's answers against the re-generated exercise.</summary>
    public static (int Correct, List<SkillResult> Skills) Check(Exercise e, IReadOnlyList<string?> answers)
    {
        var skills = e.Questions.Select((q, i) => new SkillResult(q.Skill, q.Check(i < answers.Count ? answers[i] : null))).ToList();
        return (skills.Count(s => s.Correct), skills);
    }

    /// <summary>Exercises required before the PC time are not yet solved today.</summary>
    public static bool FirstStillOpen(PracticeSettings s, DayUsage usage) =>
        s.Enabled && s.FirstBlocks > 0 && BlocksToday(usage) < Math.Min(s.FirstBlocks, s.BlocksPerDay);

    public static bool Passed(PracticeSettings s, int correct, int total) => total > 0 && correct * 100 >= s.PassPercent * total;
}

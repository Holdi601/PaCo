using System.Globalization;

namespace PaCo.Shared.Exercises;

public enum AnswerKind
{
    /// <summary>Pick one of <see cref="Question.Options"/>.</summary>
    Choice,
    /// <summary>A number (whole or decimal, "3,50" and "3.50" both work).</summary>
    Number,
    /// <summary>A clock time "16:15" (also "16.15" or "16 Uhr 15").</summary>
    Time,
    /// <summary>A word, compared without case and surrounding spaces.</summary>
    Text,
}

public sealed record Question
{
    public string Prompt { get; init; } = "";

    public AnswerKind Kind { get; init; }

    /// <summary>Answer options for <see cref="AnswerKind.Choice"/> (already shuffled).</summary>
    public IReadOnlyList<string> Options { get; init; } = [];

    /// <summary>The correct answer (for a choice: the option text; with <see cref="Multiple"/> the right options, one per line).</summary>
    public string Answer { get; init; } = "";

    /// <summary>Choice: several options can be right – all right ones have to be picked (and no wrong one).</summary>
    public bool Multiple { get; init; }

    /// <summary>Choice: the options are the words of a sentence in their order – shown in a row to tap, not as a list.</summary>
    public bool Inline { get; init; }

    /// <summary>What the question checks (for the statistics: "wer", "farbe", "reihenfolge", "warum", …).</summary>
    public string Skill { get; init; } = "";

    public bool Check(string? input) => Answers.IsCorrect(this, input);
}

/// <summary>
/// One generated exercise. Generated from (topic, level, seed) – the same three values always give the same exercise,
/// so the solution never has to be stored on the child's PC: it is computed again when checking.
/// </summary>
public sealed record Exercise
{
    public string TopicId { get; init; } = "";

    public int Level { get; init; }

    public int Seed { get; init; }

    public string Title { get; init; } = "";

    public string Instruction { get; init; } = "";

    /// <summary>Reading text (reading comprehension), otherwise null.</summary>
    public string? Passage { get; init; }

    public IReadOnlyList<Question> Questions { get; init; } = [];
}

public static class Answers
{
    public static bool IsCorrect(Question q, string? input)
    {
        var a = (input ?? "").Trim();
        if (a.Length == 0) return false;
        return q.Kind switch
        {
            AnswerKind.Choice when q.Multiple => SetOf(a).SetEquals(SetOf(q.Answer)),
            AnswerKind.Choice => string.Equals(a, q.Answer, StringComparison.Ordinal),
            AnswerKind.Number => ParseNumber(q.Answer) is { } expected && ParseNumbers(a).Contains(expected),
            AnswerKind.Time => ParseTime(a) is { } t && t == ParseTime(q.Answer),
            _ => string.Equals(Normalize(a), Normalize(q.Answer), StringComparison.Ordinal),
        };
    }

    /// <summary>Picked options of a <see cref="Question.Multiple"/> question: one per line, order does not matter.</summary>
    public static HashSet<string> SetOf(string lines) =>
        lines.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal);

    public static string Lines(IEnumerable<string> options) => string.Join("\n", options);

    /// <summary>The number as written in an answer (generated answers: German format, fractions as "3/4").</summary>
    public static decimal? ParseNumber(string s) => ParseNumbers(s).Select(d => (decimal?)d).LastOrDefault();

    /// <summary>
    /// Every way the input can be read: "3,5" and "3.5" (decimal point), "1.000" = 1000 (German thousands) or 1.0,
    /// "3/4" and "-3/4" (fractions), "−5" (typographic minus). A comma is always the decimal comma.
    /// </summary>
    public static IEnumerable<decimal> ParseNumbers(string s)
    {
        var de = CultureInfo.GetCultureInfo("de-DE");
        var t = s.Replace("€", "").Replace("ct", "").Replace(" ", "").Replace("−", "-").Trim();
        var slash = t.IndexOf('/');
        if (slash > 0)
        {
            if (ParseNumber(t[..slash]) is { } n && ParseNumber(t[(slash + 1)..]) is { } d && d != 0) yield return n / d;
            yield break;
        }
        if (!t.Contains(',') && t.Count(c => c == '.') == 1 && t.Length - t.IndexOf('.') == 4 && !s.Contains('€')
            && decimal.TryParse(t.Replace(".", ""), NumberStyles.Number, de, out var thousands))
            yield return thousands;
        if (t.Count(c => c == '.') + t.Count(c => c == ',') <= 1 && decimal.TryParse(t.Replace(".", ","), NumberStyles.Number, de, out var value))
            yield return value;
    }

    public static int? ParseTime(string s)
    {
        var digits = new string(s.Select(c => char.IsDigit(c) ? c : ' ').ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (digits.Length is < 1 or > 2 || !int.TryParse(digits[0], out var h)) return null;
        var m = digits.Length == 2 && int.TryParse(digits[1], out var mm) ? mm : 0;
        return h is >= 0 and < 24 && m is >= 0 and < 60 ? h * 60 + m : null;
    }

    private static string Normalize(string s) =>
        string.Join(' ', s.Trim().ToLowerInvariant().Replace(" /", "/").Replace("/ ", "/").Replace('−', '-').Split(' ', StringSplitOptions.RemoveEmptyEntries));
}

/// <summary>Difficulty 1–10. Parents set a level, or it adapts: ≥ 80 % correct → one up, &lt; 50 % → one down.</summary>
public static class Levels
{
    public const int Min = 1;
    public const int Max = 10;

    public static int Clamp(int level) => Math.Clamp(level, Min, Max);

    public static int Next(int level, int correct, int total)
    {
        if (total <= 0) return Clamp(level);
        var share = (double)correct / total;
        return Clamp(share >= 0.8 ? level + 1 : share < 0.5 ? level - 1 : level);
    }

    /// <summary>Usual levels per school grade (a level range is a suggestion, not a limit).</summary>
    public static (int From, int To) ForGrade(int grade) => grade switch
    {
        1 => (1, 3),
        2 => (3, 5),
        3 => (5, 8),
        _ => (7, 10),
    };
}

/// <summary>Small helpers shared by the generators.</summary>
internal static class Gen
{
    public static T Pick<T>(this Random r, IReadOnlyList<T> list) => list[r.Next(list.Count)];

    public static List<T> PickDistinct<T>(this Random r, IReadOnlyList<T> list, int count, IEnumerable<T>? except = null)
    {
        var pool = list.Except(except ?? []).Distinct().ToList();
        var result = new List<T>();
        while (result.Count < count && pool.Count > 0)
        {
            var i = r.Next(pool.Count);
            result.Add(pool[i]);
            pool.RemoveAt(i);
        }
        return result;
    }

    public static List<T> Shuffled<T>(this Random r, IEnumerable<T> items)
    {
        var list = items.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = r.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    /// <summary>A choice question: correct answer plus distinct distractors, shuffled.</summary>
    public static Question Choice(Random r, string prompt, string answer, IEnumerable<string> distractors, int options, string skill)
    {
        var wrong = distractors.Where(d => !string.Equals(d, answer, StringComparison.Ordinal)).Distinct().ToList();
        var chosen = r.PickDistinct(wrong, Math.Max(1, options - 1));
        return new Question { Prompt = prompt, Kind = AnswerKind.Choice, Answer = answer, Options = r.Shuffled(chosen.Append(answer)), Skill = skill };
    }

    public static Question Number(string prompt, decimal answer, string skill) =>
        new() { Prompt = prompt, Kind = AnswerKind.Number, Answer = answer.ToString(CultureInfo.GetCultureInfo("de-DE")), Skill = skill };

    public static string Euro(decimal amount) => amount.ToString("0.00", CultureInfo.GetCultureInfo("de-DE")) + " €";
}

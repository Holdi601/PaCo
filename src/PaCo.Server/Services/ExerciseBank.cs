using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using PaCo.Shared;
using PaCo.Shared.Exercises;

namespace PaCo.Server.Services;

/// <summary>
/// Translated exercises for languages without their own generators (built with tools/exercises/build_bank.py).
/// Read from the files shipped with the server (ExerciseBank/{lang}.json) and from {DataDir}/exercise-bank/{lang}.json
/// (extra banks without a new release). Files are re-read when they change.
/// </summary>
public sealed class ExerciseBank(IWebHostEnvironment env, IOptions<ServerOptions> options)
{
    private sealed record BankFile(string Language, List<BankExercise> Items);

    private readonly ConcurrentDictionary<string, (DateTime Stamp, IReadOnlyList<BankExercise> Items)> cache = new();

    private IEnumerable<string> Files(string lang) =>
    [
        Path.Combine(env.ContentRootPath, "ExerciseBank", $"{lang}.json"),
        Path.Combine(options.Value.DataDir, "exercise-bank", $"{lang}.json"),
    ];

    public IReadOnlyList<BankExercise> For(string language)
    {
        var lang = language.Split('-')[0].ToLowerInvariant();
        if (lang.Any(ch => !char.IsAsciiLetterLower(ch))) return [];
        var files = Files(language.Contains('-') ? language : lang).Concat(Files(lang)).Distinct().Where(File.Exists).ToList();
        var stamp = files.Select(File.GetLastWriteTimeUtc).DefaultIfEmpty().Max();
        if (cache.TryGetValue(language, out var c) && c.Stamp == stamp) return c.Items;
        var items = files.SelectMany(f =>
            {
                try { return PaCoJson.Deserialize<BankFile>(File.ReadAllText(f))?.Items ?? []; }
                catch (Exception) { return []; }   // a broken file must not break the policy
            })
            .Where(i => i?.Exercise is { Questions.Count: > 0 } && ExerciseCatalog.Generator(i.Exercise.TopicId)?.Translatable == true)
            .DistinctBy(i => i.Id).ToList();
        cache[language] = (stamp, items);
        return items;
    }

    public bool Has(string language) => For(language).Count > 0;

    /// <summary>
    /// A few unused exercises per topic around the child's level, so the PC can practise offline. The PC picks the one
    /// closest to its own (adaptive) level. Already tried ones come last – only used again when the bank is exhausted.
    /// </summary>
    public IReadOnlyList<BankExercise> Pick(string language, PracticeSettings settings, IReadOnlyDictionary<string, int> levelByTopic,
        IReadOnlySet<string> used, int seed)
    {
        if (!settings.Enabled || settings.Topics.Count == 0) return [];
        var all = For(language);
        if (all.Count == 0) return [];
        var rnd = new Random(seed);
        var result = new List<BankExercise>();
        foreach (var topic in settings.Topics.Where(t => !ExerciseCatalog.GeneratesIn(t, language)))
        {
            var level = levelByTopic.TryGetValue(topic, out var l) ? l : settings.Level;
            int[] levels = settings.Adaptive ? [level - 1, level, level + 1] : [level];
            foreach (var lv in levels.Where(x => x is >= Levels.Min and <= Levels.Max))
                result.AddRange(all.Where(i => i.Exercise.TopicId == topic && i.Exercise.Level == lv)
                    .OrderBy(i => used.Contains(i.Id)).ThenBy(_ => rnd.Next()).Take(lv == level ? 4 : 2));
        }
        return result;
    }
}

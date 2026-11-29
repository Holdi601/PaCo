#:project ../../src/PaCo.Shared/PaCo.Shared.csproj
// Prints generated exercises with solutions, e.g.:
//   dotnet run tools/exercises/preview.cs -- de.lesen.geschichte 5 3     (topic, level, how many)
using PaCo.Shared.Exercises;

var id = args.ElementAtOrDefault(0) ?? ReadingStories.TopicId;
var level = int.TryParse(args.ElementAtOrDefault(1), out var l) ? l : 3;
var count = int.TryParse(args.ElementAtOrDefault(2), out var c) ? c : 2;
var seed0 = Random.Shared.Next();
for (var i = 0; i < count; i++)
{
    var e = ExerciseCatalog.Generate(id, level, seed0 + i);
    Console.WriteLine($"=== {e.Title} (Stufe {e.Level}, Seed {e.Seed})");
    if (e.Passage is not null) Console.WriteLine(e.Passage);
    foreach (var q in e.Questions)
        Console.WriteLine($"  • {q.Prompt}" + (q.Options.Count > 0 ? $"  [{string.Join(" | ", q.Options)}]" : "") + $"  → {q.Answer}");
    Console.WriteLine();
}

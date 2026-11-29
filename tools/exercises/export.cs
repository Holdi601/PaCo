#:project ../../src/PaCo.Shared/PaCo.Shared.csproj
#:property JsonSerializerIsReflectionEnabledByDefault=true
#:property PublishAot=false
// Exports generated exercises WITH answers as JSON (one array) for the exercise bank:
//   dotnet run tools/exercises/export.cs -- <topic> <level> <count> <firstSeed>
using PaCo.Shared;
using PaCo.Shared.Exercises;

var topic = args[0];
var level = int.Parse(args[1]);
var count = int.Parse(args[2]);
var first = int.Parse(args[3]);
var list = Enumerable.Range(first, count).Select(seed => ExerciseCatalog.Generate(topic, level, seed)).ToList();
Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine(PaCoJson.Serialize(list));

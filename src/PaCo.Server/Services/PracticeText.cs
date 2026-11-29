using PaCo.Shared.Exercises;

namespace PaCo.Server.Services;

/// <summary>Readable names of exercise topics and question kinds for the parents' statistics.</summary>
public static class PracticeText
{
    public static string Topic(string generatorId) =>
        ExerciseCatalog.Curricula.SelectMany(c => c.Topics).FirstOrDefault(t => t.GeneratorId == generatorId)?.Title ?? generatorId;

    public static string Skill(string skill) => skill switch
    {
        "wer" => Ui.T("Wer?"),
        "wo" => Ui.T("Wo?"),
        "was" => Ui.T("Was?"),
        "wann" => Ui.T("Wann?"),
        "alter" or "zahl" => Ui.T("Zahlen im Text"),
        "farbe" or "farbe2" => Ui.T("Farben"),
        "name" or "nebendetail" => Ui.T("Nebensachen und Namen"),
        "zuordnung" or "vergleich" => Ui.T("Wer hat was?"),
        "wo-genau" => Ui.T("Wo genau?"),
        "warum" => Ui.T("Warum?"),
        "reihenfolge" => Ui.T("Reihenfolge"),
        "rechnen" or "unterschied" => Ui.T("Rechnen mit dem Text"),
        "nicht" => Ui.T("Was nicht?"),
        "richtig-falsch" or "richtig-falsch-genau" => Ui.T("Richtig oder falsch"),
        _ => skill,
    };
}

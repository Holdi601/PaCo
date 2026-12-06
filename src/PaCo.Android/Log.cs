namespace PaCo.Android;

/// <summary>Logcat (tag "PaCo"); the last lines are kept for the parents' diagnostics request.</summary>
internal static class Log
{
    private const string Tag = "PaCo";
    private static readonly Queue<string> Tail = new();

    public static void Info(string m) { global::Android.Util.Log.Info(Tag, m); Keep("I", m); }

    public static void Warn(string m) { global::Android.Util.Log.Warn(Tag, m); Keep("W", m); }

    public static void Error(string m, Exception? ex = null)
    {
        global::Android.Util.Log.Error(Tag, ex is null ? m : $"{m}: {ex}");
        Keep("E", ex is null ? m : $"{m}: {ex.GetType().Name}: {ex.Message}");
    }

    public static string Recent()
    {
        lock (Tail) return string.Join("\n", Tail);
    }

    private static void Keep(string level, string m)
    {
        lock (Tail)
        {
            Tail.Enqueue($"{DateTime.UtcNow:HH:mm:ss} {level} {m}");
            while (Tail.Count > 300) Tail.Dequeue();
        }
    }
}

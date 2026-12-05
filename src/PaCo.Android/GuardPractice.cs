using Android.OS;
using PaCo.Shared;
using PaCo.Shared.Exercises;
using PaCo.Shared.I18n;

namespace PaCo.Android;

/// <summary>Exercises on the phone's lock screen that earn extra minutes – the same rules and texts as on the PC.</summary>
internal sealed partial class Guard
{
    private string? _practiceTopic;
    private int _practiceLevel;
    private Exercise? _practiceExercise;
    private string? _practiceBankId;
    private long _practiceStart;
    private long _practiceRetryAt;

    /// <summary>
    /// Text for the "Übung" button, or null: exercises only when the day's time is used up (not when the parents locked
    /// the phone, a task is open or outside the allowed hours – extra minutes would not help there) and blocks are left.
    /// </summary>
    public string? PracticeLabel(ChildPolicy child, Evaluation? eval)
    {
        var s = child.Practice;
        if (eval is not { } ev || !s.Enabled || child.Paused || child.LockedByParent
            || ev.Reason is not (BlockReason.LimitReached or BlockReason.PracticeFirst)) return null;
        if (Practice.UsableTopics(child).Count == 0) return null;
        int done;
        lock (Gate) done = Practice.BlocksToday(State.UsageFor(child.ChildId, ev.Day));
        var left = s.BlocksPerDay - done;
        return left <= 0 ? null : L.In(child.Language, "Löse eine Übung und bekomme {0} Minuten dazu. Heute noch {1}.", s.MinutesPerBlock, left);
    }

    /// <summary>"Übung" tapped: a NEW exercise (generated, or translated from the bank) without its answers – or why not.</summary>
    public (Exercise? Exercise, string? Message) StartPractice()
    {
        var child = Child;
        if (child is null || Policy is null) return (null, null);
        var lang = child.Language;
        if (PracticeLabel(child, LastEvaluation) is null) return (null, L.In(lang, "Für heute gibt es keine Übungen mehr."));
        var wait = _practiceRetryAt - SystemClock.ElapsedRealtime();
        if (wait > 0) return (null, L.In(lang, "Bitte warte noch {0} Sekunden, dann kannst du es nochmal versuchen.", (int)Math.Ceiling(wait / 1000.0)));
        var s = child.Practice;
        var topics = Practice.UsableTopics(child);
        var topic = topics[Random.Shared.Next(topics.Count)];
        int level;
        lock (Gate) level = s.Adaptive ? State.PracticeLevels.GetValueOrDefault($"{child.ChildId:N}|{topic}", s.Level) : s.Level;
        Exercise exercise;
        string? bankId = null;
        if (ExerciseCatalog.GeneratesIn(topic, lang))
            exercise = ExerciseCatalog.Generate(topic, level, Random.Shared.Next());
        else
        {
            // Language without own generators: a translated exercise from the bank the server sent with the rules.
            BankExercise? item;
            lock (Gate) item = Practice.PickFromBank(child, topic, level, State.PracticeBankUsed, Random.Shared);
            if (item is null) return (null, L.In(lang, "Gerade sind keine Übungen da. Bitte später nochmal versuchen."));
            (exercise, bankId) = (item.Exercise, item.Id);
        }
        lock (Gate)
        {
            (_practiceTopic, _practiceLevel, _practiceExercise, _practiceBankId) = (topic, exercise.Level, exercise, bankId);
            _practiceStart = SystemClock.ElapsedRealtime();
        }
        Log.Info($"Übung {topic}, Stufe {exercise.Level}{(bankId is null ? "" : $" ({bankId})")}");
        return (Practice.WithoutAnswers(exercise), null);
    }

    /// <summary>Checks the answers; a passed block earns the minutes (booked like a code, as on the PC).</summary>
    public (bool Passed, string Text) CheckPractice(string[] answers)
    {
        var child = Child;
        if (child is null || Policy is null) return (false, "");
        Exercise? exercise;
        string? topic, bankId;
        int level;
        long start;
        lock (Gate)
        {
            (exercise, topic, bankId, level, start) = (_practiceExercise, _practiceTopic, _practiceBankId, _practiceLevel, _practiceStart);
            (_practiceExercise, _practiceTopic, _practiceBankId) = (null, null, null); // one answer per block
        }
        if (exercise is null || topic is null) return (false, "");
        var lang = child.Language;
        var s = child.Practice;
        var (correct, skills) = Practice.Check(exercise, answers);
        var total = exercise.Questions.Count;
        var passed = Practice.Passed(s, correct, total);
        var seconds = (int)Math.Min(3600, (SystemClock.ElapsedRealtime() - start) / 1000);
        string text;
        lock (Gate)
        {
            var now = Now();
            var day = FamilyClock.Day(now, FamilyClock.Resolve(Policy.TimeZoneId));
            var usage = State.UsageFor(child.ChildId, day);
            var minutes = passed && Practice.BlocksToday(usage) < s.BlocksPerDay ? s.MinutesPerBlock : 0;
            if (minutes > 0)
                usage.Codes.Add(new RedeemedCode { Nonce = Practice.RewardNonceBase + usage.Codes.Count, Minutes = minutes, RedeemedUtc = now });
            var next = Levels.Next(level, correct, total);
            if (s.Adaptive) State.PracticeLevels[$"{child.ChildId:N}|{topic}"] = next;
            State.PendingPractice.Add(new PracticeResult
            {
                ChildId = child.ChildId, TimeUtc = now, TopicId = topic, Level = level, Correct = correct, Total = total,
                Seconds = seconds, Minutes = minutes, Skills = skills, BankId = bankId,
            });
            if (bankId is not null)
            {
                State.PracticeBankUsed.Add(bankId);
                if (State.PracticeBankUsed.Count > 1000) State.PracticeBankUsed.RemoveRange(0, State.PracticeBankUsed.Count - 1000);
            }
            if (State.PendingPractice.Count > 200) State.PendingPractice.RemoveRange(0, State.PendingPractice.Count - 200);
            State.AddEvent(minutes > 0 ? DeviceEventKind.Unlocked : DeviceEventKind.Info, minutes > 0
                ? LocText.Of("Übung gelöst ({0} von {1} richtig) – {2} Minuten dazu", correct, total, minutes)
                : LocText.Of("Übung nicht geschafft ({0} von {1} richtig)", correct, total), child.ChildId);
            var stars = new string('★', correct) + new string('☆', total - correct);
            var levelUp = s.Adaptive && next > level ? " " + L.In(lang, "Neue Stufe: {0}!", next) : "";
            var streak = 0;
            if (passed)
            {
                if (!State.PracticeStreaks.TryGetValue(child.ChildId, out var st)) State.PracticeStreaks[child.ChildId] = st = new PracticeStreak();
                streak = st.Passed(day);
            }
            var streakText = streak >= 2 ? "  🔥 " + L.In(lang, "{0} Tage in Folge geübt!", streak) : "";
            text = minutes > 0
                ? stars + "  " + L.In(lang, "Super! {0} von {1} richtig – du bekommst {2} Minuten dazu.", correct, total, minutes) + levelUp + streakText
                : passed ? stars + "  " + L.In(lang, "Super! {0} von {1} richtig.", correct, total) + levelUp + streakText
                : L.In(lang, "{0} von {1} richtig – das reicht leider noch nicht. In 2 Minuten kannst du eine neue Übung versuchen.", correct, total);
            if (minutes == 0) _practiceRetryAt = SystemClock.ElapsedRealtime() + (long)Practice.RetryWait.TotalMilliseconds;
            _dirty = true;
        }
        SaveIfNeeded(force: true);
        Log.Info($"Übung {topic} Stufe {level}: {correct}/{total}");
        GuardService.SyncSoon();
        return (passed, text);
    }
}

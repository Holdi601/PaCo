using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaCo.Server.Data;
using PaCo.Server.Services;
using PaCo.Shared;

namespace PaCo.Server.Pages.Children;

public sealed class StatsModel(PaCoDb db, ParentActions actions) : PageModel
{
    public Child Child { get; private set; } = null!;

    public DateOnly Day { get; private set; }

    public DateOnly Today { get; private set; }

    public TimeZoneInfo Tz { get; private set; } = TimeZoneInfo.Utc;

    public IReadOnlyList<(DateOnly Day, long Seconds, long? LimitSeconds)> Last14 { get; private set; } = [];

    public IReadOnlyList<AppTime> Apps { get; private set; } = [];

    public IReadOnlyList<(string Host, long Seconds)> Sites { get; private set; } = [];

    public long DayTotal { get; private set; }

    /// <summary>Group usage on the selected day (all PCs): group, seconds.</summary>
    public IReadOnlyList<(TimeGroup Group, long Seconds)> GroupUsage { get; private set; } = [];

    public long DayBonus { get; private set; }

    public long WeekAverage { get; private set; }

    public IReadOnlyList<DeviceEventEntity> Events { get; private set; } = [];

    /// <summary>Report (14 days): attempts to open blocked sites/programs or get around PaCo, AI chatbots – same text counted once.</summary>
    public IReadOnlyList<ReportLine> Report { get; private set; } = [];

    public sealed record ReportLine(DeviceEventKind Kind, string Text, int Count, DateTimeOffset Last);

    /// <summary>Exercise blocks of the last 14 days.</summary>
    public IReadOnlyList<PracticeResultEntity> Practice { get; private set; } = [];

    /// <summary>Share of right answers per kind of question (what is hard), last 14 days.</summary>
    public IReadOnlyList<(string Skill, int Right, int Total)> PracticeSkills { get; private set; } = [];

    public IReadOnlyDictionary<Guid, string> DeviceNames { get; private set; } = new Dictionary<Guid, string>();

    public async Task<IActionResult> OnGetAsync(Guid id, DateOnly? day)
    {
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == id);
        if (child is null) return NotFound();
        Child = child;
        Blocked = new HashSet<string>(child.GetBlockedApps().Concat(child.BlockedToolProcesses()).Concat(child.BlockStore ? [Child.StoreApp] : []), StringComparer.OrdinalIgnoreCase);
        var (tz, today, _) = await actions.FamilyNowAsync();
        Tz = tz;
        Today = today;
        Day = day is { } d && d <= today && d > today.AddDays(-90) ? d : today;

        var from = today.AddDays(-13);
        var rows = await db.UsageDays.Where(u => u.ChildId == id && u.Day >= from).ToListAsync();
        var rules = child.GetDays();
        Last14 = Enumerable.Range(0, 14).Select(i => today.AddDays(-i)).Select(dd =>
                (dd, rows.Where(r => r.Day == dd).Sum(r => r.TotalSeconds), rules[(int)dd.DayOfWeek].LimitMinutes is { } m ? m * 60L : (long?)null))
            .ToList();
        WeekAverage = (long)Last14.Take(7).Average(x => x.Seconds);

        var dayRows = Day >= from ? rows.Where(r => r.Day == Day).ToList() : await db.UsageDays.Where(u => u.ChildId == id && u.Day == Day).ToListAsync();
        var agg = PolicyBuilder.Aggregate(dayRows);
        var perGroup = dayRows.SelectMany(r => r.GetGroups()).GroupBy(kv => kv.Key).ToDictionary(g => g.Key, g => g.Sum(kv => kv.Value));
        GroupUsage = child.GetTimeGroups().Select(g => (g, perGroup.GetValueOrDefault(g.Id))).ToList();
        DayTotal = agg.TotalSeconds;
        DayBonus = agg.TotalSeconds - agg.RegularSeconds;
        Sites = agg.Sites.Where(kv => kv.Value >= 30).OrderByDescending(kv => kv.Value).Take(50).Select(kv => (kv.Key, kv.Value)).ToList();
        Apps = agg.Apps.OrderByDescending(a => a.Value.Seconds)
            .Select(a => new AppTime(a.Key, string.IsNullOrWhiteSpace(a.Value.DisplayName) ? a.Key : a.Value.DisplayName, a.Value.Seconds)).ToList();

        var since = DateTimeOffset.UtcNow.AddDays(-14);
        Events = await db.DeviceEvents.Where(e => e.ChildId == id && e.TimeUtc > since).OrderByDescending(e => e.TimeUtc).Take(50).ToListAsync();
        var reportKinds = Format.Report;
        Report = (await db.DeviceEvents.Where(e => e.ChildId == id && e.TimeUtc > since && reportKinds.Contains(e.Kind))
                .OrderByDescending(e => e.TimeUtc).Take(3000).ToListAsync())
            .GroupBy(e => (e.Kind, Text: e.Text()))
            .Select(g => new ReportLine(g.Key.Kind, g.Key.Text, g.Count(), g.Max(e => e.TimeUtc)))
            .OrderBy(r => Array.IndexOf(reportKinds, r.Kind)).ThenByDescending(r => r.Count).Take(100).ToList();
        DeviceNames = await db.Devices.ToDictionaryAsync(d => d.Id, d => d.Name);
        Practice = await db.PracticeResults.Where(p => p.ChildId == id && p.TimeUtc > since).OrderByDescending(p => p.TimeUtc).Take(30).ToListAsync();
        PracticeSkills = Practice.SelectMany(p => PaCoJson.Deserialize<PaCo.Shared.Exercises.SkillResult[]>(p.SkillsJson))
            .GroupBy(k => k.Skill).Select(g => (g.Key, g.Count(k => k.Correct), g.Count()))
            .OrderBy(x => (double)x.Item2 / x.Item3).ToList();
        return Page();
    }

    public static string EventText(DeviceEventKind k) => Format.Event(k);

    /// <summary>Programs currently blocked for this child (own list, other browsers, Windows tools, Store).</summary>
    public HashSet<string> Blocked { get; private set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Windows tools, Store and other browsers are switched on the rules page, not per program.</summary>
    public static bool IsManagedOnRulesPage(string process) =>
        EditModel.OtherBrowsers.Contains(process, StringComparer.OrdinalIgnoreCase) || Child.SystemTools.Contains(process, StringComparer.OrdinalIgnoreCase)
        || process.Equals(Child.StoreApp, StringComparison.OrdinalIgnoreCase);

    /// <summary>Block or allow one program with a single tap (picked up by the PC within 30 seconds).</summary>
    public async Task<IActionResult> OnPostToggleAppAsync(Guid id, string app, DateOnly? day)
    {
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == id);
        if (child is null) return NotFound();
        var process = EditModel.NormalizeApp(app ?? "");
        if (process.Length == 0 || IsManagedOnRulesPage(process)) return RedirectToPage(new { id, day });
        var apps = child.GetBlockedApps().ToList();
        var name = process;
        if (apps.RemoveAll(a => a.Equals(process, StringComparison.OrdinalIgnoreCase)) > 0)
        {
            TempData["Message"] = Ui.F("„{0}“ ist wieder erlaubt.", name);
        }
        else
        {
            apps.Add(process);
            TempData["Message"] = Ui.F("„{0}“ ist jetzt gesperrt.", name);
        }
        child.SetBlockedApps(apps.Distinct(StringComparer.OrdinalIgnoreCase).Take(200));
        await db.SaveChangesAsync();
        return RedirectToPage(new { id, day });
    }
}

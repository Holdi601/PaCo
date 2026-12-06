using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaCo.Server.Data;
using PaCo.Server.Services;
using PaCo.Shared;

namespace PaCo.Server.Pages;

public sealed record Warning(string Level, string Text, string? Link = null, string? LinkText = null);

public sealed class DashboardModel(ParentActions actions, PaCoDb db, TimeProvider clock) : PageModel
{
    public IReadOnlyList<ChildStatus> Children { get; private set; } = [];

    public IReadOnlyList<Warning> Warnings { get; private set; } = [];

    public string FamilyName { get; private set; } = "";

    public DateTimeOffset Now { get; private set; }

    public IReadOnlyDictionary<Guid, int> UnreadAlerts { get; private set; } = new Dictionary<Guid, int>();

    /// <summary>At least one PC is connected (drives the first-run guide).</summary>
    public bool HasDevices { get; private set; }

    /// <summary>Unlock code just generated (shown once).</summary>
    [TempData]
    public string? NewCode { get; set; }

    [TempData]
    public string? NewCodeInfo { get; set; }

    public async Task OnGetAsync()
    {
        Now = clock.GetUtcNow();
        FamilyName = (await actions.GetFamilyAsync()).Name;
        Children = await actions.StatusAsync();
        Warnings = await WarningsAsync();
        HasDevices = await db.Devices.AnyAsync(d => !d.Revoked);
        UnreadAlerts = (await db.Alerts.Where(a => a.ReadUtc == null).Select(a => a.ChildId).ToListAsync())
            .GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
    }

    public async Task<IActionResult> OnPostGrantAsync(Guid child, int minutes)
    {
        await actions.GrantAsync(child, minutes, User);
        var name = (await actions.FindChildAsync(child))?.Name;
        TempData["Message"] = minutes == 0
            ? Ui.F("{0} hat heute keine Zeitgrenze. Geräte mit Internet bekommen das in wenigen Sekunden.", name)
            : Ui.F("{0} hat {1} Minuten mehr bekommen. Geräte mit Internet bekommen das in wenigen Sekunden.", name, minutes);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRevokeGrantsAsync(Guid child)
    {
        await actions.RevokeTodayGrantsAsync(child);
        var name = (await actions.FindChildAsync(child))?.Name;
        TempData["Message"] = Ui.F("Zusatzzeit für {0} heute zurückgenommen.", name);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostLockAsync(Guid child, bool locked)
    {
        await actions.SetLockedAsync(child, locked);
        var name = (await actions.FindChildAsync(child))?.Name;
        TempData["Message"] = locked
            ? Ui.F("{0} ist jetzt gesperrt. Geräte mit Internet sperren sich in wenigen Sekunden.", name)
            : Ui.F("Sperre für {0} aufgehoben.", name);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostLockAllAsync(bool locked)
    {
        foreach (var c in await db.Children.ToListAsync()) c.LockedByParent = locked;
        await db.SaveChangesAsync();
        TempData["Message"] = locked ? Ui.T("Alle Kinder sind jetzt gesperrt.") : Ui.T("Alle Sperren aufgehoben.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostScreenshotAsync(Guid child)
    {
        var c = await actions.FindChildAsync(child);
        if (c is null) return NotFound();
        var shot = new ScreenshotEntity
        {
            FamilyId = actions.FamilyId, ChildId = c.Id, RequestedBy = ParentActions.UserId(User),
            RequestedUtc = clock.GetUtcNow(), Status = ScreenshotStatus.Pending,
        };
        db.Screenshots.Add(shot);
        await db.SaveChangesAsync();
        return RedirectToPage("/Children/Screenshot", new { id = shot.Id });
    }

    public async Task<IActionResult> OnPostCodeAsync(Guid child, int minutes, string? topic)
    {
        var c = await actions.FindChildAsync(child);
        if (c is null) return NotFound();
        if (!string.IsNullOrEmpty(topic))
        {
            // A topic code: opens one blocked topic (e.g. after a task is done) – time stays as it is.
            if (WebTopics.Find(topic) is not { } t) return BadRequest();
            try
            {
                NewCode = await actions.CreateTopicCodeAsync(child, topic, minutes, User);
                NewCodeInfo = minutes == 0
                    ? Ui.F("Code für {0}: „{1}“ ist heute für den Rest des Tages offen", c.Name, Ui.S(t.Name))
                    : Ui.F("Code für {0}: „{1}“ ist {2} Minuten lang offen", c.Name, Ui.S(t.Name), minutes);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToPage();
        }
        NewCode = await actions.CreateUnlockCodeAsync(child, minutes, User);
        NewCodeInfo = Ui.F("Freischaltcode für {0}: {1}", c.Name, Format.Grant(minutes));
        return RedirectToPage();
    }

    /// <summary>Task with code: the child's devices stay locked until the code is typed in. Opens the page to print the code.</summary>
    public async Task<IActionResult> OnPostTaskAsync(Guid child, string? title, bool alarm)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 80)
        {
            TempData["Error"] = Ui.T("Bitte die Aufgabe kurz beschreiben (höchstens 80 Zeichen).");
            return RedirectToPage();
        }
        if (await actions.FindChildAsync(child) is null) return NotFound();
        await actions.CreateTaskAsync(child, title, alarm);
        return RedirectToPage("/Children/Task", new { id = child });
    }

    public async Task<IActionResult> OnPostEndTaskAsync(Guid child)
    {
        var c = await actions.FindChildAsync(child);
        if (c is null) return NotFound();
        await actions.EndTaskAsync(child);
        TempData["Message"] = Ui.F("Aufgabe für {0} beendet – die Geräte sind wieder frei.", c.Name);
        return RedirectToPage();
    }

    private async Task<IReadOnlyList<Warning>> WarningsAsync()
    {
        var list = new List<Warning>();
        var devices = await db.Devices.Where(d => !d.Revoked).ToListAsync();
        var adminKids = await db.DeviceAccounts.Include(a => a.Child).Include(a => a.Device)
            .Where(a => a.ChildId != null && a.IsAdmin).ToListAsync();
        foreach (var a in adminKids)
            list.Add(new Warning("danger",
                Ui.F("Das Windows-Konto „{0}“ ({1}) auf {2} hat Administratorrechte – damit darf es alles am PC ändern, auch PaCo abschalten. Bitte in ein normales Konto ändern: Windows-Einstellungen → Konten → Andere Benutzer → beim Konto „Kontotyp ändern“ → „Standardbenutzer“.",
                    a.UserName, a.Child?.Name, a.Device?.Name),
                "/Devices/Index"));
        foreach (var d in devices.Where(d => d.LastSeenUtc is { } s && Now - s > TimeSpan.FromDays(2)))
            list.Add(new Warning("warning", Ui.F("{0} hat sich {1} zuletzt gemeldet. Ist der PC aus, ist alles ok – sonst bitte prüfen.", d.Name, Format.Ago(d.LastSeenUtc, Now)), "/Devices/Index"));
        foreach (var d in devices)
            foreach (var x in d.GetSecurity().Where(x => x.Severity == SecuritySeverity.Critical && !x.Code.StartsWith("child-admin")))
                list.Add(new Warning("danger", $"{d.Name}: {Ui.Render(x.Template, x.Args, x.Text)}", "/Devices/Index"));
        foreach (var d in devices.Where(d => Math.Abs(d.ClockSkewSeconds) > 600))
            list.Add(new Warning("warning", Ui.F("Die Uhr von {0} geht {1} Minuten falsch.", d.Name, Math.Abs(d.ClockSkewSeconds) / 60)));

        var since = Now.AddDays(-3);
        var serious = new[]
        {
            DeviceEventKind.ClockTampering, DeviceEventKind.PolicyRejected, DeviceEventKind.AgentFailure, DeviceEventKind.Uninstalled,
            DeviceEventKind.SafeMode, DeviceEventKind.OfflineUsage, DeviceEventKind.AgentCrashed, DeviceEventKind.AlertsOff,
        };
        var events = await db.DeviceEvents.Where(e => e.TimeUtc > since && serious.Contains(e.Kind)).OrderByDescending(e => e.TimeUtc).Take(5).ToListAsync();
        foreach (var e in events)
            list.Add(e.Kind == DeviceEventKind.AlertsOff
                // Phone: the parents have to switch the access on again by hand – link straight to the steps.
                ? new Warning("warning", $"{Format.Ago(e.TimeUtc, Now)}: {e.Text()}", "/Devices/Index?help=phone#phone-help", Ui.T("So schaltest du es wieder ein"))
                : new Warning("warning", $"{Format.Ago(e.TimeUtc, Now)}: {e.Text()}", "/Devices/Index"));

        // Report: attempts to open blocked sites/programs (and AI chatbots, if the parents want to know) per child.
        var attempts = await db.DeviceEvents
            .Where(e => e.TimeUtc > since && e.ChildId != null && (e.Kind == DeviceEventKind.SiteBlocked || e.Kind == DeviceEventKind.AiChatbot
                || (e.Kind == DeviceEventKind.AppBlocked && e.Template == "Gesperrtes Programm beendet: {0}")))
            .GroupBy(e => new { e.ChildId, e.Kind }).Select(g => new { g.Key.ChildId, g.Key.Kind, Count = g.Count() }).ToListAsync();
        if (attempts.Count > 0)
        {
            var names = await db.Children.ToDictionaryAsync(c => c.Id, c => c.Name);
            foreach (var g in attempts.GroupBy(a => a.ChildId!.Value).Where(g => names.ContainsKey(g.Key)))
            {
                var blocked = g.Where(a => a.Kind != DeviceEventKind.AiChatbot).Sum(a => a.Count);
                var ai = g.Where(a => a.Kind == DeviceEventKind.AiChatbot).Sum(a => a.Count);
                var text = blocked > 0 && ai > 0
                    ? Ui.F("{0}: {1}× Gesperrtes aufgerufen und {2}× KI-Chatbots benutzt in den letzten 3 Tagen – siehe Bericht.", names[g.Key], blocked, ai)
                    : blocked > 0
                        ? Ui.F("{0}: {1}× Gesperrtes aufgerufen in den letzten 3 Tagen – siehe Bericht.", names[g.Key], blocked)
                        : Ui.F("{0}: {1}× KI-Chatbots benutzt in den letzten 3 Tagen – siehe Bericht.", names[g.Key], ai);
                list.Add(new Warning("info", text, $"/Children/Stats/{g.Key}#report"));
            }
        }
        return list;
    }
}

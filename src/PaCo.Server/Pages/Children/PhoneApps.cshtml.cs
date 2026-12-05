using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaCo.Server.Data;
using PaCo.Server.Services;

namespace PaCo.Server.Pages.Children;

/// <summary>
/// The apps on the child's phone: new ones wait (paused on the phone) until a parent allows them; allowed apps can
/// be blocked again. Changes reach the phone with its next sync (within a minute).
/// </summary>
public sealed class PhoneAppsModel(PaCoDb db, ParentActions actions) : PageModel
{
    public Child Child { get; private set; } = null!;

    public IReadOnlyList<(string Package, PhoneAppDecision App)> Pending { get; private set; } = [];

    public IReadOnlyList<(string Package, PhoneAppDecision App)> Allowed { get; private set; } = [];

    public IReadOnlyList<(string Package, PhoneAppDecision App)> Blocked { get; private set; } = [];

    public bool HasPhone { get; private set; }

    public TimeZoneInfo Tz { get; private set; } = TimeZoneInfo.Utc;

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == id);
        if (child is null) return NotFound();
        Child = child;
        (Tz, _, _) = await actions.FamilyNowAsync();
        var apps = child.GetPhoneApps();
        HasPhone = apps is not null;
        var list = (apps ?? []).Select(a => (a.Key, a.Value)).OrderBy(a => a.Value.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        Pending = list.Where(a => a.Value.State == PhoneAppState.Pending).OrderByDescending(a => a.Value.SeenUtc).ToList();
        Allowed = list.Where(a => a.Value.State == PhoneAppState.Allowed).ToList();
        Blocked = list.Where(a => a.Value.State == PhoneAppState.Blocked).ToList();
        return Page();
    }

    public async Task<IActionResult> OnPostSetAsync(Guid id, string package, PhoneAppState state)
    {
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == id);
        if (child is null) return NotFound();
        var apps = child.GetPhoneApps();
        if (apps is null || !apps.TryGetValue(package ?? "", out var app) || state == PhoneAppState.Pending) return RedirectToPage(new { id });
        apps[package!] = app with { State = state, DecidedUtc = DateTimeOffset.UtcNow };
        child.SetPhoneApps(apps);
        await db.SaveChangesAsync();
        TempData["Message"] = state == PhoneAppState.Allowed
            ? Ui.F("{0} ist erlaubt – das gilt gleich auch auf dem Handy.", app.Name)
            : Ui.F("{0} ist gesperrt – das gilt gleich auch auf dem Handy.", app.Name);
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAllowAllAsync(Guid id)
    {
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == id);
        if (child is null) return NotFound();
        var apps = child.GetPhoneApps();
        if (apps is null) return RedirectToPage(new { id });
        var now = DateTimeOffset.UtcNow;
        foreach (var (p, a) in apps.Where(a => a.Value.State == PhoneAppState.Pending).ToList())
            apps[p] = a with { State = PhoneAppState.Allowed, DecidedUtc = now };
        child.SetPhoneApps(apps);
        await db.SaveChangesAsync();
        TempData["Message"] = Ui.T("Alle neuen Apps sind erlaubt.");
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAutoAllowAsync(Guid id, bool autoAllow)
    {
        var child = await db.Children.FirstOrDefaultAsync(c => c.Id == id);
        if (child is null) return NotFound();
        child.PhoneAppsAutoAllow = autoAllow;
        await db.SaveChangesAsync();
        TempData["Message"] = Ui.T("Gespeichert.");
        return RedirectToPage(new { id });
    }
}

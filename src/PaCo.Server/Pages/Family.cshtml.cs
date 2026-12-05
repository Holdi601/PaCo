using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PaCo.Server.Data;
using PaCo.Server.Services;

namespace PaCo.Server.Pages;

/// <summary>Parents see the other parents of their family and can invite / remove co-parents (own family only).</summary>
[EnableRateLimiting(AccountRateLimit.Name)]
public sealed class FamilyModel(PaCoDb db, UserManager<ParentUser> users, AccountAdmin admin, IFamilyContext family, IOptions<ServerOptions> options,
    TimeProvider clock, ILogger<FamilyModel> log) : PageModel
{
    public IReadOnlyList<ParentUser> Parents { get; private set; } = [];

    public Guid MyId { get; private set; }

    public DateTimeOffset Now { get; private set; }

    [TempData]
    public string? InviteLink { get; set; }

    [TempData]
    public string? InviteFor { get; set; }

    [BindProperty, Required(ErrorMessage = "Bitte Namen eingeben."), StringLength(100)]
    public string InviteName { get; set; } = "";

    [BindProperty, Required(ErrorMessage = "Bitte E-Mail eingeben."), EmailAddress(ErrorMessage = "Ungültige E-Mail-Adresse.")]
    public string InviteEmail { get; set; } = "";

    /// <summary>How long the children's data is kept (Datenschutz section).</summary>
    public DataRetention Retention { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Now = clock.GetUtcNow();
        MyId = ParentActions.UserId(User);
        var fid = family.FamilyId!.Value;
        Parents = await users.Users.Where(u => u.FamilyId == fid).OrderBy(u => u.DisplayName).ToListAsync();
        Retention = (await db.Families.SingleAsync(f => f.Id == fid)).GetRetention();
    }

    /// <summary>
    /// Saves how long each kind of data is kept – any number of days, or "für immer" (until the parents delete it).
    /// Shorter times take effect within 10 minutes: older data is then deleted for good. Every parent of the family
    /// may change it (they all see the same data anyway).
    /// </summary>
    public async Task<IActionResult> OnPostRetentionAsync(int? locationDays, bool locationForever, int? screenshotDays, bool screenshotForever,
        int? alertDays, bool alertForever, int? logDays, bool logForever, int? statsDays, bool statsForever)
    {
        var fid = family.FamilyId!.Value;
        var fam = await db.Families.SingleAsync(f => f.Id == fid);
        var old = fam.GetRetention();
        // An empty field keeps the previous time (unless "für immer" is ticked).
        static int? Pick(bool forever, int? days, int? previous) => forever ? null : days ?? previous;
        fam.SetRetention(new DataRetention
        {
            LocationDays = Pick(locationForever, locationDays, old.LocationDays),
            ScreenshotDays = Pick(screenshotForever, screenshotDays, old.ScreenshotDays),
            AlertDays = Pick(alertForever, alertDays, old.AlertDays),
            LogDays = Pick(logForever, logDays, old.LogDays),
            StatsDays = Pick(statsForever, statsDays, old.StatsDays),
        });
        await db.SaveChangesAsync();
        log.LogInformation("Elternteil {User} ändert Aufbewahrungsfristen der Familie {Family}: {Retention}", ParentActions.UserId(User), fid, fam.RetentionJson);
        TempData["Message"] = Ui.T("Gespeichert. Ältere Daten werden innerhalb von 10 Minuten endgültig gelöscht.");
        return RedirectToPage(null, null, "retention");
    }

    public async Task<IActionResult> OnPostInviteAsync()
    {
        if (await users.FindByEmailAsync(InviteEmail.Trim()) is not null)
            ModelState.AddModelError(nameof(InviteEmail), Ui.T("Mit dieser E-Mail-Adresse ist keine Einladung möglich. Bitte eine andere Adresse verwenden."));
        if (!ModelState.IsValid)
        {
            await OnGetAsync();
            return Page();
        }
        var (user, link) = await admin.InviteParentAsync(InviteEmail, InviteName, family.FamilyId!.Value, BaseUrl());
        log.LogInformation("Elternteil {Inviter} lädt Konto {User} in Familie {Family} ein", ParentActions.UserId(User), user.Id, family.FamilyId);
        InviteLink = link;
        InviteFor = $"{user.DisplayName} ({user.Email})";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostNewLinkAsync(Guid userId)
    {
        var u = await OtherParentAsync(userId);
        if (u is null || !u.InvitePending) return NotFound();
        InviteLink = await admin.InviteLinkAsync(u, BaseUrl());
        InviteFor = $"{u.DisplayName} ({u.Email})";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveAsync(Guid userId)
    {
        var u = await OtherParentAsync(userId);
        if (u is null) return NotFound();
        await users.DeleteAsync(u);
        await DbTicketStore.RemoveAllAsync(db, u.Id);
        log.LogWarning("Elternteil {Email} aus Familie {Family} entfernt durch {By}", u.Email, family.FamilyId, ParentActions.UserId(User));
        TempData["Message"] = Ui.F("{0} wurde aus der Familie entfernt.", u.DisplayName);
        return RedirectToPage();
    }

    /// <summary>Another parent of the same family – never yourself, never another family, never a super admin.</summary>
    private async Task<ParentUser?> OtherParentAsync(Guid id)
    {
        if (id == ParentActions.UserId(User)) return null;
        var u = await users.FindByIdAsync(id.ToString());
        if (u is null || u.FamilyId != family.FamilyId || await users.IsInRoleAsync(u, PaCoRoles.SuperAdmin)) return null;
        return u;
    }

    private string BaseUrl() =>
        !string.IsNullOrWhiteSpace(options.Value.PublicUrl) ? options.Value.PublicUrl.TrimEnd('/') : $"{Request.Scheme}://{Request.Host}";
}

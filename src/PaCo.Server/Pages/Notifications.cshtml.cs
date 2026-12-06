using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PaCo.Server.Api;
using PaCo.Server.Data;
using PaCo.Server.Services;
using QRCoder;

namespace PaCo.Server.Pages;

/// <summary>Explains and sets up push notifications via ntfy for the parents of a family.</summary>
public sealed class NotificationsModel(PaCoDb db, ParentActions actions, Notifier notifier, AppPush push, IOptions<ServerOptions> options, TimeProvider clock) : PageModel
{
    /// <summary>Phones with the PaCo parent app (paired or waiting for pairing).</summary>
    public IReadOnlyList<ParentApp> Apps { get; private set; } = [];

    /// <summary>Parent apps connected right now.</summary>
    public int AppsOnline { get; private set; }

    /// <summary>Just created pairing code (shown once) with its QR code.</summary>
    public string? AppCode { get; private set; }

    public string? AppQr { get; private set; }

    public string? AppLink { get; private set; }

    /// <summary>Server address to type into the app if scanning does not work.</summary>
    public string AppServer { get; private set; } = "";

    /// <summary>Download of the parent app (newest GitHub release) and a QR code for it, to scan from the PC screen.</summary>
    public const string AppDownload = "https://github.com/Holdi601/PaCo/releases/latest/download/PaCo-Eltern.apk";

    public string DownloadQr { get; private set; } = "";

    public bool Configured => notifier.Configured;

    public string ServerUrl { get; private set; } = "";

    public string Host { get; private set; } = "";

    public string Topic { get; private set; } = "";

    public string DeepLink { get; private set; } = "";

    public string QrDataUri { get; private set; } = "";

    /// <summary>Kinds of push messages the parents switched off (<see cref="PushKinds"/>).</summary>
    public IReadOnlySet<string> Off { get; private set; } = new HashSet<string>();

    public async Task OnGetAsync()
    {
        var fam = await actions.GetFamilyAsync();
        if (fam.NtfyTopic is null)
        {
            fam.NtfyTopic = Notifier.NewTopic();
            await db.SaveChangesAsync();
        }
        Topic = fam.NtfyTopic;
        Off = PushKinds.All.Where(k => !fam.Pushes(k.Id)).Select(k => k.Id).ToHashSet();
        await LoadAppsAsync(fam.NtfyTopic);
        ServerUrl = notifier.PublicUrl ?? "";
        Host = ServerUrl.Replace("https://", "").Replace("http://", "");
        DeepLink = $"ntfy://{Host}/{Topic}";
        QrDataUri = Qr(DeepLink);
    }

    private async Task LoadAppsAsync(string topic)
    {
        var now = clock.GetUtcNow();
        AppServer = (options.Value.PublicUrl ?? $"{Request.Scheme}://{Request.Host}").TrimEnd('/');
        DownloadQr = Qr(AppDownload);
        Apps = (await db.ParentApps.Where(a => !a.Revoked).ToListAsync())
            .Where(a => a.TokenHash is not null || a.PairExpiresUtc > now).OrderByDescending(a => a.CreatedUtc).ToList();
        AppsOnline = push.Connected(topic);
        if (TempData["AppCode"] is string code)
        {
            AppCode = code;
            AppLink = ParentAppApi.PairLink(AppServer, code);
            AppQr = Qr(AppLink);
        }
    }

    private static string Qr(string text)
    {
        using var gen = new QRCodeGenerator();
        using var data = gen.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        return "data:image/png;base64," + Convert.ToBase64String(new PngByteQRCode(data).GetGraphic(8));
    }

    /// <summary>One-time code (15 minutes) to connect a phone with the PaCo parent app.</summary>
    public async Task<IActionResult> OnPostAppPairAsync(CancellationToken ct)
    {
        var code = Secrets.PairingCode();
        db.ParentApps.Add(new ParentApp
        {
            FamilyId = actions.FamilyId, UserId = ParentActions.UserId(User), Name = Ui.T("Handy (wird verbunden …)"),
            PairCodeHash = Secrets.Sha256Hex(Secrets.NormalizeCode(code)), PairExpiresUtc = clock.GetUtcNow() + ParentAppApi.CodeLifetime,
        });
        await db.SaveChangesAsync(ct);
        TempData["AppCode"] = code;
        return RedirectToPage(null, null, "app");
    }

    public async Task<IActionResult> OnPostAppRevokeAsync(Guid id, CancellationToken ct)
    {
        var app = await db.ParentApps.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (app is null) return NotFound();
        app.Revoked = true;
        await db.SaveChangesAsync(ct);
        TempData["Message"] = Ui.F("„{0}“ bekommt keine Alarme mehr.", app.Name);
        return RedirectToPage(null, null, "app");
    }

    /// <summary>Saves which kinds of messages the family wants (unticked boxes = switched off).</summary>
    public async Task<IActionResult> OnPostKindsAsync(string[]? on, CancellationToken ct)
    {
        var fam = await actions.GetFamilyAsync(ct);
        var wanted = (on ?? []).ToHashSet();
        fam.PushOff = PushKinds.Off(PushKinds.All.Select(k => k.Id).Where(id => !wanted.Contains(id)));
        await db.SaveChangesAsync(ct);
        TempData["Message"] = Ui.T("Gespeichert. Das gilt für alle Eltern-Handys eurer Familie.");
        return RedirectToPage(null, null, "kinds");
    }

    public async Task<IActionResult> OnPostTestAsync(CancellationToken ct)
    {
        var fam = await actions.GetFamilyAsync(ct);
        if (fam.NtfyTopic is null) return RedirectToPage();
        if (!notifier.Configured)
        {
            notifier.Enqueue(new PushMessage(fam.NtfyTopic, Ui.T("PaCo-Test ✅"), Ui.T("Wenn du das liest, kommen PaCo-Alarme auf diesem Handy an."), 3, null, "white_check_mark"));
            TempData["Message"] = Ui.T("Test an die PaCo-App gesendet.");
            return RedirectToPage();
        }
        var (ok, msg) = await notifier.SendNowAsync(new PushMessage(fam.NtfyTopic, Ui.T("PaCo-Test ✅"),
            Ui.T("Wenn du das liest, kommen PaCo-Alarme auf diesem Handy an."), 3, null, "white_check_mark"), ct);
        TempData[ok ? "Message" : "Error"] = msg;
        return RedirectToPage();
    }

    /// <summary>New secret topic (e.g. if the old one was shared by mistake). All parents must subscribe again.</summary>
    public async Task<IActionResult> OnPostRotateAsync(CancellationToken ct)
    {
        var fam = await actions.GetFamilyAsync(ct);
        fam.NtfyTopic = Notifier.NewTopic();
        await db.SaveChangesAsync(ct);
        TempData["Message"] = Ui.T("Neues Thema erzeugt. Bitte auf allen Eltern-Handys das alte Thema löschen und das neue abonnieren.");
        return RedirectToPage();
    }
}

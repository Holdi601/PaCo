using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PaCo.Server.Data;
using PaCo.Server.Services;
using PaCo.Shared;

namespace PaCo.Server.Api;

/// <summary>
/// API of the PaCo parent app (Android): pairing with a one-time code from the website, then one long-lived
/// server-sent-events connection that delivers the family's alarms. The app shows the website itself for everything
/// else, so this API stays small. Auth header: <c>Authorization: ParentApp {appId}:{token}</c>.
/// </summary>
public static class ParentAppApi
{
    public const string PairRoute = "/api/parent-app/pair";
    public const string EventsRoute = "/api/parent-app/events";
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(15);

    public sealed record PairRequest(string Code, string? Name);

    public sealed record PairResponse(Guid AppId, string Token, string FamilyName);

    public static void Map(WebApplication app)
    {
        app.MapPost(PairRoute, PairAsync).RequireRateLimiting(DeviceApi.RateLimitPair).DisableAntiforgery();
        app.MapGet(EventsRoute, EventsAsync).RequireRateLimiting(DeviceApi.RateLimitDevice);
    }

    /// <summary>Link in the QR code on the website; the app registers for the "paco" scheme.</summary>
    public static string PairLink(string serverUrl, string code) =>
        $"paco://pair?s={Uri.EscapeDataString(serverUrl.TrimEnd('/'))}&c={Uri.EscapeDataString(code)}";

    private static async Task<IResult> PairAsync(PairRequest req, PaCoDb db, TimeProvider clock, CancellationToken ct)
    {
        var code = Secrets.NormalizeCode(req.Code ?? "");
        if (code.Length != 8) return Results.BadRequest();
        var hash = Secrets.Sha256Hex(code);
        var now = clock.GetUtcNow();
        var app = await db.ParentApps.IgnoreQueryFilters()
            .SingleOrDefaultAsync(a => a.PairCodeHash == hash && !a.Revoked && a.TokenHash == null, ct);
        if (app is null || app.PairExpiresUtc < now) return Results.Unauthorized();

        var token = Secrets.DeviceToken();
        app.TokenHash = Secrets.Sha256Hex(token);
        app.PairCodeHash = null;
        app.PairExpiresUtc = null;
        app.LastSeenUtc = now;
        if (!string.IsNullOrWhiteSpace(req.Name)) app.Name = req.Name.Trim()[..Math.Min(80, req.Name.Trim().Length)];
        var family = await db.Families.SingleAsync(f => f.Id == app.FamilyId, ct);
        family.NtfyTopic ??= Notifier.NewTopic();
        await db.SaveChangesAsync(ct);
        return Results.Ok(new PairResponse(app.Id, token, family.Name));
    }

    public static async Task<ParentApp?> AuthenticateAsync(HttpContext http, PaCoDb db, CancellationToken ct)
    {
        var header = http.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("ParentApp ", StringComparison.Ordinal)) return null;
        var parts = header["ParentApp ".Length..].Split(':', 2);
        if (parts.Length != 2 || !Guid.TryParse(parts[0], out var id) || parts[1].Length is < 20 or > 100) return null;
        var app = await db.ParentApps.IgnoreQueryFilters().SingleOrDefaultAsync(a => a.Id == id, ct);
        var hash = Secrets.Sha256Hex(parts[1]);
        if (app?.TokenHash is null || app.Revoked)
        {
            Secrets.FixedTimeEqualsHex(hash, new string('0', 64)); // comparable time for unknown ids
            return null;
        }
        return Secrets.FixedTimeEqualsHex(hash, app.TokenHash) ? app : null;
    }

    /// <summary>
    /// Server-sent events: first what the app missed (header Last-Event-ID), then live messages; a comment line every
    /// 25 seconds keeps proxies and the phone's network from closing the connection.
    /// </summary>
    private static async Task EventsAsync(HttpContext http, PaCoDb db, AppPush push, TimeProvider clock, CancellationToken ct)
    {
        var app = await AuthenticateAsync(http, db, ct);
        if (app is null)
        {
            http.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }
        var family = await db.Families.SingleAsync(f => f.Id == app.FamilyId, ct);
        if (family.NtfyTopic is null)
        {
            family.NtfyTopic = Notifier.NewTopic();
        }
        app.LastSeenUtc = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        var topic = family.NtfyTopic;

        long? after = long.TryParse(http.Request.Headers["Last-Event-ID"].ToString(), out var last) ? last : null;
        http.Response.Headers.ContentType = "text/event-stream";
        http.Response.Headers.CacheControl = "no-cache";
        http.Response.Headers["X-Accel-Buffering"] = "no";
        using var sub = push.Subscribe(topic, after);

        async Task Send(AppMessage m)
        {
            var json = JsonSerializer.Serialize(m, PaCoJson.Options);
            await http.Response.WriteAsync($"id: {m.Id}\nevent: alarm\ndata: {json}\n\n", ct);
            await http.Response.Body.FlushAsync(ct);
        }

        await http.Response.WriteAsync(": connected\n\n", ct);
        await http.Response.Body.FlushAsync(ct);
        foreach (var m in sub.Missed) await Send(m);
        try
        {
            while (!ct.IsCancellationRequested)
            {
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(ct);
                wait.CancelAfter(TimeSpan.FromSeconds(25));
                try
                {
                    var m = await sub.Live.ReadAsync(wait.Token);
                    await Send(m);
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    await http.Response.WriteAsync(": ping\n\n", ct);
                    await http.Response.Body.FlushAsync(ct);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // app disconnected
        }
    }
}

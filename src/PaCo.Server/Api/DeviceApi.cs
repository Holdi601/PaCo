using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using PaCo.Server.Data;
using PaCo.Server.Services;
using PaCo.Shared;
using PaCo.Shared.I18n;

namespace PaCo.Server.Api;

/// <summary>
/// HTTP API used by the Windows client. Runs without a parent family context: every query filters by the
/// authenticated device's family explicitly (IgnoreQueryFilters + FamilyId == device.FamilyId).
/// </summary>
public static class DeviceApi
{
    public const string RateLimitPair = "pair";
    public const string RateLimitDevice = "device";

    private const int MaxEventsPerSync = 200;

    /// <summary>Events per device and 24 h – far above normal use (a few dozen), stops disk filling.</summary>
    private const int MaxEventsPerDay = 2000;
    private const int MaxAppsPerDay = 300;

    public static void Map(WebApplication app)
    {
        app.MapPost(ApiRoutes.Pair, PairAsync).RequireRateLimiting(RateLimitPair).DisableAntiforgery();
        app.MapPost(ApiRoutes.Assign, AssignAsync).RequireRateLimiting(RateLimitDevice).DisableAntiforgery();
        app.MapPost(ApiRoutes.Sync, SyncAsync).RequireRateLimiting(RateLimitDevice).DisableAntiforgery()
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(512 * 1024));
        app.MapGet(ApiRoutes.ClientDownload, DownloadClientAsync).RequireRateLimiting(RateLimitPair);
        app.MapPost(ApiRoutes.Diagnostics, UploadDiagnosticsAsync).RequireRateLimiting(RateLimitDevice).DisableAntiforgery()
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(MaxDiagnosticsBytes * 4));
        app.MapPost(ApiRoutes.Screenshot + "/{id:guid}", UploadScreenshotAsync).RequireRateLimiting(RateLimitDevice).DisableAntiforgery()
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(MaxScreenshotBytes));
        app.MapPost(ApiRoutes.Suspend, SuspendAsync).RequireRateLimiting(RateLimitDevice).DisableAntiforgery()
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(1024));
    }

    /// <summary>Exercise results for the statistics (idempotent by id, only the PC's own children, bounded).</summary>
    private static async Task StorePracticeAsync(PaCoDb db, Device device, IReadOnlyList<PaCo.Shared.Exercises.PracticeResult>? results, DateTimeOffset now, CancellationToken ct)
    {
        if (results is not { Count: > 0 }) return;
        var children = await db.DeviceAccounts.IgnoreQueryFilters().Where(a => a.DeviceId == device.Id && a.ChildId != null).Select(a => a.ChildId!.Value).ToListAsync(ct);
        var batch = results.Where(x => x is not null && children.Contains(x.ChildId)).DistinctBy(x => x.Id).Take(50).ToList();
        var ids = batch.Select(x => x.Id).ToList();
        var known = await db.PracticeResults.IgnoreQueryFilters().Where(x => ids.Contains(x.Id)).Select(x => x.Id).ToListAsync(ct);
        foreach (var x in batch.Where(x => !known.Contains(x.Id)))
        {
            var time = x.TimeUtc.ToUniversalTime();
            db.PracticeResults.Add(new PracticeResultEntity
            {
                Id = x.Id, FamilyId = device.FamilyId, ChildId = x.ChildId, DeviceId = device.Id,
                TimeUtc = time < now.AddDays(-14) || time > now.AddMinutes(5) ? now : time,
                TopicId = Trim(x.TopicId ?? "", 80), Level = Math.Clamp(x.Level, 1, 10), Total = Math.Clamp(x.Total, 0, 50),
                Correct = Math.Clamp(x.Correct, 0, 50), Seconds = Math.Clamp(x.Seconds, 0, 3600), Minutes = Math.Clamp(x.Minutes, 0, 240),
                BankId = string.IsNullOrWhiteSpace(x.BankId) ? null : Trim(x.BankId, 120),
                SkillsJson = PaCoJson.Serialize((x.Skills ?? []).Where(k => k is not null).Take(50).Select(k => new PaCo.Shared.Exercises.SkillResult(Trim(k.Skill ?? "", 40), k.Correct)).ToList()),
            });
        }
    }

    /// <summary>"Going to sleep": until the next sync, the PC's presence in the network is no reason for an alarm.</summary>
    private static async Task<IResult> SuspendAsync(HttpContext http, PaCoDb db, Notifier notifier, Microsoft.Extensions.Options.IOptions<ServerOptions> options,
        TimeProvider clock, CancellationToken ct)
    {
        var device = await AuthenticateAsync(http, db, ct);
        if (device is null || device.Revoked) return Results.Unauthorized();
        var now = clock.GetUtcNow();
        await SilentDevices.OnContactAsync(db, notifier, device, options.Value.PublicUrl?.TrimEnd('/'), now, ct);
        device.LastSeenUtc = now;
        device.SuspendedUtc = now;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private const int MaxScreenshotBytes = 6 * 1024 * 1024;
    private const int MaxDiagnosticsBytes = 512 * 1024;

    /// <summary>Device uploads its log after a parent pressed "Diagnose-Log abrufen". Stored encrypted.</summary>
    private static async Task<IResult> UploadDiagnosticsAsync(HttpContext http, PaCoDb db, Microsoft.AspNetCore.DataProtection.IDataProtectionProvider dp,
        TimeProvider clock, CancellationToken ct)
    {
        var device = await AuthenticateAsync(http, db, ct);
        if (device is null || device.Revoked) return Results.Unauthorized();
        if (device.DiagnosticsRequestedUtc is null) return Results.NotFound(); // only on request
        using var reader = new StreamReader(http.Request.Body, System.Text.Encoding.UTF8);
        var text = await reader.ReadToEndAsync(ct);
        if (text.Length > MaxDiagnosticsBytes) text = text[^MaxDiagnosticsBytes..];
        var protector = dp.CreateProtector("PaCo.Diagnostics.v1");
        db.Diagnostics.Add(new DiagnosticsEntity { FamilyId = device.FamilyId, DeviceId = device.Id, TimeUtc = clock.GetUtcNow(), ProtectedText = protector.Protect(text) });
        var old = await db.Diagnostics.IgnoreQueryFilters().Where(d => d.DeviceId == device.Id).OrderByDescending(d => d.TimeUtc).Skip(2).ToListAsync(ct);
        db.Diagnostics.RemoveRange(old);
        device.DiagnosticsRequestedUtc = null;
        await db.SaveChangesAsync(ct);
        return Results.Ok();
    }

    /// <summary>Device delivers a requested screenshot (JPEG) – or an empty body when the child is not at the PC.</summary>
    private static async Task<IResult> UploadScreenshotAsync(Guid id, HttpContext http, PaCoDb db, ScreenshotStore store, TimeProvider clock, CancellationToken ct)
    {
        var device = await AuthenticateAsync(http, db, ct);
        if (device is null || device.Revoked) return Results.Unauthorized();
        // Only a pending request of the device's own family for a child mapped to this device.
        var shot = await db.Screenshots.IgnoreQueryFilters().SingleOrDefaultAsync(s => s.Id == id && s.FamilyId == device.FamilyId, ct);
        if (shot is null) return Results.NotFound();
        var mapped = await db.DeviceAccounts.IgnoreQueryFilters().AnyAsync(a => a.DeviceId == device.Id && a.ChildId == shot.ChildId, ct);
        if (!mapped) return Results.NotFound();
        if (shot.Status != ScreenshotStatus.Pending) return Results.Ok();

        using var ms = new MemoryStream();
        await http.Request.Body.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        if (bytes.Length == 0)
        {
            shot.Status = ScreenshotStatus.Unavailable;
        }
        else
        {
            if (bytes.Length > MaxScreenshotBytes || bytes.Length < 4 || bytes[0] != 0xFF || bytes[1] != 0xD8) return Results.BadRequest();
            await store.SaveAsync(device.FamilyId, shot.Id, bytes, ct);
            shot.Status = ScreenshotStatus.Done;
            shot.Size = bytes.Length;
        }
        shot.DeviceId = device.Id;
        shot.CompletedUtc = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return Results.Ok();
    }

    private static async Task StoreAlertsAsync(PaCoDb db, Device device, IReadOnlyList<AlertReport> alerts, Notifier notifier, string? baseUrl, CancellationToken ct)
    {
        if (alerts.Count == 0) return;
        var children = await db.Children.IgnoreQueryFilters().Where(c => c.FamilyId == device.FamilyId).ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var ids = alerts.Take(100).Select(a => a.Id).ToList();
        var known = await db.Alerts.IgnoreQueryFilters().Where(a => ids.Contains(a.Id)).Select(a => a.Id).ToListAsync(ct);
        var family = await db.Families.SingleAsync(f => f.Id == device.FamilyId, ct);
        var pushLang = family.NtfyTopic is null ? Languages.Source : await AlertTexts.PushLanguageAsync(db, device.FamilyId, ct);
        foreach (var r in alerts.Take(100).Where(a => !known.Contains(a.Id) && children.ContainsKey(a.ChildId)))
        {
            var e = new AlertEntity
            {
                Id = r.Id, FamilyId = device.FamilyId, ChildId = r.ChildId, DeviceId = device.Id, TimeUtc = r.TimeUtc.ToUniversalTime(),
                Category = r.Category, Keyword = Trim(r.Keyword, 100), App = Trim(r.App, 80),
                WindowTitle = r.WindowTitle is null ? null : Trim(r.WindowTitle, 200), Snippet = Trim(r.Snippet, 300), Source = Trim(r.Source, 40),
            };
            db.Alerts.Add(e);
            if (family.NtfyTopic is { } topic && family.Pushes(AlertTexts.Kind(e.Category))) notifier.Enqueue(AlertTexts.ForAlert(topic, children[r.ChildId], e, baseUrl, pushLang));
        }
    }

    private static async Task<IResult> PairAsync(PairRequest req, PaCoDb db, SigningKeyStore keys, TimeProvider clock, ILoggerFactory lf, CancellationToken ct)
    {
        var log = lf.CreateLogger("DeviceApi");
        var hash = Secrets.Sha256Hex(Secrets.NormalizeCode(req.PairingCode));
        var now = clock.GetUtcNow();
        var code = await db.PairingCodes.IgnoreQueryFilters().SingleOrDefaultAsync(p => p.CodeHash == hash, ct);
        if (code is null || code.UsedUtc is not null || code.ExpiresUtc < now)
        {
            log.LogWarning("Kopplung mit ungültigem/abgelaufenem Code abgelehnt");
            return Results.Problem(Ui.T("Der Kopplungscode ist ungültig, abgelaufen oder wurde schon benutzt. Bitte auf der Website ein neues Gerät hinzufügen."), statusCode: 400);
        }

        var family = await db.Families.SingleAsync(f => f.Id == code.FamilyId, ct);
        var token = Secrets.DeviceToken();
        var device = new Device
        {
            FamilyId = family.Id,
            Name = Trim(req.MachineName, 100),
            MachineName = Trim(req.MachineName, 100),
            TokenHash = Secrets.Sha256Hex(token),
            ClientVersion = Trim(req.ClientVersion, 40),
            OsVersion = Trim(req.OsVersion, 100),
            LastSeenUtc = now,
        };
        // A phone goes everywhere with the child: its position is reported every minute unless the parents switch it off.
        if (device.IsPhone) device.LocationMode = LocationMode.Continuous;
        db.Devices.Add(device);
        foreach (var acc in req.Accounts.Where(a => !string.IsNullOrWhiteSpace(a.Sid)).DistinctBy(a => a.Sid).Take(50))
        {
            db.DeviceAccounts.Add(new DeviceAccount
            {
                FamilyId = family.Id,
                DeviceId = device.Id,
                Sid = Trim(acc.Sid, 200),
                UserName = Trim(acc.UserName, 100),
                FullName = acc.FullName is null ? null : Trim(acc.FullName, 200),
                IsAdmin = acc.IsAdmin,
                LastSeenUtc = now,
            });
        }
        code.UsedUtc = now;
        await db.SaveChangesAsync(ct);
        log.LogInformation("Gerät {Device} für Familie {Family} gekoppelt", device.Id, family.Id);

        var children = await db.Children.IgnoreQueryFilters().Where(c => c.FamilyId == family.Id).OrderBy(c => c.Name)
            .Select(c => new ChildRef(c.Id, c.Name)).ToListAsync(ct);

        return Results.Ok(new PairResponse
        {
            DeviceId = device.Id,
            DeviceToken = token,
            PolicyPublicKeyPem = keys.PublicKeyPem,
            UnlockKey = "", // per-child keys come with the signed rules – never the family key
            FamilyName = family.Name,
            Children = children,
        });
    }

    private static async Task<IResult> AssignAsync(HttpContext http, AssignRequest req, PaCoDb db, CancellationToken ct)
    {
        var device = await AuthenticateAsync(http, db, ct);
        if (device is null) return Results.Unauthorized();
        if (device.Revoked) return Results.Problem(Ui.T("Gerät wurde entfernt."), statusCode: 403);

        var accounts = await db.DeviceAccounts.IgnoreQueryFilters().Where(a => a.DeviceId == device.Id && a.FamilyId == device.FamilyId).ToListAsync(ct);
        var children = await db.Children.IgnoreQueryFilters().Where(c => c.FamilyId == device.FamilyId).ToListAsync(ct);

        foreach (var a in req.Assignments.Take(50))
        {
            var acc = accounts.FirstOrDefault(x => string.Equals(x.Sid, a.Sid, StringComparison.OrdinalIgnoreCase));
            if (acc is null) continue;

            if (!string.IsNullOrWhiteSpace(a.NewChildName))
            {
                var name = Trim(a.NewChildName.Trim(), 60);
                var child = children.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
                if (child is null)
                {
                    child = new Child { FamilyId = device.FamilyId, Name = name, Language = await AlertTexts.PushLanguageAsync(db, device.FamilyId, ct), DayRulesJson = PaCoJson.Serialize(Child.DefaultDays()) };
                    child.SetWeb(new WebFilterPolicy());
                    db.Children.Add(child);
                    children.Add(child);
                }
                acc.ChildId = child.Id;
            }
            else if (a.ChildId is { } cid)
            {
                // Only children of the device's own family can be assigned.
                acc.ChildId = children.Any(c => c.Id == cid) ? cid : acc.ChildId;
            }
            else
            {
                acc.ChildId = null;
            }
        }
        await db.SaveChangesAsync(ct);
        return Results.Ok(children.OrderBy(c => c.Name).Select(c => new ChildRef(c.Id, c.Name)).ToList());
    }

    private static async Task<IResult> SyncAsync(HttpContext http, SyncRequest req, PaCoDb db, PolicyBuilder policies, ClientPackage client, SigningKeyStore keys,
        Notifier notifier, WifiGeolocator wifiGeo, Microsoft.Extensions.Options.IOptions<ServerOptions> options, TimeProvider clock, CancellationToken ct)
    {
        var device = await AuthenticateAsync(http, db, ct);
        if (device is null) return Results.Unauthorized();

        var now = clock.GetUtcNow();
        await SilentDevices.OnContactAsync(db, notifier, device, options.Value.PublicUrl?.TrimEnd('/'), now, ct);
        device.LastSeenUtc = now;
        LanPresence.RecordMacs(device, req.NetworkMacs, now);
        await StorePracticeAsync(db, device, req.PracticeResults, now, ct);
        if (req.InstalledApps is { } installed)
        {
            // Comes from the PC: names only, bounded – shown to the parents as a pick list for learning apps/aids.
            // Phones send package names, which are case-sensitive (Windows process names are not).
            var phone = req.OsVersion?.StartsWith("Android", StringComparison.Ordinal) == true;
            device.InstalledAppsJson = PaCoJson.Serialize(installed
                .Where(a => a is not null && !string.IsNullOrWhiteSpace(a.Process))
                .Select(a => new InstalledApp
                {
                    Process = Trim(new string((phone ? a.Process : a.Process.ToLowerInvariant()).Where(ch => char.IsLetterOrDigit(ch) || ch is '_' or '-' or '.' or ' ').ToArray()), 80),
                    Name = Trim(string.IsNullOrWhiteSpace(a.Name) ? a.Process : a.Name, 120),
                    Description = string.IsNullOrWhiteSpace(a.Description) ? null : Trim(a.Description, 120),
                })
                .Where(a => a.Process.Length > 0)
                .DistinctBy(a => a.Process)
                .Take(400)
                .ToList());
        }
        device.ClientVersion = Trim(req.ClientVersion, 40);
        device.OsVersion = Trim(req.OsVersion, 100);
        if (req.Battery is { } battery)
        {
            device.BatteryPercent = Math.Clamp(battery.Percent, 0, 100);
            device.BatteryCharging = battery.Charging;
            device.BatteryUtc = now;
        }
        device.ClockSkewSeconds = (long)(req.ClientUtcNow - now).TotalSeconds;
        device.ActiveChildrenJson = PaCoJson.Serialize(req.ActiveChildren.Take(20).ToArray());
        device.LockedChildrenJson = PaCoJson.Serialize(req.LockedChildren.Take(20).ToArray());
        if (req.Security is { } sec)
        {
            device.SecurityJson = PaCoJson.Serialize(sec.Take(50).Where(s => s is not null).Select(s =>
            {
                var args = (s.Args ?? []).Take(10).Select(a => Trim(a ?? "", 120)).ToArray();
                var template = s.Template is { } t && SharedText.IsSafeTemplate(t, args.Length) ? t : null;
                return s with { Code = Trim(s.Code ?? "", 120), Text = Trim(s.Text ?? "", 300), Template = template, Args = template is null ? [] : args };
            }).ToArray());
            device.SecurityCheckedUtc = now;
        }
        device.LiveJson = PaCoJson.Serialize(req.Live.Take(20).Select(l => l with { WindowsUser = l.WindowsUser is { Length: > 100 } u ? u[..100] : l.WindowsUser }).ToArray());

        if (!device.Revoked)
        {
            await UpsertAccountsAsync(db, device, req.Accounts, now, ct);
            await UpsertUsageAsync(db, device, req.Usage, now, ct);
            await FinishTasksAsync(db, device, req.Usage, notifier, options.Value.PublicUrl?.TrimEnd('/'), ct);
            await StoreEventsAsync(db, device, req.Events, notifier, ct);
            await StoreAlertsAsync(db, device, req.Alerts, notifier, options.Value.PublicUrl?.TrimEnd('/'), ct);
            if (device.IsPhone && (req.InstalledApps is not null || !device.PhoneAppsBaselineDone))
                await UpdatePhoneAppsAsync(db, device, notifier, options.Value.PublicUrl?.TrimEnd('/'), now, ct);
        }

        // Public IP history (one row per change) and location fixes.
        var remote = http.Connection.RemoteIpAddress;
        var ip = (remote is { IsIPv4MappedToIPv6: true } ? remote.MapToIPv4() : remote)?.ToString();
        if (ip is not null && !device.Revoked)
        {
            if (device.LastPublicIp != ip)
            {
                db.DeviceIps.Add(new DeviceIpEntity { FamilyId = device.FamilyId, DeviceId = device.Id, Ip = Trim(ip, 64), FirstSeenUtc = now, LastSeenUtc = now });
                device.LastPublicIp = ip;
            }
            else
            {
                var lastIp = await db.DeviceIps.IgnoreQueryFilters().Where(i => i.DeviceId == device.Id).OrderByDescending(i => i.LastSeenUtc).FirstOrDefaultAsync(ct);
                if (lastIp is not null && now - lastIp.LastSeenUtc > TimeSpan.FromMinutes(10)) lastIp.LastSeenUtc = now;
            }
        }
        if (req.Locations.Count > 0 && device.LocationMode != LocationMode.Off && !device.Revoked)
        {
            var ids = req.Locations.Take(200).Select(l => l.Id).ToList();
            var known = await db.Locations.IgnoreQueryFilters().Where(l => ids.Contains(l.Id)).Select(l => l.Id).ToListAsync(ct);
            foreach (var l in req.Locations.Take(200).Where(l => !known.Contains(l.Id)))
            {
                var valid = l.Latitude is >= -90 and <= 90 && l.Longitude is >= -180 and <= 180;
                var nearby = l.Nearby.Take(30).Select(n => n with { Bssid = Trim(n.Bssid, 17), Ssid = n.Ssid is null ? null : Trim(n.Ssid, 32) }).ToList();
                var e = new DeviceLocationEntity
                {
                    Id = l.Id, FamilyId = device.FamilyId, DeviceId = device.Id, TimeUtc = l.TimeUtc.ToUniversalTime(),
                    Latitude = valid ? l.Latitude : null, Longitude = valid ? l.Longitude : null,
                    AccuracyMeters = l.AccuracyMeters is > 0 and < 1_000_000 ? l.AccuracyMeters : null,
                    Source = l.Source is null ? null : Trim(l.Source, 40), Ssid = l.Ssid is null ? null : Trim(l.Ssid, 64),
                    PublicIp = ip is null ? null : Trim(ip, 64), Error = l.Error is null ? null : Trim(l.Error, 200),
                    NearbyJson = PaCoJson.Serialize(nearby),
                };
                // No or only coarse fix from Windows → ask the world Wi-Fi map (only for the newest point to stay fast).
                if ((e.Latitude is null || e.AccuracyMeters is null or > 300) && nearby.Count >= 2 && l == req.Locations.Take(200).Last())
                {
                    var fix = await wifiGeo.LocateAsync(nearby, ct);
                    if (fix is not null && (e.Latitude is null || fix.AccuracyMeters < (e.AccuracyMeters ?? double.MaxValue)))
                    {
                        (e.Latitude, e.Longitude, e.AccuracyMeters, e.Source) = (fix.Latitude, fix.Longitude, fix.AccuracyMeters, fix.Source);
                        e.Error = null;
                    }
                }
                db.Locations.Add(e);
            }
            if (device.LocateRequestedUtc is { } asked && req.Locations.Any(l => l.TimeUtc >= asked.AddSeconds(-30)))
                device.LocateRequestedUtc = null;
        }
        var locateNow = device.LocateRequestedUtc is { } req2 && now - req2 < TimeSpan.FromMinutes(2) && device.LocationMode != LocationMode.Off;

        // Pending screenshot requests for children that use this device.
        var screenshots = new List<ScreenshotRequest>();
        if (!device.Revoked)
        {
            var since = now - Housekeeping.ScreenshotRequestTimeout;
            var myChildren = await db.DeviceAccounts.IgnoreQueryFilters()
                .Where(a => a.DeviceId == device.Id && a.ChildId != null).Select(a => a.ChildId!.Value).ToListAsync(ct);
            screenshots = await db.Screenshots.IgnoreQueryFilters()
                .Where(s => s.FamilyId == device.FamilyId && s.Status == ScreenshotStatus.Pending && s.RequestedUtc > since && myChildren.Contains(s.ChildId))
                .Select(s => new ScreenshotRequest(s.Id, s.ChildId)).ToListAsync(ct);
        }
        // Update requested and a newer build available → hand out a signed manifest.
        SignedEnvelope? update = null;
        if (device.UpdateRequested && !device.Revoked)
        {
            if (UpdateManifest.IsNewer(client.Version, device.ClientVersion) && client.Sha256 is { } sha)
            {
                update = keys.Sign(new UpdateManifest
                {
                    DeviceId = device.Id, Version = client.Version!, Sha256 = sha, Size = client.Size, IssuedUtc = now,
                });
            }
            else
            {
                device.UpdateRequested = false; // already up to date
            }
        }
        await db.SaveChangesAsync(ct);

        return Results.Ok(new SyncResponse
        {
            Policy = await policies.BuildSignedAsync(device, ct),
            ServerUtcNow = now,
            SignedTime = req.TimeNonce is { Length: >= 16 and <= 64 } nonce
                ? keys.Sign(new ServerTime { DeviceId = device.Id, Nonce = nonce, ServerUtc = now })
                : null,
            LatestClientVersion = client.Version,
            Update = update,
            Screenshots = screenshots,
            LocationMode = device.Revoked ? LocationMode.Off : device.LocationMode,
            LocateNow = locateNow,
            SendDiagnostics = device.DiagnosticsRequestedUtc is { } dr && now - dr < TimeSpan.FromMinutes(10) && !device.Revoked,
        });
    }

    private static async Task<IResult> DownloadClientAsync(HttpContext http, PaCoDb db, ClientPackage client, CancellationToken ct)
    {
        var device = await AuthenticateAsync(http, db, ct);
        if (device is null || device.Revoked) return Results.Unauthorized();
        if (!client.Available) return Results.NotFound();
        return Results.Stream(client.OpenPlain(), "application/octet-stream", "PaCo.exe");
    }

    private static async Task UpsertAccountsAsync(PaCoDb db, Device device, IReadOnlyList<WindowsAccount> reported, DateTimeOffset now, CancellationToken ct)
    {
        if (reported.Count == 0) return;
        var existing = await db.DeviceAccounts.IgnoreQueryFilters().Where(a => a.DeviceId == device.Id && a.FamilyId == device.FamilyId).ToListAsync(ct);
        foreach (var acc in reported.Where(a => !string.IsNullOrWhiteSpace(a.Sid)).DistinctBy(a => a.Sid).Take(50))
        {
            var row = existing.FirstOrDefault(e => string.Equals(e.Sid, acc.Sid, StringComparison.OrdinalIgnoreCase));
            if (row is null)
            {
                row = new DeviceAccount { FamilyId = device.FamilyId, DeviceId = device.Id, Sid = Trim(acc.Sid, 200) };
                db.DeviceAccounts.Add(row);
            }
            row.UserName = Trim(acc.UserName, 100);
            row.FullName = acc.FullName is null ? null : Trim(acc.FullName, 200);
            row.IsAdmin = acc.IsAdmin;
            row.LastSeenUtc = now;
        }
    }

    /// <summary>
    /// The parents decide about every app on the child's phone. Apps there at setup (first app list after the phone
    /// was given to a child) are allowed; apps that appear later wait – paused on the phone – until a parent allows
    /// them on the website (push message with a link), unless the parents chose "allow new apps automatically".
    /// </summary>
    private static async Task UpdatePhoneAppsAsync(PaCoDb db, Device device, Notifier notifier, string? baseUrl, DateTimeOffset now, CancellationToken ct)
    {
        var childId = await db.DeviceAccounts.IgnoreQueryFilters()
            .Where(a => a.DeviceId == device.Id && a.FamilyId == device.FamilyId && a.ChildId != null)
            .Select(a => a.ChildId).FirstOrDefaultAsync(ct);
        if (childId is null) return;
        var child = await db.Children.IgnoreQueryFilters().SingleOrDefaultAsync(c => c.Id == childId && c.FamilyId == device.FamilyId, ct);
        if (child is null) return;
        var apps = child.GetPhoneApps() ?? new Dictionary<string, PhoneAppDecision>(StringComparer.Ordinal);
        apps = new Dictionary<string, PhoneAppDecision>(apps, StringComparer.Ordinal);
        var baseline = !device.PhoneAppsBaselineDone;
        var added = new List<string>();
        foreach (var a in device.GetInstalledApps())
        {
            if (apps.TryGetValue(a.Process, out var known))
            {
                // A pending app present at setup counts as part of the phone the parents handed over.
                if (baseline && known.State == PhoneAppState.Pending) apps[a.Process] = known with { State = PhoneAppState.Allowed, DecidedUtc = now };
                continue;
            }
            if (apps.Count >= 1000) break;
            var state = baseline || child.PhoneAppsAutoAllow ? PhoneAppState.Allowed : PhoneAppState.Pending;
            apps[a.Process] = new PhoneAppDecision { Name = a.Name, State = state, SeenUtc = now, DecidedUtc = state == PhoneAppState.Allowed ? now : null };
            if (!baseline) added.Add(a.Name);
        }
        device.PhoneAppsBaselineDone = true;
        var json = PaCoJson.Serialize(apps);
        if (json != child.PhoneAppsJson) child.PhoneAppsJson = json;
        if (added.Count == 0) return;

        var family = await db.Families.SingleAsync(f => f.Id == device.FamilyId, ct);
        if (family.NtfyTopic is not { } topic || !family.Pushes(PushKinds.Apps)) return;
        var lang = await AlertTexts.PushLanguageAsync(db, device.FamilyId, ct);
        var names = string.Join(", ", added.Take(5)) + (added.Count > 5 ? " …" : "");
        var url = baseUrl is null ? null : $"{baseUrl}/Children/PhoneApps/{child.Id}";
        notifier.Enqueue(child.PhoneAppsAutoAllow
            ? new PushMessage(topic, Ui.In(lang, "Neue App auf dem Handy von {0}", child.Name), Ui.In(lang, "{0} wurde installiert.", names), 3, url, "iphone")
            : new PushMessage(topic, Ui.In(lang, "{0} möchte eine neue App benutzen", child.Name),
                Ui.In(lang, "{0} – bleibt pausiert, bis du sie auf der PaCo-Website erlaubst.", names), 4, url, "iphone"));
    }

    /// <summary>A task's code was typed in on this device: the task ends on all of the child's devices; the parents get a push.</summary>
    private static async Task FinishTasksAsync(PaCoDb db, Device device, IReadOnlyList<UsageReport> usage, Notifier notifier, string? baseUrl, CancellationToken ct)
    {
        var done = usage.Where(u => u.TasksDone is { Count: > 0 }).SelectMany(u => u.TasksDone!.Select(t => (u.ChildId, Task: t))).ToList();
        if (done.Count == 0) return;
        var ids = done.Select(d => d.ChildId).Distinct().ToList();
        var children = await db.Children.IgnoreQueryFilters().Where(c => c.FamilyId == device.FamilyId && ids.Contains(c.Id)).ToListAsync(ct);
        foreach (var child in children)
        {
            if (child.GetTask() is not { } task || !done.Contains((child.Id, task.Id))) continue;
            child.SetTask(null);
            var family = await db.Families.SingleAsync(f => f.Id == device.FamilyId, ct);
            if (family.NtfyTopic is not { } topic || !family.Pushes(PushKinds.Task)) continue;
            var lang = await AlertTexts.PushLanguageAsync(db, device.FamilyId, ct);
            notifier.Enqueue(new PushMessage(topic, Ui.In(lang, "Aufgabe erledigt: {0}", task.Title),
                Ui.In(lang, "{0} hat den Code auf {1} eingegeben – die Geräte sind wieder frei.", child.Name, device.Name), 3,
                baseUrl is null ? null : $"{baseUrl}/Dashboard", "white_check_mark"));
        }
    }

    private static async Task UpsertUsageAsync(PaCoDb db, Device device, IReadOnlyList<UsageReport> usage, DateTimeOffset now, CancellationToken ct)
    {
        if (usage.Count == 0) return;
        var childIds = await db.Children.IgnoreQueryFilters().Where(c => c.FamilyId == device.FamilyId).Select(c => c.Id).ToListAsync(ct);
        var family = await db.Families.SingleAsync(f => f.Id == device.FamilyId, ct);
        var today = FamilyClock.Day(now, FamilyClock.Resolve(family.TimeZoneId));
        // Days in the future can only come from a clock set forward – ignore them (the client merges them back).
        var reports = usage.Where(u => childIds.Contains(u.ChildId) && u.Day <= today && u.Day >= today.AddDays(-14)).Take(100).ToList();
        var days = reports.Select(r => r.Day).Distinct().ToList();
        var rows = await db.UsageDays.IgnoreQueryFilters()
            .Where(u => u.DeviceId == device.Id && u.FamilyId == device.FamilyId && days.Contains(u.Day)).ToListAsync(ct);

        foreach (var r in reports)
        {
            var row = rows.FirstOrDefault(x => x.ChildId == r.ChildId && x.Day == r.Day);
            if (row is null)
            {
                row = new UsageDay { FamilyId = device.FamilyId, DeviceId = device.Id, ChildId = r.ChildId, Day = r.Day };
                db.UsageDays.Add(row);
                rows.Add(row);
            }
            // Totals only ever grow within a day; ignore regressions (e.g. a restored old state file).
            var codes = r.Codes.Take(100).ToList();
            var bonus = r.GrantSeconds.Values.Sum() + codes.Sum(c => c.ConsumedSeconds);
            row.RegularSeconds = Math.Max(row.RegularSeconds, Clamp(r.RegularSeconds));
            row.BonusSeconds = Math.Max(row.BonusSeconds, Clamp(bonus));
            row.GrantSecondsJson = PaCoJson.Serialize(r.GrantSeconds.Take(50).ToDictionary(k => k.Key, v => Clamp(v.Value)));
            row.CodesJson = PaCoJson.Serialize(codes);
            row.AppsJson = PaCoJson.Serialize(r.Apps
                .Where(a => !string.IsNullOrEmpty(a.Key) && a.Value is not null)
                .GroupBy(a => Trim(a.Key, 80).ToLowerInvariant())
                .Select(g => (Key: g.Key, Display: Trim(g.First().Value.DisplayName ?? "", 120), Seconds: Clamp(g.Sum(a => Clamp(a.Value.Seconds)))))
                .OrderByDescending(a => a.Seconds).Take(MaxAppsPerDay)
                .ToDictionary(a => a.Key, a => new AppUsage { DisplayName = a.Display, Seconds = a.Seconds }));
            // Websites: per host, only growing within a day; bounded.
            var sites = row.GetSites();
            foreach (var (host, sec) in (r.Sites ?? new Dictionary<string, long>()).Where(kv => !string.IsNullOrWhiteSpace(kv.Key)).Take(300))
            {
                var h = Trim(new string(host.ToLowerInvariant().Where(ch => char.IsLetterOrDigit(ch) || ch is '.' or '-' or ':').ToArray()), 120);
                if (h.Length > 0) sites[h] = Math.Max(sites.GetValueOrDefault(h), Clamp(sec));
            }
            row.SitesJson = PaCoJson.Serialize(sites.OrderByDescending(kv => kv.Value).Take(300).ToDictionary());
            // Group seconds only ever grow within a day as well.
            var groups = row.GetGroups();
            foreach (var (gid, sec) in r.Groups.Take(50))
                groups[gid] = Math.Max(groups.GetValueOrDefault(gid), Clamp(sec));
            row.GroupsJson = PaCoJson.Serialize(groups.Take(50).ToDictionary(k => k.Key, v => v.Value));
            row.UpdatedUtc = now;

            foreach (var c in codes)
            {
                var issue = await db.UnlockCodes.IgnoreQueryFilters()
                    .SingleOrDefaultAsync(i => i.FamilyId == device.FamilyId && i.ChildId == r.ChildId && i.Day == r.Day && i.Nonce == c.Nonce, ct);
                if (issue is not null && issue.RedeemedUtc is null) issue.RedeemedUtc = c.RedeemedUtc.ToUniversalTime();
            }
        }
    }

    private static async Task StoreEventsAsync(PaCoDb db, Device device, IReadOnlyList<DeviceEvent> events, Notifier notifier, CancellationToken ct)
    {
        // Deinstallation is important enough for a push message.
        if (events.Any(e => e.Kind == DeviceEventKind.Uninstalled))
        {
            device.UninstalledUtc ??= DateTimeOffset.UtcNow;
            var fam = await db.Families.SingleAsync(f => f.Id == device.FamilyId, ct);
            if (fam.NtfyTopic is { } topic && fam.Pushes(PushKinds.Uninstalled))
            {
                var lang = await AlertTexts.PushLanguageAsync(db, device.FamilyId, ct);
                notifier.Enqueue(new PushMessage(topic, Ui.In(lang, "PaCo wurde deinstalliert"), Ui.In(lang, "Auf {0} wurde PaCo entfernt.", device.Name), 4, null));
            }
        }
        if (events.Count == 0) return;
        var now = DateTimeOffset.UtcNow;
        // Quota: a PC (or anyone with its token) cannot fill the server's disk.
        var since = now.AddDays(-1);
        var recent = await db.DeviceEvents.IgnoreQueryFilters().CountAsync(e => e.DeviceId == device.Id && e.TimeUtc > since, ct);
        var room = Math.Max(0, Math.Min(MaxEventsPerSync, MaxEventsPerDay - recent));
        if (room == 0) return;
        var batch = events.Where(e => e is not null && Enum.IsDefined(e.Kind)).DistinctBy(e => e.Id).Take(room).ToList();
        var ids = batch.Select(e => e.Id).ToList();
        // Idempotent: the client resends events until a sync succeeds.
        var known = await db.DeviceEvents.IgnoreQueryFilters().Where(e => ids.Contains(e.Id)).Select(e => e.Id).ToListAsync(ct);
        foreach (var e in batch.Where(e => !known.Contains(e.Id)))
        {
            var args = (e.Args ?? []).Take(10).Select(a => Trim(a ?? "", 120)).ToArray();
            var template = e.Template is { } t && SharedText.IsSafeTemplate(t, args.Length) ? t : null;
            var time = e.TimeUtc.ToUniversalTime();
            db.DeviceEvents.Add(new DeviceEventEntity
            {
                Id = e.Id,
                FamilyId = device.FamilyId,
                DeviceId = device.Id,
                ChildId = e.ChildId,
                // Times far off (wrong clock or forged) are stored as "now".
                TimeUtc = time < now.AddDays(-14) || time > now.AddMinutes(5) ? now : time,
                Kind = e.Kind,
                Message = Trim(e.Message ?? "", 500),
                Template = template,
                ArgsJson = template is null ? null : PaCoJson.Serialize(args),
            });
        }
    }

    /// <summary>
    /// Rejects device API calls without a valid device token before their body is read (no work for strangers).
    /// Pairing and the installer download are the only anonymous device endpoints.
    /// </summary>
    public static IApplicationBuilder UseDeviceAuthFirst(this IApplicationBuilder app) => app.Use(async (http, next) =>
    {
        var path = http.Request.Path;
        if (path.StartsWithSegments("/api/device") && HttpMethods.IsPost(http.Request.Method)
            && !path.StartsWithSegments(ApiRoutes.Pair))
        {
            var db = http.RequestServices.GetRequiredService<PaCoDb>();
            if (await AuthenticateAsync(http, db, http.RequestAborted) is null)
            {
                http.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }
        }
        await next();
    });

    /// <summary>Header: <c>Authorization: Device {deviceId}:{token}</c>.</summary>
    public static async Task<Device?> AuthenticateAsync(HttpContext http, PaCoDb db, CancellationToken ct)
    {
        var header = http.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Device ", StringComparison.Ordinal)) return null;
        var parts = header["Device ".Length..].Split(':', 2);
        if (parts.Length != 2 || !Guid.TryParse(parts[0], out var id) || parts[1].Length is < 20 or > 100) return null;

        var device = await db.Devices.IgnoreQueryFilters().SingleOrDefaultAsync(d => d.Id == id, ct);
        if (device is null)
        {
            // Burn comparable time so device ids cannot be probed via timing.
            Secrets.FixedTimeEqualsHex(Secrets.Sha256Hex(parts[1]), new string('0', 64));
            return null;
        }
        return Secrets.FixedTimeEqualsHex(Secrets.Sha256Hex(parts[1]), device.TokenHash) ? device : null;
    }

    private static string Trim(string? s, int max) => s is null ? "" : s.Length <= max ? s : s[..max];

    private static long Clamp(long seconds) => Math.Clamp(seconds, 0, 86_400 * 2);
}

using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaCo.Server.Data;
using PaCo.Server.Services;
using PaCo.Shared;

namespace PaCo.Server.Pages.Devices;

/// <summary>Location history of one device (family-filtered like everything else).</summary>
public sealed class LocationModel(PaCoDb db, ParentActions actions, TimeProvider clock) : PageModel
{
    public Device Device { get; private set; } = null!;

    public IReadOnlyList<DeviceLocationEntity> Points { get; private set; } = [];

    public IReadOnlyList<DeviceIpEntity> Ips { get; private set; } = [];

    public string MapJson { get; private set; } = "[]";

    public TimeZoneInfo Tz { get; private set; } = TimeZoneInfo.Utc;

    public DateTimeOffset Now { get; private set; }

    [BindProperty(SupportsGet = true)]
    public int Days { get; set; } = 1;

    public bool Waiting => Device.LocateRequestedUtc is { } r && Now - r < TimeSpan.FromMinutes(2);

    /// <summary>Newest point with coordinates (shown on the Google map).</summary>
    public DeviceLocationEntity? Latest => Points.LastOrDefault(p => p.Latitude is not null && p.Longitude is not null);

    /// <summary>Newest point with a Wi-Fi scan.</summary>
    public DeviceLocationEntity? LatestScan { get; private set; }

    public static string Coord(double v) => v.ToString("F6", CultureInfo.InvariantCulture);

    /// <summary>Google Maps embed without API key (single marker).</summary>
    public static string GoogleEmbed(double lat, double lon) => $"https://maps.google.com/maps?q={Coord(lat)},{Coord(lon)}&z=16&output=embed";

    public static string GoogleLink(double lat, double lon) => $"https://www.google.com/maps/search/?api=1&query={Coord(lat)},{Coord(lon)}";

    /// <summary>How long the family keeps location data (Familie → Datenschutz).</summary>
    public int? KeepDays { get; private set; } = 30;

    /// <summary>
    /// History ranges offered on the page – only as far back as data is kept. The map shows a point only when the
    /// device moved (more than 50 m or the accuracy) or 15 minutes passed.
    /// </summary>
    public int[] RangeChoices => new[] { 1, 7, 30, 90, 365 }.Where(d => d == 1 || KeepDays is null || d <= KeepDays).ToArray();

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        var d = await db.Devices.FirstOrDefaultAsync(x => x.Id == id);
        if (d is null) return NotFound();
        Device = d;
        Now = clock.GetUtcNow();
        (Tz, _, _) = await actions.FamilyNowAsync();
        KeepDays = (await db.Families.SingleAsync(f => f.Id == d.FamilyId)).GetRetention().LocationDays;
        Days = RangeChoices.Contains(Days) ? Days : 1;
        var since = Now.AddDays(-Days);
        // Phones report every minute (a year = 500 000 points): read as a stream and keep only what the page shows.
        var kept = new List<DeviceLocationEntity>();
        DeviceLocationEntity? lastKept = null, skipped = null, scan = null;
        await foreach (var p in db.Locations.AsNoTracking().Where(l => l.DeviceId == id && l.TimeUtc > since).OrderBy(l => l.TimeUtc).AsAsyncEnumerable())
        {
            if (p.NearbyJson.Length > 2) scan = p;
            if (p.Latitude is null || p.Longitude is null) { kept.Add(p); continue; }
            if (lastKept is { } k && p.TimeUtc - k.TimeUtc < TimeSpan.FromMinutes(15)
                && Meters(k.Latitude!.Value, k.Longitude!.Value, p.Latitude.Value, p.Longitude.Value) < Math.Max(50, p.AccuracyMeters ?? 0))
            {
                skipped = p;
                continue;
            }
            kept.Add(p);
            lastKept = p;
            skipped = null;
        }
        if (skipped is not null) kept.Add(skipped); // the newest position always stays
        Points = kept;
        LatestScan = scan;
        Ips = await db.DeviceIps.Where(i => i.DeviceId == id).OrderByDescending(i => i.LastSeenUtc).Take(20).ToListAsync();
        MapJson = PaCoJson.Serialize(Points.Where(p => p.Latitude is not null && p.Longitude is not null).Select(p => new
        {
            lat = p.Latitude, lon = p.Longitude, acc = p.AccuracyMeters, ssid = p.Ssid,
            time = TimeZoneInfo.ConvertTime(p.TimeUtc, Tz).ToString("g", CultureInfo.CurrentCulture),
        }));
        return Page();
    }

    private static double Meters(double lat1, double lon1, double lat2, double lon2)
    {
        const double r = 6_371_000;
        double Rad(double x) => x * Math.PI / 180;
        var dLat = Rad(lat2 - lat1);
        var dLon = Rad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * r * Math.Asin(Math.Sqrt(a));
    }

    public async Task<IActionResult> OnPostModeAsync(Guid id, LocationMode mode)
    {
        var d = await db.Devices.FirstOrDefaultAsync(x => x.Id == id && !x.Revoked);
        if (d is null) return NotFound();
        d.LocationMode = mode;
        await db.SaveChangesAsync();
        TempData["Message"] = mode switch
        {
            LocationMode.Off => Ui.T("Standort-Erfassung ausgeschaltet."),
            LocationMode.OnRequest => Ui.T("Standort wird nur noch auf Anforderung („Jetzt orten“) ermittelt."),
            _ when d.IsPhone => Ui.T("Standort wird jede Minute aufgezeichnet."),
            _ => Ui.T("Standort wird alle 15 Minuten aufgezeichnet."),
        };
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostLocateAsync(Guid id)
    {
        var d = await db.Devices.FirstOrDefaultAsync(x => x.Id == id && !x.Revoked);
        if (d is null) return NotFound();
        if (d.LocationMode == LocationMode.Off) d.LocationMode = LocationMode.OnRequest;
        d.LocateRequestedUtc = clock.GetUtcNow();
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostClearAsync(Guid id)
    {
        var d = await db.Devices.FirstOrDefaultAsync(x => x.Id == id);
        if (d is null) return NotFound();
        db.Locations.RemoveRange(await db.Locations.Where(l => l.DeviceId == id).ToListAsync());
        await db.SaveChangesAsync();
        TempData["Message"] = Ui.T("Standortverlauf gelöscht.");
        return RedirectToPage(new { id });
    }

    /// <summary>Display name of a position source (Windows source names or the server's Wi-Fi map lookups).</summary>
    public static string SourceText(string? s) => s switch
    {
        "WiFi" => Ui.T("WLAN-Ortung"),
        "Satellite" => "GPS",
        "Cellular" => Ui.T("Mobilfunk"),
        "Network" => Ui.T("WLAN/Mobilfunk"),
        "Fused" => Ui.T("GPS/WLAN/Mobilfunk"),
        "IPAddress" => Ui.T("IP-Adresse (ungenau)"),
        WifiGeolocator.GoogleSource => Ui.T("WLAN-Karte (Google)"),
        WifiGeolocator.BeaconDbSource => Ui.T("WLAN-Karte (BeaconDB)"),
        null => "–",
        _ => s,
    };
}

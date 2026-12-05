using Microsoft.EntityFrameworkCore;
using PaCo.Server.Data;

namespace PaCo.Server.Services;

/// <summary>Deletes the children's data older than each family's <see cref="DataRetention"/>.</summary>
public static class Retention
{
    /// <summary>Returns the number of deleted screenshots (for the log).</summary>
    public static async Task<int> ApplyAsync(PaCoDb db, ScreenshotStore store, DateTimeOffset now, CancellationToken ct)
    {
        var shots = 0;
        var families = await db.Families.Select(f => new { f.Id, f.RetentionJson }).ToListAsync(ct);
        foreach (var f in families)
        {
            var r = new Family { RetentionJson = f.RetentionJson }.GetRetention();
            var fid = f.Id;

            // null = the family keeps this kind of data until they delete it themselves.
            if (r.ScreenshotDays is { } shotDays)
            {
                var shotsBefore = now.AddDays(-shotDays);
                var oldShots = await db.Screenshots.IgnoreQueryFilters().Where(s => s.FamilyId == fid && s.RequestedUtc < shotsBefore).ToListAsync(ct);
                foreach (var s in oldShots) store.Delete(s.FamilyId, s.Id);
                db.Screenshots.RemoveRange(oldShots);
                shots += oldShots.Count;
            }
            if (r.LocationDays is { } locDays)
            {
                var locations = now.AddDays(-locDays);
                await db.Locations.IgnoreQueryFilters().Where(l => l.FamilyId == fid && l.TimeUtc < locations).ExecuteDeleteAsync(ct);
            }
            if (r.AlertDays is { } alertDays)
            {
                var alerts = now.AddDays(-alertDays);
                await db.Alerts.IgnoreQueryFilters().Where(a => a.FamilyId == fid && a.TimeUtc < alerts).ExecuteDeleteAsync(ct);
            }
            if (r.LogDays is { } logDays)
            {
                var log = now.AddDays(-logDays);
                await db.DeviceEvents.IgnoreQueryFilters().Where(e => e.FamilyId == fid && e.TimeUtc < log).ExecuteDeleteAsync(ct);
                await db.DeviceIps.IgnoreQueryFilters().Where(i => i.FamilyId == fid && i.LastSeenUtc < log).ExecuteDeleteAsync(ct);
                await db.Diagnostics.IgnoreQueryFilters().Where(d => d.FamilyId == fid && d.TimeUtc < log).ExecuteDeleteAsync(ct);
            }
            if (r.StatsDays is { } statsDays)
            {
                var stats = now.AddDays(-statsDays);
                await db.PracticeResults.IgnoreQueryFilters().Where(e => e.FamilyId == fid && e.TimeUtc < stats).ExecuteDeleteAsync(ct);
                var statsDay = DateOnly.FromDateTime(stats.UtcDateTime);
                await db.UsageDays.IgnoreQueryFilters().Where(u => u.FamilyId == fid && u.Day < statsDay).ExecuteDeleteAsync(ct);
                // Extra time and unlock codes given (past days only – today is always kept).
                await db.TimeGrants.IgnoreQueryFilters().Where(g => g.FamilyId == fid && g.Day < statsDay).ExecuteDeleteAsync(ct);
                await db.UnlockCodes.IgnoreQueryFilters().Where(u => u.FamilyId == fid && u.Day < statsDay).ExecuteDeleteAsync(ct);
            }
        }
        await db.SaveChangesAsync(ct);
        return shots;
    }
}

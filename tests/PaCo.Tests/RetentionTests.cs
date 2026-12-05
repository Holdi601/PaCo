using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PaCo.Server.Data;
using PaCo.Server.Services;
using PaCo.Shared;

namespace PaCo.Tests;

/// <summary>Each family decides how long its children's data is kept (Familie → Datenschutz).</summary>
public partial class WebFlowTests
{
    [Fact]
    public async Task DataIsKeptAsLongAsTheFamilyWishes()
    {
        var (b, fam) = await ParentOfNewFamilyAsync("retention-parent@test.local");
        var (_, otherFam) = await ParentOfNewFamilyAsync("retention-other@test.local");
        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        async Task SeedAsync(Guid family)
        {
            using var scope = _f.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<PaCoDb>();
            var c = new Child { FamilyId = family, Name = "Ben" };
            var d = new Device { FamilyId = family, Name = "Handy", TokenHash = Secrets.Sha256Hex(Secrets.DeviceToken()) };
            db.Children.Add(c);
            db.Devices.Add(d);
            foreach (var age in new[] { 2, 10, 60, 500 })
            {
                db.Locations.Add(new DeviceLocationEntity { FamilyId = family, DeviceId = d.Id, TimeUtc = now.AddDays(-age), Latitude = 48, Longitude = 9 });
                db.Alerts.Add(new AlertEntity { FamilyId = family, ChildId = c.Id, DeviceId = d.Id, TimeUtc = now.AddDays(-age), Category = AlertCategory.Bullying, Keyword = "x", App = "a", Snippet = "…" });
                db.UsageDays.Add(new UsageDay { FamilyId = family, DeviceId = d.Id, ChildId = c.Id, Day = today.AddDays(-age), RegularSeconds = 60 });
            }
            await db.SaveChangesAsync();
        }
        await SeedAsync(fam);
        await SeedAsync(otherFam);

        // Location 5 days, alarms forever, statistics 1000 days (more than the default), the rest unchanged.
        var page = await b.GetStringAsync("/Family");
        Assert.Contains("Wie lange Daten gespeichert werden", page);
        var r = await PostFormAsync(b, "/Family?handler=Retention", page, new()
        {
            ["locationDays"] = "5", ["screenshotDays"] = "7", ["alertDays"] = "90", ["alertForever"] = "true",
            ["logDays"] = "90", ["statsDays"] = "1000",
        });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.Contains("value=\"5\"", await b.GetStringAsync("/Family"));

        using (var scope = _f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PaCoDb>();
            var kept = await db.Families.SingleAsync(f => f.Id == fam);
            Assert.Equal(new DataRetention { LocationDays = 5, AlertDays = null, StatsDays = 1000 }, kept.GetRetention());
            await Retention.ApplyAsync(db, scope.ServiceProvider.GetRequiredService<ScreenshotStore>(), now, default);
        }

        using (var scope = _f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PaCoDb>();
            int Count<T>(IQueryable<T> q) where T : class, IFamilyScoped => q.IgnoreQueryFilters().Count();
            // This family: its own times.
            Assert.Equal(1, Count(db.Locations.IgnoreQueryFilters().Where(l => l.FamilyId == fam)));
            Assert.Equal(4, Count(db.Alerts.IgnoreQueryFilters().Where(a => a.FamilyId == fam)));
            Assert.Equal(4, Count(db.UsageDays.IgnoreQueryFilters().Where(u => u.FamilyId == fam)));
            // The other family: defaults (location 30, alarms 90, statistics 400 days).
            Assert.Equal(2, Count(db.Locations.IgnoreQueryFilters().Where(l => l.FamilyId == otherFam)));
            Assert.Equal(3, Count(db.Alerts.IgnoreQueryFilters().Where(a => a.FamilyId == otherFam)));
            Assert.Equal(3, Count(db.UsageDays.IgnoreQueryFilters().Where(u => u.FamilyId == otherFam)));
        }

        // Out-of-range values are clamped (at least 1 day – today's data is always needed).
        Assert.Equal(1, new DataRetention { LocationDays = 0 }.Normalized().LocationDays);
        Assert.Equal(DataRetention.MaxDays, new DataRetention { StatsDays = int.MaxValue }.Normalized().StatsDays);
    }
}

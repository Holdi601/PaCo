using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PaCo.Server.Data;
using PaCo.Server.Services;
using PaCo.Shared;

namespace PaCo.Tests;

public partial class WebFlowTests
{
    [Fact]
    public async Task SwitchedOffMessageKindsDoNotReachTheParentsPhones()
    {
        var (b, fam, child, _, api) = await FamilyWithDeviceAsync("push-kinds@test.local");
        var page = await b.GetStringAsync("/Notifications");  // creates the family's topic
        Assert.Contains("push-" + PushKinds.Alarm, page);

        // Only the urgent alarms stay on.
        var saved = await PostFormAsync(b, "/Notifications?handler=Kinds", page, new() { ["on"] = PushKinds.AlarmUrgent });
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        string topic;
        using (var scope = _f.Services.CreateScope())
        {
            var f = await scope.ServiceProvider.GetRequiredService<PaCoDb>().Families.IgnoreQueryFilters().SingleAsync(x => x.Id == fam);
            Assert.True(f.Pushes(PushKinds.AlarmUrgent));
            Assert.False(f.Pushes(PushKinds.Alarm));
            Assert.False(f.Pushes(PushKinds.Silent));
            topic = f.NtfyTopic!;
        }

        using var sub = _f.Services.GetRequiredService<AppPush>().Subscribe(topic, null);
        var sync = await api.PostAsJsonAsync(ApiRoutes.Sync, new SyncRequest
        {
            Alerts =
            [
                new AlertReport { ChildId = child, TimeUtc = DateTimeOffset.UtcNow, Category = AlertCategory.Drugs, Keyword = "gras", App = "chrome", Snippet = "gras kaufen" },
                new AlertReport { ChildId = child, TimeUtc = DateTimeOffset.UtcNow, Category = AlertCategory.Grooming, Keyword = "sag es niemandem", App = "chat", Snippet = "sag es niemandem" },
            ],
        }, PaCoJson.Options);
        Assert.Equal(HttpStatusCode.OK, sync.StatusCode);
        // A marker after the sync: everything the sync queued arrives before it.
        _f.Services.GetRequiredService<Notifier>().Enqueue(new PushMessage(topic, "marker", "", 3, null));

        var got = new List<AppMessage>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (got.LastOrDefault()?.Title != "marker") got.Add(await sub.Live.ReadAsync(timeout.Token));
        Assert.Equal(2, got.Count);
        Assert.Equal(5, got[0].Priority);  // the grooming alarm – the drugs alarm was switched off

        // Both alarms are still listed on the website.
        var alerts = await b.GetStringAsync("/Alerts");
        Assert.Contains("gras", alerts);
        Assert.Contains("sag es niemandem", alerts);
    }

    [Fact]
    public void UnknownPushKindsAreNotStored()
    {
        Assert.Null(PushKinds.Off([]));
        Assert.Equal("alarm,task", PushKinds.Off(["task", "alarm", "nonsense", "task"]));
        var f = new Family { PushOff = "alarm,task" };
        Assert.False(f.Pushes(PushKinds.Task));
        Assert.True(f.Pushes(PushKinds.AlarmUrgent));
    }
}

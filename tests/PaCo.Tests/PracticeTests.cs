using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PaCo.Server.Data;
using PaCo.Server.Services;
using PaCo.Shared;
using PaCo.Shared.Exercises;

namespace PaCo.Tests;

public partial class WebFlowTests
{
    [Fact]
    public async Task ParentsSetUpExercisesAndSeeTheResults()
    {
        var (b, _, child, device, api) = await FamilyWithDeviceAsync("practice@test.local");
        var edit = await b.GetStringAsync($"/Children/Edit/{child}");
        Assert.Contains("Übungen gegen Zusatzzeit", WebUtility.HtmlDecode(edit));
        var form = new List<KeyValuePair<string, string>>
        {
            new("__RequestVerificationToken", TokenRegex().Match(edit).Groups[1].Value), new("Name", "Kim"), new("ExpiryAction", "LockScreen"),
            new("PracticeForm", "true"), new("PracticeTopics", ReadingStories.TopicId), new("PracticeTopics", "de.unbekannt"),
            new("PracticeLevel", "6"), new("PracticeAdaptive", "true"), new("PracticeMinutes", "15"), new("PracticeBlocks", "4"),
        };
        for (var i = 0; i < 7; i++) { form.Add(new($"Days[{i}].LimitMinutes", "60")); form.Add(new($"Days[{i}].AllDay", "true")); }
        Assert.Equal(HttpStatusCode.Redirect, (await b.PostAsync($"/Children/Edit/{child}", new FormUrlEncodedContent(form))).StatusCode);

        using (var scope = _f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PaCoDb>();
            var dev = db.Devices.IgnoreQueryFilters().Single(x => x.Id == device);
            var p = (await scope.ServiceProvider.GetRequiredService<PolicyBuilder>().BuildAsync(dev, default)).Children.Single().Practice;
            Assert.Equal([ReadingStories.TopicId], p.Topics); // unknown topics are dropped
            Assert.Equal((6, true, 15, 4), (p.Level, p.Adaptive, p.MinutesPerBlock, p.BlocksPerDay));
        }

        // The PC reports a block; one for a foreign child is ignored.
        var result = new PracticeResult
        {
            ChildId = child, TimeUtc = DateTimeOffset.UtcNow, TopicId = ReadingStories.TopicId, Level = 6, Correct = 4, Total = 5, Seconds = 200, Minutes = 15,
            Skills = [new("zuordnung", false), new("warum", true), new("wer", true), new("wo-genau", true), new("zahl", true)],
        };
        var sync = await api.PostAsJsonAsync(ApiRoutes.Sync, new SyncRequest { PracticeResults = [result, result with { Id = Guid.NewGuid(), ChildId = Guid.NewGuid() }] }, PaCoJson.Options);
        Assert.Equal(HttpStatusCode.OK, sync.StatusCode);
        await api.PostAsJsonAsync(ApiRoutes.Sync, new SyncRequest { PracticeResults = [result] }, PaCoJson.Options); // resent: stored once
        using (var scope = _f.Services.CreateScope())
            Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<PaCoDb>().PracticeResults.IgnoreQueryFilters().CountAsync(x => x.DeviceId == device));

        var stats = WebUtility.HtmlDecode(await b.GetStringAsync($"/Children/Stats/{child}"));
        Assert.Contains("Geschichten verstehen", stats);
        Assert.Contains("Wer hat was?", stats);
        Assert.Contains("+15 Min", stats);
    }
}

public class PracticeRulesTests
{
    [Fact]
    public void TheChildNeverGetsTheAnswersAndPassingNeeds80Percent()
    {
        var e = ReadingStories.Generate(6, 42);
        Assert.All(Practice.WithoutAnswers(e).Questions, q => Assert.Equal("", q.Answer));
        var right = e.Questions.Select(q => q.Answer).ToArray();
        Assert.Equal(e.Questions.Count, Practice.Check(e, right).Correct);
        var s = new PracticeSettings { Topics = [ReadingStories.TopicId] };
        Assert.True(Practice.Passed(s, 4, 5));
        Assert.False(Practice.Passed(s, 3, 5));
        Assert.Equal(0, Practice.Check(e, []).Correct);
        var usage = new DayUsage();
        usage.Codes.Add(new RedeemedCode { Nonce = 5, Minutes = 30 });               // a real unlock code
        usage.Codes.Add(new RedeemedCode { Nonce = Practice.RewardNonceBase, Minutes = 10 });
        Assert.Equal(1, Practice.BlocksToday(usage));
    }
}

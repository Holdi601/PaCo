using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PaCo.Server.Data;
using PaCo.Shared;

namespace PaCo.Tests;

/// <summary>Tasks with a code (devices locked until it is typed in), topic codes, the lock alarm, battery level.</summary>
public class TaskAndTopicCodeTests
{
    private static readonly byte[] Key = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();
    private static readonly Guid ChildId = Guid.NewGuid();
    private static readonly DateOnly Day = new(2026, 12, 5);
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TaskCodeEndsTheTaskOnceAndOnlyThatTask()
    {
        var task = new ChildTask { Id = Guid.NewGuid(), Title = "Müll runterbringen", Alarm = true };
        var child = new ChildPolicy { ChildId = ChildId, Task = task };
        var usage = new DayUsage();
        Assert.Equal(BlockReason.TaskOpen, TimeRules.Evaluate(child, usage, Now, TimeZoneInfo.Utc).Reason);

        var code = SpecialCodes.GenerateTask(Key, ChildId, task.Id, 4711);
        // A code of another task (or another child) does nothing.
        Assert.Equal(RedeemOutcome.Wrong, CodeRedeemer.Redeem(Key, child, usage, Day, Now, SpecialCodes.GenerateTask(Key, ChildId, Guid.NewGuid(), 4711)).Outcome);
        Assert.Equal(RedeemOutcome.Wrong, CodeRedeemer.Redeem(Key, child, usage, Day, Now, SpecialCodes.GenerateTask(Key, Guid.NewGuid(), task.Id, 4711)).Outcome);

        var r = CodeRedeemer.Redeem(Key, child, usage, Day, Now, code);
        Assert.Equal(RedeemOutcome.Task, r.Outcome);
        Assert.Equal("Müll runterbringen", r.TaskTitle);
        Assert.True(TimeRules.Evaluate(child, usage, Now, TimeZoneInfo.Utc).Allowed);
        Assert.Equal(RedeemOutcome.AlreadyUsed, CodeRedeemer.Redeem(Key, child, usage, Day, Now, code).Outcome);
        // Without an open task the code means nothing.
        Assert.Equal(RedeemOutcome.Wrong, CodeRedeemer.Redeem(Key, child with { Task = null }, new DayUsage(), Day, Now, code).Outcome);
    }

    [Fact]
    public void TopicCodeOpensOneTopicForAWhile()
    {
        var social = WebTopics.Find("social")!;
        var child = new ChildPolicy { ChildId = ChildId, Web = new WebFilterPolicy { BlockedTopics = ["social", "youtube"] } };
        var usage = new DayUsage();
        Assert.Equal(["social", "youtube"], WebTopics.Blocked(child, usage, Now).Select(t => t.Id));

        var code = SpecialCodes.GenerateTopic(Key, ChildId, Day, social, 30, 7);
        Assert.Equal(RedeemOutcome.Wrong, CodeRedeemer.Redeem(Key, child, usage, Day.AddDays(1), Now, code).Outcome); // only today
        var r = CodeRedeemer.Redeem(Key, child, usage, Day, Now, code);
        Assert.Equal(RedeemOutcome.Topic, r.Outcome);
        Assert.Equal(30, r.Minutes);
        Assert.Equal(["youtube"], WebTopics.Blocked(child, usage, Now.AddMinutes(29)).Select(t => t.Id));
        Assert.Equal(["social", "youtube"], WebTopics.Blocked(child, usage, Now.AddMinutes(31)).Select(t => t.Id));
        Assert.Equal(RedeemOutcome.AlreadyUsed, CodeRedeemer.Redeem(Key, child, usage, Day, Now, code).Outcome);
        // The topic's sites are blocked through the device's web rules.
        var web = WebTopics.Apply(child.Web, WebTopics.Blocked(child, usage, Now.AddMinutes(31)));
        Assert.Contains("tiktok.com", web.BlockedSites);
        Assert.False(web.FamilyDns);
        // A time code is still a time code.
        Assert.Equal(RedeemOutcome.Time, CodeRedeemer.Redeem(Key, child, usage, Day, Now, UnlockCodes.Generate(Key, ChildId, Day, 15, 3)).Outcome);
    }

    [Fact]
    public void AdultContentOpensWithACodeOnlyForAdults()
    {
        var adult = WebTopics.Find(WebTopics.AdultId)!;
        var minor = new ChildPolicy { ChildId = ChildId, Web = new WebFilterPolicy { BlockedTopics = [WebTopics.AdultId] } };
        Assert.True(WebTopics.Apply(minor.Web, WebTopics.Blocked(minor, null, Now)).FamilyDns);
        var code = SpecialCodes.GenerateTopic(Key, ChildId, Day, adult, 60, 1);
        var usage = new DayUsage();
        Assert.Equal(RedeemOutcome.NotAllowed, CodeRedeemer.Redeem(Key, minor, usage, Day, Now, code).Outcome);
        Assert.Single(WebTopics.Blocked(minor, usage, Now));

        var grownUp = minor with { Adult = true };
        Assert.Equal(RedeemOutcome.Topic, CodeRedeemer.Redeem(Key, grownUp, usage, Day, Now, code).Outcome);
        Assert.Empty(WebTopics.Blocked(grownUp, usage, Now));
        Assert.False(WebTopics.Apply(grownUp.Web, WebTopics.Blocked(grownUp, usage, Now)).FamilyDns);
    }

    [Fact]
    public void AlarmOnlyWhenTheParentsWantIt()
    {
        var blocked = new Evaluation { Source = TimeSource.Blocked, Reason = BlockReason.LimitReached, Day = Day };
        Assert.False(AlarmSound.Wanted(new ChildPolicy(), blocked));
        Assert.True(AlarmSound.Wanted(new ChildPolicy { LockAlarm = true }, blocked));
        Assert.False(AlarmSound.Wanted(new ChildPolicy { LockAlarm = true }, blocked with { Source = TimeSource.Regular, Reason = BlockReason.None }));
        var task = blocked with { Reason = BlockReason.TaskOpen };
        Assert.True(AlarmSound.Wanted(new ChildPolicy { Task = new ChildTask { Alarm = true } }, task));
        Assert.False(AlarmSound.Wanted(new ChildPolicy { LockAlarm = true, Task = new ChildTask { Alarm = false } }, task));
        Assert.Equal(44 + AlarmSound.SampleRate * 2 * 2, AlarmSound.Wav().Length);
    }
}

public partial class WebFlowTests
{
    [Fact]
    public async Task TaskLocksUntilItsCodeAndTopicCodesFollowTheRules()
    {
        var (b, fam) = await ParentOfNewFamilyAsync("task-parent@test.local");
        Guid child;
        using (var scope = _f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PaCoDb>();
            var c = new Child { FamilyId = fam, Name = "Tom" };
            c.SetWeb(new WebFilterPolicy { BlockedTopics = ["social", WebTopics.AdultId] });
            db.Children.Add(c);
            await db.SaveChangesAsync();
            child = c.Id;
        }

        // A phone of the child reports its battery.
        var (http, deviceId, pem) = await PairPhoneAsync(b, child);
        var dash = await b.GetStringAsync("/Dashboard");
        var r = await PostFormAsync(b, "/Dashboard?handler=Task", dash, new() { ["child"] = child.ToString(), ["title"] = "Müll runterbringen", ["alarm"] = "true" });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var print = await b.GetStringAsync($"/Children/Task/{child}");
        Assert.Contains("Müll runterbringen", print);
        var code = Regex.Match(print, "<div class=\"code-box\">([0-9-]+)</div>").Groups[1].Value;
        Assert.Matches("^[0-9]{5}-[0-9]{5}$", code);

        // The rules carry the task; the device reports it done → the task ends for all devices.
        var (policy, _) = await SyncAsync(http, pem, new PaCo.Shared.BatteryStatus { Percent = 54, Charging = true });
        Assert.Equal("Müll runterbringen", policy.Task?.Title);
        Assert.True(policy.Task!.Alarm);
        Assert.Contains("Aufgabe: Müll runterbringen", await b.GetStringAsync("/Dashboard"));
        Assert.Contains("Akku 54 % (lädt)", await b.GetStringAsync("/Devices"));
        (policy, _) = await SyncAsync(http, pem, null, [new UsageReport { ChildId = child, Day = DateOnly.FromDateTime(DateTime.UtcNow), TasksDone = [policy.Task!.Id] }]);
        Assert.Null(policy.Task);

        // Topic codes: only for blocked topics; adult content only for people of age.
        dash = await b.GetStringAsync("/Dashboard");
        Assert.Contains("Thema öffnen: Soziale Netzwerke", dash);
        Assert.DoesNotContain("Thema öffnen: Pornografie", dash);
        r = await PostFormAsync(b, "/Dashboard?handler=Code", dash, new() { ["child"] = child.ToString(), ["minutes"] = "30", ["topic"] = "social" });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.Contains("„Soziale Netzwerke“ ist 30 Minuten lang offen", await b.GetStringAsync("/Dashboard"));
        r = await PostFormAsync(b, "/Dashboard?handler=Code", await b.GetStringAsync("/Dashboard"), new() { ["child"] = child.ToString(), ["minutes"] = "30", ["topic"] = WebTopics.AdultId });
        Assert.Contains("nur für volljährige Personen", await b.GetStringAsync("/Dashboard"));
        using (var scope = _f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PaCoDb>();
            var issued = await db.UnlockCodes.IgnoreQueryFilters().Where(u => u.ChildId == child).ToListAsync();
            Assert.Single(issued);
            Assert.Equal("social", issued[0].Topic);
            Assert.InRange(issued[0].Nonce, 1100, 1199);
            var dev = await db.Devices.IgnoreQueryFilters().SingleAsync(d => d.Id == deviceId);
            Assert.Equal(54, dev.BatteryPercent);
        }
    }

    private async Task<(HttpClient Http, Guid DeviceId, string Pem)> PairPhoneAsync(HttpClient parent, Guid child)
    {
        // The phone app as a signed GitHub release would leave it on the server (the setup code needs it).
        Directory.CreateDirectory(Path.Combine(_f.DataDir, "client-updates"));
        await File.WriteAllBytesAsync(Path.Combine(_f.DataDir, "client-updates", "PaCo-Kind-9.9.9.apk"), [1, 2, 3, 4]);
        var devices = await parent.GetStringAsync("/Devices");
        await PostFormAsync(parent, "/Devices?handler=Phone", devices, new() { ["childId"] = child.ToString() });
        devices = await parent.GetStringAsync("/Devices");
        var code = Regex.Match(devices, "<span class=\"code-box\">([^<]+)</span>").Groups[1].Value;
        var http = _f.Https();
        var pair = await http.PostAsJsonAsync(ApiRoutes.Pair, new PairRequest
        {
            PairingCode = code, MachineName = "Pixel", OsVersion = "Android 15 (API 35), Google Pixel",
            Accounts = [new WindowsAccount { Sid = "android", UserName = "Google Pixel" }],
        }, PaCoJson.Options);
        Assert.True(pair.IsSuccessStatusCode, $"{pair.StatusCode} {code}: {await pair.Content.ReadAsStringAsync()}");
        var paired = (await pair.Content.ReadFromJsonAsync<PairResponse>(PaCoJson.Options))!;
        http.DefaultRequestHeaders.Authorization = new("Device", $"{paired.DeviceId}:{paired.DeviceToken}");
        await http.PostAsJsonAsync(ApiRoutes.Assign, new AssignRequest { Assignments = [new AccountAssignment { Sid = "android", ChildId = child }] }, PaCoJson.Options);
        return (http, paired.DeviceId, paired.PolicyPublicKeyPem);
    }

    private static async Task<(ChildPolicy Policy, SyncResponse Resp)> SyncAsync(HttpClient http, string pem, PaCo.Shared.BatteryStatus? battery, IReadOnlyList<UsageReport>? usage = null)
    {
        var resp = await http.PostAsJsonAsync(ApiRoutes.Sync, new SyncRequest
        {
            TimeNonce = "n", ClientUtcNow = DateTimeOffset.UtcNow, OsVersion = "Android 15 (API 35), Google Pixel",
            Accounts = [new WindowsAccount { Sid = "android", UserName = "Google Pixel" }],
            Battery = battery, Usage = usage ?? [],
        }, PaCoJson.Options);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var s = (await resp.Content.ReadFromJsonAsync<SyncResponse>(PaCoJson.Options))!;
        return (PolicySigning.Verify<PolicyDocument>(s.Policy, pem).ChildForSid("android")!, s);
    }
}

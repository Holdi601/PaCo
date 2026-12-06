using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PaCo.Server.Data;
using PaCo.Shared;

namespace PaCo.Tests;

/// <summary>The child's Android phone: setup code with QR, pairing as phone, app approval by the parents, location mode.</summary>
public partial class WebFlowTests
{
    [Fact]
    public async Task PhoneSetupAndNewAppsWaitForTheParents()
    {
        var (b, fam) = await ParentOfNewFamilyAsync("phone-parent@test.local");
        Guid child;
        using (var scope = _f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PaCoDb>();
            var c = new Child { FamilyId = fam, Name = "Lia" };
            db.Children.Add(c);
            await db.SaveChangesAsync();
            child = c.Id;
        }
        // The phone app as a signed GitHub release would leave it on the server.
        Directory.CreateDirectory(Path.Combine(_f.DataDir, "client-updates"));
        await File.WriteAllBytesAsync(Path.Combine(_f.DataDir, "client-updates", "PaCo-Kind-9.9.9.apk"), [1, 2, 3, 4]);

        // Devices page: choose the child → setup QR code, pairing code and the USB script with both built in.
        var devices = await b.GetStringAsync("/Devices");
        Assert.Contains("Handy des Kindes hinzufügen", devices);
        var r = await PostFormAsync(b, "/Devices?handler=Phone", devices, new() { ["childId"] = child.ToString() });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        devices = await b.GetStringAsync("/Devices");
        Assert.Contains("data:image/png;base64,", devices);
        Assert.Contains("Das Handy wird Lia zugeordnet.", devices);
        var code = Regex.Match(devices, "<span class=\"code-box\">([^<]+)</span>").Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(code));
        r = await PostFormAsync(b, "/Devices?handler=PhoneScript", devices, new() { ["code"] = code });
        var script = await r.Content.ReadAsStringAsync();
        Assert.Contains($"[string]$Code = '{code}'", script);
        Assert.Contains("[string]$Server = 'https://localhost'", script);
        // The APK itself is public (the setup wizard downloads it without a login).
        var apk = await _f.Https().GetAsync("/download/paco-kind.apk");
        Assert.Equal(HttpStatusCode.OK, apk.StatusCode);

        // The phone pairs (as phone: location every minute by default) and is assigned to the child.
        var http = _f.Https();
        var pair = await http.PostAsJsonAsync(ApiRoutes.Pair, new PairRequest
        {
            PairingCode = code, MachineName = "Pixel 8", OsVersion = "Android 15 (API 35), Google Pixel 8",
            Accounts = [new WindowsAccount { Sid = "android", UserName = "Google Pixel 8" }],
        }, PaCoJson.Options);
        var paired = (await pair.Content.ReadFromJsonAsync<PairResponse>(PaCoJson.Options))!;
        http.DefaultRequestHeaders.Authorization = new("Device", $"{paired.DeviceId}:{paired.DeviceToken}");
        await http.PostAsJsonAsync(ApiRoutes.Assign, new AssignRequest { Assignments = [new AccountAssignment { Sid = "android", ChildId = child }] }, PaCoJson.Options);

        async Task<(SyncResponse Resp, ChildPolicy Policy)> SyncAsync(params string[] apps)
        {
            var resp = await http.PostAsJsonAsync(ApiRoutes.Sync, new SyncRequest
            {
                TimeNonce = "n", ClientUtcNow = DateTimeOffset.UtcNow, OsVersion = "Android 15 (API 35), Google Pixel 8",
                Accounts = [new WindowsAccount { Sid = "android", UserName = "Google Pixel 8" }],
                InstalledApps = apps.Length == 0 ? null : apps.Select(a => new InstalledApp { Process = a, Name = a.Split('.')[^1] }).ToList(),
            }, PaCoJson.Options);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var s = (await resp.Content.ReadFromJsonAsync<SyncResponse>(PaCoJson.Options))!;
            return (s, PolicySigning.Verify<PolicyDocument>(s.Policy, paired.PolicyPublicKeyPem).ChildForSid("android")!);
        }

        // Apps on the phone at setup are allowed; package names keep their case.
        var (first, p) = await SyncAsync("com.android.chrome", "com.whatsapp", "com.Example.Mixed");
        Assert.Equal(LocationMode.Continuous, first.LocationMode);
        Assert.Equal(["com.Example.Mixed", "com.android.chrome", "com.whatsapp"], p.AllowedPhoneApps);

        // A new app waits for the parents.
        (_, p) = await SyncAsync("com.android.chrome", "com.whatsapp", "com.Example.Mixed", "com.roblox.client");
        Assert.DoesNotContain("com.roblox.client", p.AllowedPhoneApps!);
        var rules = await b.GetStringAsync($"/Children/Edit/{child}");
        Assert.Contains("1 neu", rules);
        var page = await b.GetStringAsync($"/Children/PhoneApps/{child}");
        Assert.Contains("Warten auf deine Erlaubnis", page);
        Assert.Contains("com.roblox.client", page);

        // Allowed with one tap; another app blocked.
        r = await PostFormAsync(b, $"/Children/PhoneApps/{child}?handler=Set", page, new() { ["package"] = "com.roblox.client", ["state"] = "Allowed" });
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        page = await b.GetStringAsync($"/Children/PhoneApps/{child}");
        await PostFormAsync(b, $"/Children/PhoneApps/{child}?handler=Set", page, new() { ["package"] = "com.whatsapp", ["state"] = "Blocked" });
        (_, p) = await SyncAsync();
        Assert.Contains("com.roblox.client", p.AllowedPhoneApps!);
        Assert.DoesNotContain("com.whatsapp", p.AllowedPhoneApps!);

        // "Allow new apps automatically": the next app is allowed right away.
        page = await b.GetStringAsync($"/Children/PhoneApps/{child}");
        await PostFormAsync(b, $"/Children/PhoneApps/{child}?handler=AutoAllow", page, new() { ["autoAllow"] = "true" });
        (_, p) = await SyncAsync("com.android.chrome", "com.whatsapp", "com.Example.Mixed", "com.roblox.client", "org.wikipedia");
        Assert.Contains("org.wikipedia", p.AllowedPhoneApps!);

        // Another family cannot change this child's apps.
        var (other, _) = await ParentOfNewFamilyAsync("phone-other@test.local");
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/Children/PhoneApps/{child}")).StatusCode);

        // Device card shows it as phone (no Windows accounts, link to the apps).
        devices = await b.GetStringAsync("/Devices");
        Assert.Contains("Wem gehört dieses Handy?", devices);
        Assert.Contains($"/Children/PhoneApps/{child}", devices);

        using (var scope = _f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PaCoDb>();
            var dev = await db.Devices.IgnoreQueryFilters().SingleAsync(d => d.Id == paired.DeviceId);
            Assert.True(dev.IsPhone);
            Assert.True(dev.PhoneAppsBaselineDone);
        }
    }
}

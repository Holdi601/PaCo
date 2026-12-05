using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PaCo.Server.Api;
using PaCo.Server.Data;
using PaCo.Server.Services;

namespace PaCo.Tests;

public class ParentAppTests : IClassFixture<PaCoFactory>
{
    private readonly PaCoFactory _f;

    public ParentAppTests(PaCoFactory f) => _f = f;

    private async Task<(Guid Family, string Code)> NewFamilyWithAppCodeAsync()
    {
        using var scope = _f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PaCoDb>();
        var fam = new Family { Name = "Familie Test", UnlockKey = RandomNumberGenerator.GetBytes(32) };
        db.Families.Add(fam);
        var code = Secrets.PairingCode();
        db.ParentApps.Add(new ParentApp
        {
            FamilyId = fam.Id, Name = "wartet", PairCodeHash = Secrets.Sha256Hex(Secrets.NormalizeCode(code)), PairExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(15),
        });
        await db.SaveChangesAsync();
        return (fam.Id, code);
    }

    [Fact]
    public async Task PairedAppReceivesAlarmsAndCodeWorksOnlyOnce()
    {
        var (family, code) = await NewFamilyWithAppCodeAsync();
        var http = _f.Https();

        var resp = await http.PostAsJsonAsync(ParentAppApi.PairRoute, new ParentAppApi.PairRequest(code.ToLowerInvariant(), "Pixel von Mama"));
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var paired = (await resp.Content.ReadFromJsonAsync<ParentAppApi.PairResponse>())!;
        Assert.Equal("Familie Test", paired.FamilyName);

        var again = await http.PostAsJsonAsync(ParentAppApi.PairRoute, new ParentAppApi.PairRequest(code, "Fremdes Handy"));
        Assert.Equal(HttpStatusCode.Unauthorized, again.StatusCode);

        string topic;
        using (var scope = _f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PaCoDb>();
            topic = (await db.Families.IgnoreQueryFilters().SingleAsync(f => f.Id == family)).NtfyTopic!;
        }

        using var req = new HttpRequestMessage(HttpMethod.Get, ParentAppApi.EventsRoute);
        req.Headers.Authorization = new AuthenticationHeaderValue("ParentApp", $"{paired.AppId}:{paired.Token}");
        using var stream = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead);
        Assert.Equal(HttpStatusCode.OK, stream.StatusCode);
        using var reader = new StreamReader(await stream.Content.ReadAsStreamAsync());
        Assert.Equal(": connected", await reader.ReadLineAsync());

        _f.Services.GetRequiredService<Notifier>().Enqueue(new PushMessage(topic, "Alarm", "Lena hat etwas gesucht", 5, "https://localhost/Alerts"));
        string? data = null;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (data is null && await reader.ReadLineAsync(timeout.Token) is { } line)
            if (line.StartsWith("data: ", StringComparison.Ordinal)) data = line[6..];
        var msg = JsonSerializer.Deserialize<AppMessage>(data!, PaCo.Shared.PaCoJson.Options)!;
        Assert.Equal("Alarm", msg.Title);
        Assert.Equal(5, msg.Priority);
    }

    [Fact]
    public async Task RevokedOrWrongTokenIsRejected()
    {
        var (_, code) = await NewFamilyWithAppCodeAsync();
        var http = _f.Https();
        var paired = (await (await http.PostAsJsonAsync(ParentAppApi.PairRoute, new ParentAppApi.PairRequest(code, null))).Content.ReadFromJsonAsync<ParentAppApi.PairResponse>())!;

        async Task<HttpStatusCode> Connect(string token)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, ParentAppApi.EventsRoute);
            req.Headers.Authorization = new AuthenticationHeaderValue("ParentApp", $"{paired.AppId}:{token}");
            using var r = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead);
            return r.StatusCode;
        }

        Assert.Equal(HttpStatusCode.Unauthorized, await Connect(new string('x', 43)));
        using (var scope = _f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PaCoDb>();
            (await db.ParentApps.IgnoreQueryFilters().SingleAsync(a => a.Id == paired.AppId)).Revoked = true;
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Unauthorized, await Connect(paired.Token));
    }
}

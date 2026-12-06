using System.Net;
using System.Net.Http.Json;
using PaCo.Shared;

namespace PaCo.Android;

/// <summary>The device API of the PaCo server – the same endpoints as the Windows client uses.</summary>
internal sealed class Api : IDisposable
{
    public static string Version => typeof(Api).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public static string OsVersion
    {
        get
        {
            var release = global::Android.OS.Build.VERSION.Release;
            var api = (int)global::Android.OS.Build.VERSION.SdkInt;
            var maker = global::Android.OS.Build.Manufacturer;
            var model = global::Android.OS.Build.Model;
            return $"Android {release} (API {api}), {maker} {model}";
        }
    }

    private readonly HttpClient _http;

    public Api(string serverUrl, DeviceSecrets? device = null)
    {
        if (!ServerUrlAllowed(serverUrl)) throw new InvalidOperationException(L.T("Die Serveradresse muss mit https:// beginnen."));
        _http = new HttpClient { BaseAddress = new Uri(serverUrl.TrimEnd('/') + "/"), Timeout = TimeSpan.FromSeconds(30) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd($"PaCo-Android/{Version}");
        _http.DefaultRequestHeaders.AcceptLanguage.ParseAdd(L.Lang);
        if (device is not null) _http.DefaultRequestHeaders.Authorization = new("Device", $"{device.DeviceId}:{device.DeviceToken}");
    }

    /// <summary>https only; debug builds also accept the development PC through "adb reverse" (http://localhost).</summary>
    public static bool ServerUrlAllowed(string url) =>
        url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
#if DEBUG
        || url.StartsWith("http://localhost:", StringComparison.OrdinalIgnoreCase)
#endif
        ;

    public async Task<PairResponse> PairAsync(PairRequest req, CancellationToken ct = default) =>
        await PostAsync<PairRequest, PairResponse>(ApiRoutes.Pair, req, ct);

    public async Task<List<ChildRef>> AssignAsync(AssignRequest req, CancellationToken ct = default) =>
        await PostAsync<AssignRequest, List<ChildRef>>(ApiRoutes.Assign, req, ct);

    public async Task<SyncResponse> SyncAsync(SyncRequest req, CancellationToken ct = default) =>
        await PostAsync<SyncRequest, SyncResponse>(ApiRoutes.Sync, req, ct);

    public async Task UploadDiagnosticsAsync(string text, CancellationToken ct = default)
    {
        using var content = new StringContent(text, System.Text.Encoding.UTF8, "text/plain");
        using var resp = await _http.PostAsync(ApiRoutes.Diagnostics.TrimStart('/'), content, ct);
        await EnsureAsync(resp, ct);
    }

    private async Task<TOut> PostAsync<TIn, TOut>(string route, TIn body, CancellationToken ct)
    {
        using var resp = await _http.PostAsJsonAsync(route.TrimStart('/'), body, PaCoJson.Options, ct);
        await EnsureAsync(resp, ct);
        return (await resp.Content.ReadFromJsonAsync<TOut>(PaCoJson.Options, ct))!;
    }

    private static async Task EnsureAsync(HttpResponseMessage resp, CancellationToken ct)
    {
        if (resp.IsSuccessStatusCode) return;
        string? detail = null;
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            if (doc.RootElement.TryGetProperty("detail", out var d)) detail = d.GetString();
        }
        catch (System.Text.Json.JsonException) { }
        throw new ServerException(resp.StatusCode, detail ?? L.F("Server antwortet mit {0} {1}", (int)resp.StatusCode, resp.ReasonPhrase));
    }

    public void Dispose() => _http.Dispose();
}

internal sealed class ServerException(HttpStatusCode status, string message) : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
}

using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using PaCo.Shared;

namespace PaCo.Server.Services;

/// <summary>
/// PaCo for the child's Android phone (PaCo-Kind.apk). Served by the family's own server, so setting up a phone
/// does not depend on GitHub being reachable (e.g. in China). The Android setup (QR code after a factory reset)
/// downloads it from here and only installs it if the SHA-256 in the QR code matches.
/// </summary>
public sealed class PhoneApp(IOptions<ServerOptions> options)
{
    public const string DownloadRoute = "/download/paco-kind.apk";
    public const string Package = "app.paco.child";
    public const string AdminComponent = "app.paco.child/app.paco.child.AdminReceiver";

    private readonly Lock _gate = new();
    private (string Path, DateTime Write, string Sha)? _cache;

    public string UpdatesDir => Path.Combine(options.Value.DataDir, "client-updates");

    /// <summary>
    /// The newest APK: bundled in the Docker image (version = the image's client/version.txt) or fetched from a
    /// signed GitHub release (client-updates/PaCo-Kind-&lt;version&gt;.apk).
    /// </summary>
    public (string Path, string Version)? Current
    {
        get
        {
            var builds = new List<(string Path, Version V)>();
            var bundled = Path.GetFullPath(options.Value.PhoneAppPath);
            if (File.Exists(bundled))
            {
                var vfile = Path.Combine(Path.GetDirectoryName(bundled)!, "version.txt");
                builds.Add((bundled, File.Exists(vfile) && System.Version.TryParse(File.ReadAllText(vfile).Trim(), out var bv) ? bv : new Version(0, 0, 0)));
            }
            if (Directory.Exists(UpdatesDir))
                foreach (var f in Directory.GetFiles(UpdatesDir, "PaCo-Kind-*.apk"))
                    if (System.Version.TryParse(Path.GetFileNameWithoutExtension(f)["PaCo-Kind-".Length..], out var v)) builds.Add((f, v));
            return builds.Count == 0 ? null : builds.OrderByDescending(b => b.V).Select(b => (b.Path, b.V.ToString(3))).First();
        }
    }

    public string? FilePath => Current?.Path;

    public bool Available => FilePath is not null;

    /// <summary>SHA-256 of the APK, URL-safe Base64 without padding – the format Android's provisioning expects.</summary>
    public string? Checksum
    {
        get
        {
            var path = FilePath;
            if (path is null) return null;
            var write = File.GetLastWriteTimeUtc(path);
            lock (_gate)
            {
                if (_cache is { } c && c.Path == path && c.Write == write) return c.Sha;
                using var f = File.OpenRead(path);
                var sha = Convert.ToBase64String(SHA256.HashData(f)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
                _cache = (path, write, sha);
                return sha;
            }
        }
    }

    /// <summary>
    /// Content of the setup QR code (Android "QR code provisioning" of a fully managed device): where to download
    /// PaCo, its checksum, and – handed to PaCo after setup – server, one-time pairing code and child.
    /// </summary>
    public string ProvisioningJson(string serverUrl, string pairingCode, Guid? childId)
    {
        var extras = new Dictionary<string, string> { ["server"] = serverUrl.TrimEnd('/'), ["code"] = pairingCode };
        if (childId is { } c) extras["child"] = c.ToString();
        var doc = new Dictionary<string, object>
        {
            ["android.app.extra.PROVISIONING_DEVICE_ADMIN_COMPONENT_NAME"] = AdminComponent,
            ["android.app.extra.PROVISIONING_DEVICE_ADMIN_PACKAGE_DOWNLOAD_LOCATION"] = serverUrl.TrimEnd('/') + DownloadRoute,
            ["android.app.extra.PROVISIONING_DEVICE_ADMIN_PACKAGE_CHECKSUM"] = Checksum ?? "",
            ["android.app.extra.PROVISIONING_LEAVE_ALL_SYSTEM_APPS_ENABLED"] = true,
            ["android.app.extra.PROVISIONING_SKIP_ENCRYPTION"] = false,
            ["android.app.extra.PROVISIONING_ADMIN_EXTRAS_BUNDLE"] = extras,
        };
        return System.Text.Json.JsonSerializer.Serialize(doc);
    }

    /// <summary>The USB setup script (tools/android/setup-child-phone.ps1) with server and pairing code filled in.</summary>
    public static byte[] UsbScript(string serverUrl, string pairingCode)
    {
        using var s = typeof(PhoneApp).Assembly.GetManifestResourceStream("PaCo.Server.setup-child-phone.ps1")!;
        using var r = new StreamReader(s);
        // Only characters that cannot break out of the single-quoted PowerShell strings.
        static string Safe(string v) => new(v.Where(c => char.IsLetterOrDigit(c) || c is ':' or '/' or '.' or '-' or '_').ToArray());
        var text = r.ReadToEnd().Replace("__PACO_SERVER__", Safe(serverUrl.TrimEnd('/'))).Replace("__PACO_CODE__", Safe(pairingCode));
        return new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(text);
    }

    public static void Map(WebApplication app)
    {
        app.MapGet(DownloadRoute, (PhoneApp phone) =>
            phone.FilePath is { } p
                ? Results.File(p, "application/vnd.android.package-archive", "PaCo-Kind.apk")
                : Results.NotFound()).AllowAnonymous().RequireRateLimiting(Api.DeviceApi.RateLimitPair);
    }
}

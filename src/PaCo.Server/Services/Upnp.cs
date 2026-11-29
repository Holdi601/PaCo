using System.Net;
using System.Net.Sockets;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace PaCo.Server.Services;

/// <summary>
/// Port forwarding in the home router via UPnP-IGD, so parents do not have to open ports by hand.
/// Run as <c>upnp [--check | --watch] [--port 8790] [--port 8792]</c> – in Docker with the host network (SSDP multicast does not
/// cross Docker's NAT). Also checks whether the connection has its own public IPv4 at all (DS-Lite/CGNAT: no forwarding
/// is possible, whatever the router says).
/// </summary>
public static partial class Upnp
{
    public sealed record Service(Uri ControlUrl, string Type, IPAddress LocalAddress);

    public sealed class UpnpException(int code, string message) : Exception(message)
    {
        public int Code { get; } = code;
    }

    private static readonly string[] ServiceTypes =
    [
        "urn:schemas-upnp-org:service:WANIPConnection:2",
        "urn:schemas-upnp-org:service:WANIPConnection:1",
        "urn:schemas-upnp-org:service:WANPPPConnection:1",
    ];

    public static async Task<int> RunCliAsync(string[] args)
    {
        var watch = args.Contains("--watch");
        var checkOnly = args.Contains("--check");
        var ports = args.Zip(args.Skip(1)).Where(p => p.First == "--port" && int.TryParse(p.Second, out var n) && n is > 0 and < 65536)
            .Select(p => int.Parse(p.Second)).Distinct().ToList();
        if (ports.Count == 0) ports = [8790, 8792];
        while (true)
        {
            var ok = await OnceAsync(ports, checkOnly);
            if (!watch) return ok ? 0 : 1;
            // Mappings are renewed regularly: routers forget them after a restart, and leases run out.
            await Task.Delay(ok ? TimeSpan.FromMinutes(20) : TimeSpan.FromMinutes(5));
        }
    }

    private static async Task<bool> OnceAsync(IReadOnlyList<int> ports, bool checkOnly = false)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        var services = await DiscoverAsync(http, TimeSpan.FromSeconds(4), default);
        if (services.Count == 0)
        {
            Log("Kein Router mit UPnP gefunden. Im Router UPnP einschalten (FRITZ!Box: Heimnetz → Netzwerk → Netzwerkeinstellungen → "
                + "„Statusinformationen über UPnP übertragen“) – oder die Ports von Hand freigeben.");
            return false;
        }
        foreach (var svc in services)
        {
            try
            {
                // Optional: some routers (e.g. Sagemcom) do not answer this – forwarding still works there.
                IPAddress? external = null;
                try { external = await ExternalAddressAsync(http, svc); }
                catch (Exception e) when (e is UpnpException or HttpRequestException or TaskCanceledException or System.Xml.XmlException) { }
                if (external is not null && !IsPublic(external))
                    Log($"Achtung: Der Router hat keine eigene öffentliche IPv4-Adresse ({external}) – vermutlich DS-Lite oder CGNAT. "
                        + "Portfreigaben funktionieren dann nicht. Beim Anbieter eine öffentliche IPv4 anfragen (oft kostenlos) oder einen Tunnel nutzen.");
                if (checkOnly)
                {
                    Log(external is null ? "Router mit UPnP gefunden (seine öffentliche Adresse gibt er nicht an)."
                        : IsPublic(external) ? "Router mit UPnP gefunden, öffentliche IPv4 vorhanden." : "Router mit UPnP gefunden.");
                    return external is null || IsPublic(external);
                }
                foreach (var port in ports)
                    await AddAsync(http, svc, port);
                Log($"Ports {string.Join(", ", ports)} (TCP) sind an {svc.LocalAddress} weitergeleitet.");
                return true;
            }
            catch (UpnpException e) when (e.Code == 606)
            {
                Log("Der Router erlaubt diesem Gerät keine Portfreigaben. FRITZ!Box: Internet → Freigaben → Gerät auswählen → "
                    + "„Selbstständige Portfreigaben für dieses Gerät erlauben“.");
                return false;
            }
            catch (UpnpException e) when (e.Code == 718)
            {
                Log("Der Port ist im Router schon an ein anderes Gerät freigegeben – dort die alte Freigabe löschen.");
                return false;
            }
            catch (Exception e) when (e is UpnpException or HttpRequestException or TaskCanceledException or System.Xml.XmlException)
            {
                Log($"UPnP über {svc.Type.Split(':')[^2]} fehlgeschlagen: {e.Message}");
            }
        }
        return false;
    }

    private static void Log(string text) => Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}");

    /// <summary>SSDP search; returns the WAN connection services of the routers that answered (only from their own address).</summary>
    public static async Task<IReadOnlyList<Service>> DiscoverAsync(HttpClient http, TimeSpan timeout, CancellationToken ct)
    {
        using var udp = new UdpClient(AddressFamily.InterNetwork);
        var group = new IPEndPoint(IPAddress.Parse("239.255.255.250"), 1900);
        foreach (var st in new[] { "urn:schemas-upnp-org:device:InternetGatewayDevice:1", "urn:schemas-upnp-org:device:InternetGatewayDevice:2" })
        {
            var msg = $"M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nMAN: \"ssdp:discover\"\r\nMX: 2\r\nST: {st}\r\n\r\n";
            await udp.SendAsync(Encoding.ASCII.GetBytes(msg), group, ct);
        }
        var result = new List<Service>();
        var seen = new HashSet<string>();
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout);
        while (true)
        {
            UdpReceiveResult r;
            try { r = await udp.ReceiveAsync(cts.Token); }
            catch (OperationCanceledException) { break; }
            var location = Encoding.ASCII.GetString(r.Buffer).Split("\r\n").Select(l => l.Split(':', 2))
                .Where(p => p.Length == 2 && p[0].Trim().Equals("LOCATION", StringComparison.OrdinalIgnoreCase)).Select(p => p[1].Trim()).FirstOrDefault();
            if (location is null || !seen.Add(location) || !Uri.TryCreate(location, UriKind.Absolute, out var loc) || loc.Scheme != "http") continue;
            // The description must come from the device that answered – not from anywhere a packet points to.
            if (!IPAddress.TryParse(loc.Host, out var host) || !host.Equals(r.RemoteEndPoint.Address)) continue;
            try
            {
                var xml = XDocument.Parse(await http.GetStringAsync(loc, ct));
                XNamespace ns = "urn:schemas-upnp-org:device-1-0";
                var baseUrl = Uri.TryCreate(xml.Root?.Element(ns + "URLBase")?.Value, UriKind.Absolute, out var b) ? b : loc;
                var local = LocalAddressTowards(host);
                foreach (var type in ServiceTypes)
                    foreach (var svc in xml.Descendants(ns + "service").Where(s => s.Element(ns + "serviceType")?.Value == type))
                        if (svc.Element(ns + "controlURL")?.Value is { Length: > 0 } control && Uri.TryCreate(baseUrl, control, out var url)
                            && url.Host == loc.Host)
                            result.Add(new Service(url, type, local));
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Xml.XmlException) { }
        }
        return result.DistinctBy(x => x.ControlUrl).ToList();
    }

    private static IPAddress LocalAddressTowards(IPAddress router)
    {
        using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        s.Connect(router, 1900);
        return ((IPEndPoint)s.LocalEndPoint!).Address;
    }

    public static async Task AddAsync(HttpClient http, Service svc, int port)
    {
        async Task Add(int lease) => await SoapAsync(http, svc, "AddPortMapping",
            ("NewRemoteHost", ""), ("NewExternalPort", port.ToString()), ("NewProtocol", "TCP"), ("NewInternalPort", port.ToString()),
            ("NewInternalClient", svc.LocalAddress.ToString()), ("NewEnabled", "1"), ("NewPortMappingDescription", $"PaCo {port}"),
            ("NewLeaseDuration", lease.ToString()));
        try { await Add(7200); }
        catch (UpnpException e) when (e.Code == 725) { await Add(0); } // router only knows permanent mappings
    }

    public static async Task<IPAddress?> ExternalAddressAsync(HttpClient http, Service svc)
    {
        var xml = await SoapAsync(http, svc, "GetExternalIPAddress");
        return IPAddress.TryParse(xml.Descendants().FirstOrDefault(e => e.Name.LocalName == "NewExternalIPAddress")?.Value, out var ip) ? ip : null;
    }

    /// <summary>False for private, CGNAT (100.64/10), link-local and empty addresses.</summary>
    public static bool IsPublic(IPAddress ip)
    {
        var b = ip.GetAddressBytes();
        if (b.Length != 4) return false;
        return !(b[0] is 0 or 10 or 127 || (b[0] == 100 && b[1] is >= 64 and < 128) || (b[0] == 169 && b[1] == 254)
                 || (b[0] == 172 && b[1] is >= 16 and < 32) || (b[0] == 192 && b[1] == 168));
    }

    private static async Task<XDocument> SoapAsync(HttpClient http, Service svc, string action, params (string Name, string Value)[] args)
    {
        var body = "<?xml version=\"1.0\"?><s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" "
            + "s:encodingStyle=\"http://schemas.xmlsoap.org/soap/encoding/\"><s:Body>"
            + $"<u:{action} xmlns:u=\"{svc.Type}\">" + string.Concat(args.Select(a => $"<{a.Name}>{SecurityElement.Escape(a.Value)}</{a.Name}>"))
            + $"</u:{action}></s:Body></s:Envelope>";
        using var req = new HttpRequestMessage(HttpMethod.Post, svc.ControlUrl) { Content = new StringContent(body, Encoding.UTF8, "text/xml") };
        req.Headers.TryAddWithoutValidation("SOAPAction", $"\"{svc.Type}#{action}\"");
        using var res = await http.SendAsync(req);
        var text = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
        {
            var code = ErrorCode().Match(text) is { Success: true } m ? int.Parse(m.Groups[1].Value) : (int)res.StatusCode;
            var desc = ErrorText().Match(text) is { Success: true } d ? d.Groups[1].Value : res.ReasonPhrase ?? "";
            throw new UpnpException(code, $"{action}: Fehler {code} {desc}".Trim());
        }
        return XDocument.Parse(text);
    }

    [GeneratedRegex(@"<errorCode>\s*(\d+)\s*</errorCode>")]
    private static partial Regex ErrorCode();

    [GeneratedRegex(@"<errorDescription>\s*([^<]*)</errorDescription>")]
    private static partial Regex ErrorText();
}

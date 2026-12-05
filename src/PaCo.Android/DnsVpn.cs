using Android.App;
using Android.Content;
using Android.Net;
using Android.OS;
using Java.Net;
using PaCo.Shared;

namespace PaCo.Android;

/// <summary>
/// The phone's web filter: a local VPN that carries nothing but name lookups (DNS). Every app asks PaCo for the address
/// of a site; blocked sites "do not exist", Google, Bing, DuckDuckGo and YouTube answer with their safe variant, and with
/// adult content blocked the answers come from the family filter. All other traffic goes past the VPN as before.
/// Set up as always-on VPN by the device owner (see <see cref="Owner.EnsureFilter"/>) – the child cannot switch it off.
/// </summary>
[Service(Name = "app.paco.child.DnsVpn", Permission = "android.permission.BIND_VPN_SERVICE", Exported = false)]
[IntentFilter(["android.net.VpnService"])]
public sealed class DnsVpn : VpnService
{
    // Addresses inside the VPN: PaCo's own DNS server. Public resolvers are routed in as well, so an app that asks them
    // directly is filtered too (their DNS over HTTPS dies in the VPN – only plain DNS is answered).
    private const string Address4 = "10.111.222.2", Dns4 = "10.111.222.1";
    private const string Address6 = "fd70:6163:6f00::2", Dns6 = "fd70:6163:6f00::1";

    private static readonly string[] PublicDns4 =
    [
        "8.8.8.8", "8.8.4.4", "1.1.1.1", "1.0.0.1", "1.1.1.2", "1.0.0.2", "9.9.9.9", "149.112.112.112", "208.67.222.222",
        "208.67.220.220", "94.140.14.14", "94.140.15.15", "76.76.2.0", "76.76.10.0", "185.228.168.9", "185.228.169.9",
    ];

    private static readonly string[] PublicDns6 =
    [
        "2001:4860:4860::8888", "2001:4860:4860::8844", "2606:4700:4700::1111", "2606:4700:4700::1001", "2620:fe::fe", "2620:fe::9",
    ];

    // Cloudflare for Families (no malware, no adult content) – the same filter the PCs use via DNS over HTTPS.
    private static readonly string[] FamilyUpstream = ["1.1.1.3", "1.0.0.3"];
    private static readonly string[] FallbackUpstream = ["1.1.1.1", "8.8.8.8"];

    private static volatile DnsRules _rules = DnsRules.None;
    private static DnsVpn? _instance;

    /// <summary>The filter is up (the VPN interface exists).</summary>
    public static bool Running => _instance?._tun is not null;

    /// <summary>Lookups of blocked sites and chatbots, for the parents' report (called on a worker thread).</summary>
    public static Action<DnsDecision>? Lookup;

    public static void SetRules(DnsRules rules) => _rules = rules;

    private readonly object _gate = new();
    private ParcelFileDescriptor? _tun;
    private Java.IO.FileOutputStream? _out;
    private Thread? _reader;
    private List<InetAddress> _upstream = [];
    private DateTime _upstreamAt;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        _instance = this;
        Establish();
        return StartCommandResult.Sticky;
    }

    /// <summary>The system takes the VPN away (another VPN app, or PaCo removed as device owner).</summary>
    public override void OnRevoke()
    {
        Log.Warn("Webfilter (VPN) wurde vom System beendet");
        Close();
        base.OnRevoke();
    }

    public override void OnDestroy()
    {
        Close();
        if (_instance == this) _instance = null;
        base.OnDestroy();
    }

    /// <summary>Starts the filter (from the guard, in case the system has not started it yet).</summary>
    public static void Start(Context ctx)
    {
        if (Running) return;
        try { ctx.StartService(new Intent(ctx, typeof(DnsVpn))); }
        catch (Exception ex) { Log.Warn($"Webfilter starten: {ex.Message}"); }
    }

    public static void Stop(Context ctx)
    {
        _instance?.Close();
        try { ctx.StopService(new Intent(ctx, typeof(DnsVpn))); }
        catch (Exception ex) { Log.Warn($"Webfilter beenden: {ex.Message}"); }
    }

    private void Establish()
    {
        lock (_gate)
        {
            if (_tun is not null) return;
            try
            {
                var b = new Builder(this).SetSession("PaCo")!.SetMtu(1500)!
                    .AddAddress(Address4, 32)!.AddDnsServer(Dns4)!.AddRoute(Dns4, 32)!;
                foreach (var ip in PublicDns4) b.AddRoute(ip, 32);
                b.AddAddress(Address6, 128)!.AddDnsServer(Dns6)!.AddRoute(Dns6, 128);
                foreach (var ip in PublicDns6) b.AddRoute(ip, 128);
                b.SetBlocking(true);
                if (Build.VERSION.SdkInt >= BuildVersionCodes.Q) b.SetMetered(false);
                _tun = b.Establish();
            }
            catch (Exception ex)
            {
                Log.Error("Webfilter (VPN) einrichten", ex);
                _tun = null;
            }
            if (_tun is null)
            {
                Log.Warn("Webfilter (VPN) nicht erlaubt – PaCo ist nicht als dauerhaftes VPN eingetragen");
                return;
            }
            _out = new Java.IO.FileOutputStream(_tun.FileDescriptor);
            var input = new Java.IO.FileInputStream(_tun.FileDescriptor);
            var tun = _tun;
            _reader = new Thread(() => ReadLoop(tun, input)) { IsBackground = true, Name = "PaCo-DNS" };
            _reader.Start();
            Log.Info("Webfilter (VPN) läuft");
        }
    }

    private void Close()
    {
        lock (_gate)
        {
            if (_tun is null) return;
            try { _tun.Close(); } catch (Exception ex) { Log.Warn($"Webfilter schließen: {ex.Message}"); }
            _tun = null;
            _out = null;
            Log.Info("Webfilter (VPN) beendet");
        }
    }

    private void ReadLoop(ParcelFileDescriptor tun, Java.IO.FileInputStream input)
    {
        var buf = new byte[32767];
        while (_tun == tun)
        {
            int n;
            try { n = input.Read(buf); }
            catch (Exception) { break; } // interface closed
            if (n <= 0) continue;
            if (!UdpPacket.TryParse(buf.AsSpan(0, n), out var udp) || udp.DestinationPort != 53) continue; // e.g. DoH to 8.8.8.8: dropped
            var payload = buf.AsSpan(udp.PayloadOffset, udp.PayloadLength).ToArray();
            ThreadPool.QueueUserWorkItem(_ => Answer(udp, payload));
        }
    }

    private void Answer(UdpPacket udp, byte[] query)
    {
        try
        {
            if (!DnsMessage.TryReadQuestion(query, out var name, out var type, out var end)) return;
            var rules = _rules;
            var d = rules.Decide(name);
            var reply = d.Verdict switch
            {
                DnsVerdict.Block or DnsVerdict.Bypass => DnsMessage.Empty(query, end, DnsMessage.NxDomain),
                DnsVerdict.Safe => SafeAnswer(query, end, type, d.Target!, rules.Family),
                _ => Forward(query, rules.Family),
            } ?? DnsMessage.Empty(query, end, DnsMessage.ServFail);
            Write(udp.Reply(reply));
            if (d.Verdict == DnsVerdict.Block || d.Chatbot is not null) Lookup?.Invoke(d);
        }
        catch (Exception ex)
        {
            Log.Warn($"DNS-Anfrage: {ex.Message}");
        }
    }

    private void Write(byte[] packet)
    {
        lock (_gate)
        {
            try { _out?.Write(packet); }
            catch (Exception ex) { Log.Warn($"DNS-Antwort: {ex.Message}"); }
        }
    }

    /// <summary>The safe variant's addresses under the asked name (other record types: none, so no hint bypasses it).</summary>
    private byte[]? SafeAnswer(byte[] query, int end, ushort type, string target, bool family)
    {
        if (type is not (DnsMessage.TypeA or DnsMessage.TypeAaaa)) return DnsMessage.Answer(query, end, type, [], 300);
        var response = Forward(DnsMessage.Query((ushort)Random.Shared.Next(65536), target, type), family);
        return response is null ? null : DnsMessage.Answer(query, end, type, DnsMessage.Addresses(response, type), 300);
    }

    /// <summary>Asks the upstream resolvers in turn (sockets protected, so they go past the VPN).</summary>
    private byte[]? Forward(byte[] query, bool family)
    {
        foreach (var server in Upstream(family))
        {
            try
            {
                using var socket = new DatagramSocket();
                if (!Protect(socket)) continue;
                socket.SoTimeout = 2500;
                socket.Send(new DatagramPacket(query, query.Length, server, 53));
                var answer = new DatagramPacket(new byte[4096], 4096);
                socket.Receive(answer);
                // The packet holds its own (Java) copy of the buffer – read the answer from there.
                return answer.GetData()!.AsSpan(answer.Offset, answer.Length).ToArray();
            }
            catch (Exception)
            {
                // no answer from this resolver – next one
            }
        }
        return null;
    }

    /// <summary>
    /// The family filter if adult content is blocked (no fallback – then nothing resolves rather than everything);
    /// otherwise the network's own resolvers (Wi-Fi, mobile), then public ones.
    /// </summary>
    private IEnumerable<InetAddress> Upstream(bool family)
    {
        if (family) return FamilyUpstream.Select(InetAddress.GetByName).OfType<InetAddress>();
        lock (_gate)
        {
            if (DateTime.UtcNow - _upstreamAt > TimeSpan.FromSeconds(30))
            {
                _upstreamAt = DateTime.UtcNow;
                var list = new List<InetAddress>();
                try
                {
                    var cm = (ConnectivityManager)GetSystemService(ConnectivityService)!;
#pragma warning disable CA1422 // GetAllNetworks: still the way to see the networks under a VPN
                    foreach (var n in cm.GetAllNetworks())
#pragma warning restore CA1422
                    {
                        var caps = cm.GetNetworkCapabilities(n);
                        if (caps is null || caps.HasTransport(TransportType.Vpn) || !caps.HasCapability(NetCapability.Internet)) continue;
                        foreach (var dns in cm.GetLinkProperties(n)?.DnsServers ?? [])
                            if (!list.Any(a => a.Equals(dns))) list.Add(dns);
                    }
                }
                catch (Exception ex) { Log.Warn($"DNS-Server des Netzes: {ex.Message}"); }
                list.AddRange(FallbackUpstream.Select(InetAddress.GetByName).OfType<InetAddress>());
                _upstream = list;
            }
            return _upstream;
        }
    }
}

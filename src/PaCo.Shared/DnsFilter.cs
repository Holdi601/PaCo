using System.Buffers.Binary;
using System.Text;

namespace PaCo.Shared;

/// <summary>What the phone's DNS filter does with one name.</summary>
public enum DnsVerdict
{
    /// <summary>Ask the real resolver (the family filter if adult content is blocked).</summary>
    Forward,

    /// <summary>A site the parents blocked: "does not exist".</summary>
    Block,

    /// <summary>A way around the filter (another DNS-over-HTTPS resolver, Firefox's canary name): "does not exist", not reported.</summary>
    Bypass,

    /// <summary>A search engine or YouTube: answered with the addresses of its safe variant (SafeSearch / restricted mode).</summary>
    Safe,
}

/// <param name="Site">For <see cref="DnsVerdict.Block"/>: the parents' entry that matched (what the parents see in reports).</param>
/// <param name="Target">For <see cref="DnsVerdict.Safe"/>: the safe host whose addresses are returned.</param>
/// <param name="Chatbot">An AI chatbot site (for the report, when the parents want to know).</param>
public readonly record struct DnsDecision(DnsVerdict Verdict, string? Site = null, string? Target = null, string? Chatbot = null);

/// <summary>
/// The rules of the phone's DNS filter, made from the same web rules as the PC's browser policies. A name can only be
/// blocked as a whole – entries with a path ("youtube.com/shorts") are left to the browser policies.
/// </summary>
public sealed class DnsRules
{
    public static readonly DnsRules None = new([], family: false, safeSearch: false, youTube: false, AiChatbotMode.Allow);

    private readonly string[] _blocked;

    /// <summary>Upstream is the family filter (no adult content).</summary>
    public bool Family { get; }

    public bool SafeSearch { get; }

    public bool YouTubeRestricted { get; }

    public AiChatbotMode Chatbots { get; }

    /// <summary>Identifies the rules (to notice changes).</summary>
    public string Key { get; }

    private DnsRules(IEnumerable<string> blocked, bool family, bool safeSearch, bool youTube, AiChatbotMode ai)
    {
        _blocked = blocked.Order(StringComparer.Ordinal).ToArray();
        Family = family;
        SafeSearch = safeSearch;
        YouTubeRestricted = youTube;
        Chatbots = ai;
        Key = $"{family}|{safeSearch}|{youTube}|{ai}|{string.Join(",", _blocked)}";
    }

    /// <summary>The rules for <paramref name="web"/> (topics already applied, see <see cref="WebTopics.Apply"/>).</summary>
    public static DnsRules From(WebFilterPolicy web)
    {
        var sites = web.BlockedSites.AsEnumerable();
        if (web.AiChatbots == AiChatbotMode.Block) sites = sites.Concat(PaCo.Shared.AiChatbots.Sites);
        var hosts = sites.Select(HostOnly).OfType<string>().Distinct(StringComparer.Ordinal);
        return new DnsRules(hosts, web.FamilyDns, web.ForceSafeSearch, web.YouTubeRestricted, web.AiChatbots);
    }

    /// <summary>"*.TikTok.com" / "https://tiktok.com/" → "tiktok.com"; entries with a path or wildcards in between → null.</summary>
    public static string? HostOnly(string entry)
    {
        var p = entry.Trim().ToLowerInvariant();
        var scheme = p.IndexOf("://", StringComparison.Ordinal);
        if (scheme >= 0) p = p[(scheme + 3)..];
        var slash = p.IndexOf('/');
        if (slash >= 0)
        {
            if (p[(slash + 1)..].TrimEnd('*').Length > 0) return null; // a single page – only the browser can block that
            p = p[..slash];
        }
        p = p.TrimStart('*', '.');
        if (p.IndexOf(':') is var colon and >= 0) p = p[..colon];
        return p.Length > 0 && p.Contains('.') && !p.Contains('*') ? p : null;
    }

    public DnsDecision Decide(string name)
    {
        var host = name.TrimEnd('.').ToLowerInvariant();
        if (Bypass(host)) return new(DnsVerdict.Bypass);
        foreach (var b in _blocked)
            if (TimeGroups.SiteMatches(host, b)) return new(DnsVerdict.Block, Site: b);
        var chatbot = Chatbots == AiChatbotMode.Report ? PaCo.Shared.AiChatbots.MatchSite(host) : null;
        if (SafeTarget(host) is { } target) return new(DnsVerdict.Safe, Target: target, Chatbot: chatbot);
        return new(DnsVerdict.Forward, Chatbot: chatbot);
    }

    private string? SafeTarget(string host)
    {
        if (SafeSearch)
        {
            if (IsGoogleSearch(host)) return "forcesafesearch.google.com";
            if (host is "bing.com" or "www.bing.com") return "strict.bing.com";
            if (host is "duckduckgo.com" or "www.duckduckgo.com" or "start.duckduckgo.com") return "safe.duckduckgo.com";
        }
        if (YouTubeRestricted && host is "www.youtube.com" or "m.youtube.com" or "youtube.com" or "youtubei.googleapis.com"
                or "youtube.googleapis.com" or "www.youtube-nocookie.com")
            return "restrict.youtube.com";
        return null;
    }

    /// <summary>"google.de", "www.google.com", "www.google.co.uk", "google.com.tr" – the search pages, not Gmail &amp; co.</summary>
    private static bool IsGoogleSearch(string host)
    {
        var h = host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host;
        if (!h.StartsWith("google.", StringComparison.Ordinal)) return false;
        var tld = h["google.".Length..].Split('.');
        return tld.Length switch
        {
            1 => tld[0].Length is >= 2 and <= 3,
            2 => tld[0] is "co" or "com" && tld[1].Length == 2,
            _ => false,
        };
    }

    /// <summary>
    /// Other DNS resolvers a browser or app could use to get around the filter (DNS over HTTPS) and Firefox's canary
    /// name ("does not exist" = the network filters, Firefox then leaves its own DoH off).
    /// </summary>
    public static readonly IReadOnlyList<string> BypassHosts =
    [
        "use-application-dns.net", "dns.google", "dns.google.com", "cloudflare-dns.com", "one.one.one.one", "dns.quad9.net",
        "dns9.quad9.net", "dns10.quad9.net", "dns11.quad9.net", "doh.opendns.com", "doh.familyshield.opendns.com",
        "dns.nextdns.io", "doh.cleanbrowsing.org", "dns.adguard.com", "dns.adguard-dns.com", "family.adguard-dns.com",
        "unfiltered.adguard-dns.com", "doh.mullvad.net", "dns.mullvad.net", "doh.dns.sb", "dns0.eu", "dns.controld.com",
        "freedns.controld.com", "doh.libredns.gr", "dns.alidns.com", "doh.pub", "dns.digitale-gesellschaft.ch",
        "doh.ffmuc.net", "dns.switch.ch", "doh.applied-privacy.net", "dns.twnic.tw", "doh.360.cn", "dns.brave.com",
    ];

    private static bool Bypass(string host) => BypassHosts.Any(b => TimeGroups.SiteMatches(host, b));
}

/// <summary>Reading and writing DNS messages – just what the filter needs (one question, A/AAAA answers).</summary>
public static class DnsMessage
{
    public const ushort TypeA = 1, TypeAaaa = 28;
    public const byte NoError = 0, ServFail = 2, NxDomain = 3;

    /// <summary>The question of a query: name (lower case, without the final dot), type, and where the question ends.</summary>
    public static bool TryReadQuestion(ReadOnlySpan<byte> msg, out string name, out ushort type, out int questionEnd)
    {
        name = "";
        type = 0;
        questionEnd = 0;
        if (msg.Length < 12 || (msg[2] & 0x80) != 0 || BinaryPrimitives.ReadUInt16BigEndian(msg[4..]) != 1) return false;
        var sb = new StringBuilder();
        var i = 12;
        while (true)
        {
            if (i >= msg.Length) return false;
            int len = msg[i++];
            if (len == 0) break;
            if (len > 63 || i + len > msg.Length) return false; // no compression in a question
            if (sb.Length > 0) sb.Append('.');
            for (var k = 0; k < len; k++) sb.Append((char)char.ToLowerInvariant((char)msg[i + k]));
            i += len;
            if (sb.Length > 253) return false;
        }
        if (i + 4 > msg.Length) return false;
        type = BinaryPrimitives.ReadUInt16BigEndian(msg[i..]);
        questionEnd = i + 4;
        name = sb.ToString();
        return true;
    }

    /// <summary>An answer without records (rcode e.g. <see cref="NxDomain"/>), for the query <paramref name="query"/>.</summary>
    public static byte[] Empty(ReadOnlySpan<byte> query, int questionEnd, byte rcode) => Answer(query, questionEnd, 0, [], 0, rcode);

    /// <summary>An answer with <paramref name="records"/> (rdata of type <paramref name="type"/>) for the queried name.</summary>
    public static byte[] Answer(ReadOnlySpan<byte> query, int questionEnd, ushort type, IReadOnlyList<byte[]> records, uint ttl, byte rcode = NoError)
    {
        var size = questionEnd + records.Sum(r => 12 + r.Length);
        var m = new byte[size];
        query[..questionEnd].CopyTo(m);
        m[2] = (byte)(0x80 | (query[2] & 0x79)); // response, same opcode and RD, not authoritative, not truncated
        m[3] = (byte)(0x80 | (rcode & 0x0F)); // recursion available
        BinaryPrimitives.WriteUInt16BigEndian(m.AsSpan(6), (ushort)records.Count);
        BinaryPrimitives.WriteUInt16BigEndian(m.AsSpan(8), 0);
        BinaryPrimitives.WriteUInt16BigEndian(m.AsSpan(10), 0);
        var o = questionEnd;
        foreach (var r in records)
        {
            BinaryPrimitives.WriteUInt16BigEndian(m.AsSpan(o), 0xC00C); // name = the question's name
            BinaryPrimitives.WriteUInt16BigEndian(m.AsSpan(o + 2), type);
            BinaryPrimitives.WriteUInt16BigEndian(m.AsSpan(o + 4), 1); // IN
            BinaryPrimitives.WriteUInt32BigEndian(m.AsSpan(o + 6), ttl);
            BinaryPrimitives.WriteUInt16BigEndian(m.AsSpan(o + 10), (ushort)r.Length);
            r.CopyTo(m, o + 12);
            o += 12 + r.Length;
        }
        return m;
    }

    /// <summary>A recursive query for <paramref name="name"/>.</summary>
    public static byte[] Query(ushort id, string name, ushort type)
    {
        var labels = name.TrimEnd('.').Split('.');
        var m = new byte[12 + labels.Sum(l => l.Length + 1) + 1 + 4];
        BinaryPrimitives.WriteUInt16BigEndian(m, id);
        m[2] = 0x01; // RD
        BinaryPrimitives.WriteUInt16BigEndian(m.AsSpan(4), 1);
        var o = 12;
        foreach (var l in labels)
        {
            m[o++] = (byte)l.Length;
            o += Encoding.ASCII.GetBytes(l, m.AsSpan(o));
        }
        m[o++] = 0;
        BinaryPrimitives.WriteUInt16BigEndian(m.AsSpan(o), type);
        BinaryPrimitives.WriteUInt16BigEndian(m.AsSpan(o + 2), 1);
        return m;
    }

    /// <summary>The rdata of all answer records of <paramref name="type"/> (A or AAAA) in a response.</summary>
    public static List<byte[]> Addresses(ReadOnlySpan<byte> msg, ushort type)
    {
        var result = new List<byte[]>();
        if (msg.Length < 12) return result;
        int qd = BinaryPrimitives.ReadUInt16BigEndian(msg[4..]), an = BinaryPrimitives.ReadUInt16BigEndian(msg[6..]);
        var i = 12;
        for (var q = 0; q < qd; q++)
        {
            if (!SkipName(msg, ref i) || (i += 4) > msg.Length) return result;
        }
        for (var a = 0; a < an; a++)
        {
            if (!SkipName(msg, ref i) || i + 10 > msg.Length) return result;
            var t = BinaryPrimitives.ReadUInt16BigEndian(msg[i..]);
            int len = BinaryPrimitives.ReadUInt16BigEndian(msg[(i + 8)..]);
            i += 10;
            if (i + len > msg.Length) return result;
            if (t == type && len == (type == TypeA ? 4 : 16)) result.Add(msg.Slice(i, len).ToArray());
            i += len;
        }
        return result;
    }

    private static bool SkipName(ReadOnlySpan<byte> msg, ref int i)
    {
        while (i < msg.Length)
        {
            int len = msg[i];
            if ((len & 0xC0) == 0xC0) { i += 2; return i <= msg.Length; }
            i++;
            if (len == 0) return true;
            i += len;
        }
        return false;
    }
}

/// <summary>A UDP datagram inside an IPv4 or IPv6 packet (as read from the VPN interface).</summary>
public readonly record struct UdpPacket(bool V6, byte[] Source, byte[] Destination, ushort SourcePort, ushort DestinationPort, int PayloadOffset, int PayloadLength)
{
    public static bool TryParse(ReadOnlySpan<byte> p, out UdpPacket udp)
    {
        udp = default;
        if (p.Length < 20) return false;
        var version = p[0] >> 4;
        int header;
        bool v6;
        if (version == 4)
        {
            header = (p[0] & 0x0F) * 4;
            // Only UDP, not fragmented.
            if (header < 20 || p[9] != 17 || (BinaryPrimitives.ReadUInt16BigEndian(p[6..]) & 0x3FFF) != 0) return false;
            v6 = false;
        }
        else if (version == 6)
        {
            header = 40;
            if (p[6] != 17) return false; // no extension headers
            v6 = true;
        }
        else return false;
        if (p.Length < header + 8) return false;
        var udpLength = BinaryPrimitives.ReadUInt16BigEndian(p[(header + 4)..]);
        if (udpLength < 8 || header + udpLength > p.Length) return false;
        var addr = v6 ? 16 : 4;
        udp = new UdpPacket(v6,
            p.Slice(v6 ? 8 : 12, addr).ToArray(), p.Slice(v6 ? 24 : 16, addr).ToArray(),
            BinaryPrimitives.ReadUInt16BigEndian(p[header..]), BinaryPrimitives.ReadUInt16BigEndian(p[(header + 2)..]),
            header + 8, udpLength - 8);
        return true;
    }

    /// <summary>The reply to this datagram (addresses and ports swapped) carrying <paramref name="payload"/>.</summary>
    public byte[] Reply(ReadOnlySpan<byte> payload)
    {
        var header = V6 ? 40 : 20;
        var udpLength = 8 + payload.Length;
        var p = new byte[header + udpLength];
        if (V6)
        {
            p[0] = 0x60;
            BinaryPrimitives.WriteUInt16BigEndian(p.AsSpan(4), (ushort)udpLength);
            p[6] = 17;
            p[7] = 64;
            Destination.CopyTo(p, 8);
            Source.CopyTo(p, 24);
        }
        else
        {
            p[0] = 0x45;
            BinaryPrimitives.WriteUInt16BigEndian(p.AsSpan(2), (ushort)p.Length);
            BinaryPrimitives.WriteUInt16BigEndian(p.AsSpan(6), 0x4000); // don't fragment
            p[8] = 64;
            p[9] = 17;
            Destination.CopyTo(p, 12);
            Source.CopyTo(p, 16);
            BinaryPrimitives.WriteUInt16BigEndian(p.AsSpan(10), Checksum(p.AsSpan(0, 20), 0));
        }
        var u = p.AsSpan(header);
        BinaryPrimitives.WriteUInt16BigEndian(u, DestinationPort);
        BinaryPrimitives.WriteUInt16BigEndian(u[2..], SourcePort);
        BinaryPrimitives.WriteUInt16BigEndian(u[4..], (ushort)udpLength);
        payload.CopyTo(u[8..]);
        // Pseudo header: addresses, protocol, UDP length.
        uint pseudo = Sum(Destination) + Sum(Source) + 17u + (uint)udpLength;
        var sum = Checksum(u, pseudo);
        BinaryPrimitives.WriteUInt16BigEndian(u[6..], sum == 0 ? (ushort)0xFFFF : sum);
        return p;
    }

    private static uint Sum(ReadOnlySpan<byte> data)
    {
        uint sum = 0;
        for (var i = 0; i + 1 < data.Length; i += 2) sum += BinaryPrimitives.ReadUInt16BigEndian(data[i..]);
        if (data.Length % 2 == 1) sum += (uint)data[^1] << 8;
        return sum;
    }

    /// <summary>Internet checksum (one's complement of the one's complement sum).</summary>
    public static ushort Checksum(ReadOnlySpan<byte> data, uint initial)
    {
        var sum = initial + Sum(data);
        while (sum >> 16 != 0) sum = (sum & 0xFFFF) + (sum >> 16);
        return (ushort)~sum;
    }
}

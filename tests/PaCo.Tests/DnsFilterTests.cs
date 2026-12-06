using System.Buffers.Binary;
using PaCo.Shared;
using Xunit;

namespace PaCo.Tests;

public class DnsFilterTests
{
    private static DnsRules Rules(params string[] blocked) =>
        DnsRules.From(new WebFilterPolicy { BlockedSites = blocked, ForceSafeSearch = true, YouTubeRestricted = true });

    [Theory]
    [InlineData("tiktok.com", "tiktok.com")]
    [InlineData("*.TikTok.com", "tiktok.com")]
    [InlineData("https://tiktok.com/", "tiktok.com")]
    [InlineData("example.com:8080", "example.com")]
    [InlineData("youtube.com/shorts", null)]
    [InlineData("*", null)]
    [InlineData("localhost", null)]
    public void OnlyWholeSitesBecomeDnsEntries(string entry, string? host) => Assert.Equal(host, DnsRules.HostOnly(entry));

    [Fact]
    public void BlockedSitesAndTheirSubdomainsDoNotResolve()
    {
        var r = Rules("tiktok.com", "youtube.com/shorts");
        Assert.Equal(new DnsDecision(DnsVerdict.Block, Site: "tiktok.com"), r.Decide("www.TikTok.com."));
        Assert.Equal(DnsVerdict.Block, r.Decide("tiktok.com").Verdict);
        Assert.Equal(DnsVerdict.Forward, r.Decide("nottiktok.com").Verdict);
        // A single page cannot be blocked by name – the browser policy does that.
        Assert.Equal(DnsVerdict.Safe, r.Decide("www.youtube.com").Verdict);
    }

    [Fact]
    public void SearchEnginesAndYouTubeAnswerWithTheirSafeVariant()
    {
        var r = Rules();
        Assert.Equal("forcesafesearch.google.com", r.Decide("www.google.de").Target);
        Assert.Equal("forcesafesearch.google.com", r.Decide("google.com").Target);
        Assert.Equal("forcesafesearch.google.com", r.Decide("www.google.co.uk").Target);
        Assert.Equal("forcesafesearch.google.com", r.Decide("www.google.com.tr").Target);
        Assert.Equal(DnsVerdict.Forward, r.Decide("mail.google.com").Verdict);
        Assert.Equal(DnsVerdict.Forward, r.Decide("google.example.org").Verdict);
        Assert.Equal("strict.bing.com", r.Decide("www.bing.com").Target);
        Assert.Equal("safe.duckduckgo.com", r.Decide("duckduckgo.com").Target);
        Assert.Equal("restrict.youtube.com", r.Decide("m.youtube.com").Target);
        Assert.Equal("restrict.youtube.com", r.Decide("youtubei.googleapis.com").Target);

        var off = DnsRules.From(new WebFilterPolicy { ForceSafeSearch = false, YouTubeRestricted = false });
        Assert.Equal(DnsVerdict.Forward, off.Decide("www.google.de").Verdict);
        Assert.Equal(DnsVerdict.Forward, off.Decide("www.youtube.com").Verdict);
    }

    [Fact]
    public void OtherResolversAndFirefoxCanaryAreCutOff()
    {
        var r = DnsRules.None;
        Assert.Equal(DnsVerdict.Bypass, r.Decide("use-application-dns.net").Verdict);
        Assert.Equal(DnsVerdict.Bypass, r.Decide("dns.google").Verdict);
        Assert.Equal(DnsVerdict.Bypass, r.Decide("mozilla.cloudflare-dns.com").Verdict);
        Assert.Equal(DnsVerdict.Forward, r.Decide("wikipedia.org").Verdict);
    }

    [Fact]
    public void TopicsChatbotsAndFamilyFilterFollowTheWebRules()
    {
        var web = WebTopics.Apply(new WebFilterPolicy { AiChatbots = AiChatbotMode.Block }, [WebTopics.Find("adult")!, WebTopics.Find("gambling")!]);
        var r = DnsRules.From(web);
        Assert.True(r.Family);
        Assert.Equal(DnsVerdict.Block, r.Decide("chatgpt.com").Verdict);
        Assert.Contains(WebTopics.Find("gambling")!.Sites, s => DnsRules.HostOnly(s) is { } h && r.Decide(h).Verdict == DnsVerdict.Block);

        var report = DnsRules.From(new WebFilterPolicy { AiChatbots = AiChatbotMode.Report });
        Assert.False(report.Family);
        Assert.Equal(new DnsDecision(DnsVerdict.Forward, Chatbot: "claude.ai"), report.Decide("claude.ai"));
        Assert.Null(DnsRules.From(new WebFilterPolicy { AiChatbots = AiChatbotMode.Allow }).Decide("claude.ai").Chatbot);
        Assert.NotEqual(report.Key, r.Key);
    }

    [Fact]
    public void QueriesAreReadAndAnswered()
    {
        var q = DnsMessage.Query(0x1234, "WWW.Example.COM", DnsMessage.TypeA);
        Assert.True(DnsMessage.TryReadQuestion(q, out var name, out var type, out var end));
        Assert.Equal("www.example.com", name);
        Assert.Equal(DnsMessage.TypeA, type);
        Assert.Equal(q.Length, end);

        var nx = DnsMessage.Empty(q, end, DnsMessage.NxDomain);
        Assert.Equal(0x1234, BinaryPrimitives.ReadUInt16BigEndian(nx));
        Assert.Equal(0x81, nx[2]); // response + RD
        Assert.Equal(0x83, nx[3]); // RA + NXDOMAIN
        Assert.False(DnsMessage.TryReadQuestion(nx, out _, out _, out _)); // a response is no query

        byte[] a1 = [216, 239, 38, 120], a2 = [1, 2, 3, 4];
        var answer = DnsMessage.Answer(q, end, DnsMessage.TypeA, [a1, a2], 300);
        Assert.Equal(2, BinaryPrimitives.ReadUInt16BigEndian(answer.AsSpan(6)));
        var addresses = DnsMessage.Addresses(answer, DnsMessage.TypeA);
        Assert.Equal([a1, a2], addresses);
        Assert.Empty(DnsMessage.Addresses(answer, DnsMessage.TypeAaaa));
    }

    [Fact]
    public void AnswersWithCompressedNamesAndCnamesAreRead()
    {
        // Response for forcesafesearch.google.com: question, a CNAME (compressed name) and an A record.
        var q = DnsMessage.Query(7, "www.google.de", DnsMessage.TypeA);
        var cname = new byte[] { 0xC0, 0x0C, 0, 5, 0, 1, 0, 0, 0, 60, 0, 2, 0xC0, 0x0C };
        var a = new byte[] { 0xC0, 0x0C, 0, 1, 0, 1, 0, 0, 0, 60, 0, 4, 216, 239, 38, 120 };
        var msg = q.Concat(cname).Concat(a).ToArray();
        msg[2] = 0x81;
        msg[3] = 0x80;
        BinaryPrimitives.WriteUInt16BigEndian(msg.AsSpan(6), 2);
        Assert.Equal([new byte[] { 216, 239, 38, 120 }], DnsMessage.Addresses(msg, DnsMessage.TypeA));
        // Cut off in the middle: no crash, just what was complete.
        Assert.Empty(DnsMessage.Addresses(msg.AsSpan(0, msg.Length - 3), DnsMessage.TypeA));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UdpRepliesSwapAddressesAndCarryValidChecksums(bool v6)
    {
        byte[] src = v6 ? [0xfd, 0x70, 0x61, 0x63, 0x6f, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2] : [10, 111, 222, 2];
        byte[] dst = v6 ? [0xfd, 0x70, 0x61, 0x63, 0x6f, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1] : [10, 111, 222, 1];
        var query = DnsMessage.Query(1, "example.com", DnsMessage.TypeA);
        var request = new UdpPacket(v6, dst, src, 53, 40000, 0, 0).Reply(query); // a packet from src:40000 to dst:53
        Assert.True(UdpPacket.TryParse(request, out var udp));
        Assert.Equal((v6, (ushort)40000, (ushort)53), (udp.V6, udp.SourcePort, udp.DestinationPort));
        Assert.Equal(src, udp.Source);
        Assert.Equal(query, request.AsSpan(udp.PayloadOffset, udp.PayloadLength).ToArray());

        var reply = udp.Reply([1, 2, 3]);
        Assert.True(UdpPacket.TryParse(reply, out var back));
        Assert.Equal(dst, back.Source);
        Assert.Equal(src, back.Destination);
        Assert.Equal((ushort)53, back.SourcePort);
        var header = v6 ? 40 : 20;
        if (!v6) Assert.Equal(0, UdpPacket.Checksum(reply.AsSpan(0, 20), 0)); // IPv4 header checksum verifies
        uint pseudo = 0;
        foreach (var addr in new[] { back.Source, back.Destination })
            for (var i = 0; i < addr.Length; i += 2) pseudo += BinaryPrimitives.ReadUInt16BigEndian(addr.AsSpan(i));
        pseudo += 17u + (uint)(reply.Length - header);
        Assert.Equal(0, UdpPacket.Checksum(reply.AsSpan(header), pseudo)); // UDP checksum verifies
    }

    [Fact]
    public void FragmentsAndOtherProtocolsAreIgnored()
    {
        var p = new UdpPacket(false, [10, 0, 0, 1], [10, 0, 0, 2], 53, 1000, 0, 0).Reply([1]);
        p[9] = 6; // TCP
        Assert.False(UdpPacket.TryParse(p, out _));
        p[9] = 17;
        p[6] = 0x20; // more fragments
        Assert.False(UdpPacket.TryParse(p, out _));
        Assert.False(UdpPacket.TryParse(new byte[10], out _));
    }
}

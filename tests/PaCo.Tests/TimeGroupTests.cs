using PaCo.Shared;

namespace PaCo.Tests;

public class TimeGroupTests
{
    private static readonly TimeGroup Videos = new() { Name = "Videos", Kind = TimeGroupKind.Limit, MinutesPerDay = 30, Sites = ["youtube.com"], Apps = ["netflix"] };

    private static readonly TimeGroup Learning = new()
    {
        Name = "Lernen", Kind = TimeGroupKind.Free, Apps = ["anton"], Sites = ["anton.app"],
        AppDescriptions = new Dictionary<string, string> { ["anton"] = "ANTON" },
    };

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=1", "www.youtube.com")]
    [InlineData("youtube.com/watch?v=1", "youtube.com")]
    [InlineData("m.YouTube.com", "m.youtube.com")]
    [InlineData("wie lange darf ich zocken", null)] // a search being typed
    [InlineData("about:blank", null)]
    [InlineData("", null)]
    public void HostFromAddressBar(string text, string? host) => Assert.Equal(host, TimeGroups.HostOf(text));

    [Fact]
    public void SitesMatchSubdomainsButNotLookalikes()
    {
        Assert.Single(TimeGroups.Matching([Videos], "msedge", "Microsoft Edge", "m.youtube.com"));
        Assert.Empty(TimeGroups.Matching([Videos], "msedge", "Microsoft Edge", "notyoutube.com"));
        Assert.Empty(TimeGroups.Matching([Videos], "msedge", "Microsoft Edge", "youtube.com.evil.example"));
    }

    [Fact]
    public void RenamedGameIsNoLearningTimeButLimitsStillApply()
    {
        // Real learning app.
        Assert.Single(TimeGroups.Matching([Learning], "anton", "ANTON", null));
        // A game copied to "anton.exe" keeps its own description → not learning time.
        Assert.Empty(TimeGroups.Matching([Learning], "anton", "Minecraft", null));
        // Limits match by name only – renaming does not escape a limit group either way.
        Assert.Single(TimeGroups.Matching([Videos], "netflix", "Something else", null));
    }

    [Fact]
    public void SecondsLeftCountsOtherPcs()
    {
        var day = new DateOnly(2026, 11, 22);
        var usage = new DayUsage();
        usage.Groups[Videos.Id] = 600;
        var elsewhere = new Dictionary<Guid, Dictionary<DateOnly, long>> { [Videos.Id] = new() { [day] = 900 } };
        Assert.Equal(30 * 60 - 600 - 900, TimeGroups.SecondsLeft(Videos, usage, elsewhere, day));
        usage.Groups[Videos.Id] = 5000;
        Assert.Equal(0, TimeGroups.SecondsLeft(Videos, usage, elsewhere, day));
        Assert.Null(TimeGroups.SecondsLeft(Learning, usage, elsewhere, day)); // learning time has no limit
    }
}

public sealed class WebReportTests
{
    [Theory]
    [InlineData("tiktok.com", null, "tiktok.com", true)]
    [InlineData("www.tiktok.com", null, "tiktok.com", true)]
    [InlineData("nottiktok.com", null, "tiktok.com", false)]
    [InlineData("m.tiktok.com", null, "*.tiktok.com", true)]
    [InlineData("tiktok.com", null, "https://tiktok.com/*", true)]
    [InlineData("example.com", "https://example.com/games/1", "example.com/games", true)]
    [InlineData("example.com", "https://example.com/school", "example.com/games", false)]
    [InlineData("example.com", null, "*", false)]
    public void BlockEntryMatchesLikeTheBrowser(string host, string? url, string pattern, bool expected) =>
        Assert.Equal(expected, TimeGroups.BlockEntryMatches(host, url, pattern));

    [Fact]
    public void KnownChatbotsAreFoundBySite()
    {
        Assert.Equal("chatgpt.com", AiChatbots.MatchSite("chatgpt.com"));
        Assert.Equal("gemini.google.com", AiChatbots.MatchSite("gemini.google.com"));
        Assert.Null(AiChatbots.MatchSite("google.com"));
        Assert.Null(AiChatbots.MatchSite("anton.app"));
        Assert.True(AiChatbots.IsApp("ChatGPT"));
    }
}

public class EmergencyContactTests
{
    [Fact]
    public void Parses_names_and_numbers_and_reports_bad_lines()
    {
        var (c, bad) = EmergencyContacts.Parse("Mama: +49 170 1234567\r\nOma 0711 / 12 34 56\n\nPapa – 0049 (0)151-9876543\n0800 1110111\nNachbarin: keine Ahnung\nMama doppelt: +491701234567");
        Assert.Equal(["Mama", "Oma", "Papa", "0800 1110111".Replace(" ", "")], c.Select(x => x.Name));
        Assert.Equal("+491701234567", c[0].Number);
        Assert.Equal("0711123456", c[1].Number);
        Assert.Equal("+491519876543", c[2].Number);
        Assert.Equal(["Nachbarin: keine Ahnung"], bad);
        Assert.Equal("Mama: +491701234567\nOma: 0711123456\nPapa: +491519876543\n08001110111", EmergencyContacts.Format(c));
    }

    [Theory]
    [InlineData("+49 170 1234567", "0170 1234567", true)]
    [InlineData("+491701234567", "+491701234567", true)]
    [InlineData("0711 1234567", "0170 1234567", false)]
    [InlineData("112", "110", false)]
    public void Same_number_across_national_and_international_format(string a, string b, bool same) =>
        Assert.Equal(same, EmergencyContacts.SameNumber(a, b));
}

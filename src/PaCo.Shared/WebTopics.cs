namespace PaCo.Shared;

/// <summary>A topic the parents can block as a whole (websites, and the matching apps on the phone).</summary>
/// <param name="Id">Stable id stored in the rules.</param>
/// <param name="Number">Digit used in topic codes (1–9) – never change.</param>
/// <param name="Name">German name (catalog key in the shared catalog).</param>
/// <param name="AdultsOnly">Topic codes only for people of age (<see cref="ChildPolicy.Adult"/>).</param>
/// <param name="FamilyDns">Blocked through a family DNS filter, not only by a site list (thousands of sites).</param>
public sealed record WebTopic(string Id, int Number, string Name, IReadOnlyList<string> Sites, IReadOnlyList<string> PhoneApps,
    bool AdultsOnly = false, bool FamilyDns = false);

/// <summary>
/// Topics that can be blocked as a whole. A blocked topic can be opened for a while with a topic code from the parents
/// (e.g. after a task is done) – adult content and gambling only for people of age.
/// </summary>
public static class WebTopics
{
    // i18n-keys:start shared
    private const string Social = "Soziale Netzwerke";
    private const string Video = "Video-Plattformen (außer YouTube)";
    private const string YouTube = "YouTube komplett";
    private const string Games = "Online-Spiele im Browser";
    private const string Gambling = "Glücksspiel";
    private const string Chats = "Anonyme Chats";
    private const string AdultName = "Pornografie und Erwachseneninhalte";
    // i18n-keys:end

    public const string AdultId = "adult";

    /// <summary>Family filter of Cloudflare (blocks adult content and malware) – DNS over HTTPS for the browsers.</summary>
    public const string FamilyDohTemplate = "https://family.cloudflare-dns.com/dns-query";

    /// <summary>The same filter as "Private DNS" (DNS over TLS) for the whole phone.</summary>
    public const string FamilyDotHost = "family.cloudflare-dns.com";

    public static readonly IReadOnlyList<WebTopic> All =
    [
        new("social", 1, Social,
            ["tiktok.com", "instagram.com", "snapchat.com", "facebook.com", "x.com", "twitter.com", "threads.net", "bsky.app"],
            ["com.zhiliaoapp.musically", "com.ss.android.ugc.trill", "com.instagram.android", "com.instagram.barcelona", "com.snapchat.android",
             "com.facebook.katana", "com.facebook.lite", "com.twitter.android", "xyz.blueskyweb.app"]),
        new("video", 2, Video, ["twitch.tv", "kick.com", "dailymotion.com", "vimeo.com"],
            ["tv.twitch.android.app", "com.dailymotion.dailymotion", "com.vimeo.android.videoapp"]),
        new("youtube", 3, YouTube, ["youtube.com", "youtu.be", "youtube-nocookie.com"], ["com.google.android.youtube"]),
        new("games", 4, Games, ["poki.com", "crazygames.com", "miniclip.com", "y8.com", "friv.com", "kizi.com"], []),
        new("gambling", 5, Gambling, ["bet365.com", "tipico.de", "bwin.de", "interwetten.com", "pokerstars.de", "stake.com", "lottoland.com"], [],
            AdultsOnly: true),
        new("chats", 6, Chats, ["omegle.com", "chatroulette.com", "ome.tv", "chathub.cam", "emeraldchat.com"], []),
        // The site list only backs up the family DNS filter (which knows far more sites).
        new(AdultId, 7, AdultName,
            ["pornhub.com", "xvideos.com", "xnxx.com", "xhamster.com", "redtube.com", "youporn.com", "tube8.com", "spankbang.com",
             "eporner.com", "beeg.com", "porn.com", "youjizz.com", "tnaflix.com", "txxx.com", "hqporner.com", "porntrex.com",
             "motherless.com", "onlyfans.com", "fansly.com", "chaturbate.com", "stripchat.com", "bongacams.com", "livejasmin.com",
             "cam4.com", "myfreecams.com", "brazzers.com", "rule34.xxx", "nhentai.net", "e-hentai.org"],
            [], AdultsOnly: true, FamilyDns: true),
    ];

    public static WebTopic? Find(string? id) => All.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.Ordinal));

    public static WebTopic? ByNumber(int number) => All.FirstOrDefault(t => t.Number == number);

    /// <summary>A topic code for this topic may be used by this person.</summary>
    public static bool CodeAllowed(ChildPolicy child, WebTopic topic) => !topic.AdultsOnly || child.Adult;

    /// <summary>The topic is opened by a topic code right now.</summary>
    public static TopicUnlock? OpenUnlock(DayUsage? usage, string topic, DateTimeOffset now) =>
        usage?.TopicUnlocks.Where(u => u.Topic == topic && (u.UntilUtc is null || u.UntilUtc > now))
            .OrderByDescending(u => u.UntilUtc ?? DateTimeOffset.MaxValue).FirstOrDefault();

    /// <summary>Topics blocked right now (blocked by the parents and not opened with a code).</summary>
    public static IReadOnlyList<WebTopic> Blocked(ChildPolicy child, DayUsage? usage, DateTimeOffset now) =>
        child.Paused ? [] : child.Web.BlockedTopics.Select(Find).OfType<WebTopic>()
            .Where(t => OpenUnlock(usage, t.Id, now) is null).ToList();

    /// <summary>The device's web rules with the blocked topics applied (their sites, family DNS for adult content).</summary>
    public static WebFilterPolicy Apply(WebFilterPolicy web, IReadOnlyList<WebTopic> blocked) => blocked.Count == 0 ? web : web with
    {
        BlockedSites = web.BlockedSites.Concat(blocked.SelectMany(t => t.Sites)).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
        FamilyDns = web.FamilyDns || blocked.Any(t => t.FamilyDns),
    };
}

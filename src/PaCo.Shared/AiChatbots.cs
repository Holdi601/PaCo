namespace PaCo.Shared;

/// <summary>How PaCo treats AI chatbots (they can get around content filters and do homework for the child).</summary>
public enum AiChatbotMode
{
    /// <summary>Allowed, but every chatbot used shows up in the parents' report (once per day and chatbot).</summary>
    Report = 0,

    /// <summary>Allowed and not reported (the time still shows in the website statistics).</summary>
    Allow = 1,

    /// <summary>Blocked: the sites in the browser, the desktop apps and the Copilot sidebar in Edge.</summary>
    Block = 2,
}

/// <summary>Known AI chatbots: websites and desktop apps.</summary>
public static class AiChatbots
{
    public static readonly IReadOnlyList<string> Sites =
    [
        "chatgpt.com", "chat.openai.com", "sora.com", "gemini.google.com", "aistudio.google.com", "notebooklm.google.com",
        "claude.ai", "copilot.microsoft.com", "copilot.cloud.microsoft", "perplexity.ai", "chat.deepseek.com", "grok.com",
        "meta.ai", "chat.mistral.ai", "poe.com", "you.com", "phind.com", "duck.ai", "chat.qwen.ai", "kimi.com", "pi.ai",
        "character.ai", "janitorai.com", "replika.com", "talkie-ai.com", "chai.ml", "crushon.ai", "spicychat.ai",
    ];

    /// <summary>Process names (without .exe) of AI desktop apps.</summary>
    public static readonly IReadOnlyList<string> Apps = ["chatgpt", "claude", "perplexity", "copilot", "deepseek"];

    /// <summary>Package names of AI chatbot apps on Android.</summary>
    public static readonly IReadOnlyList<string> PhoneApps =
    [
        "com.openai.chatgpt", "com.anthropic.claude", "com.google.android.apps.bard", "ai.perplexity.app.android",
        "com.deepseek.chat", "com.microsoft.copilot", "ai.x.grok", "ai.character.app", "ai.mistral.chat",
    ];

    public static bool IsPhoneApp(string package) => PhoneApps.Contains(package, StringComparer.OrdinalIgnoreCase);

    /// <summary>The chatbot site <paramref name="host"/> belongs to, or null.</summary>
    public static string? MatchSite(string host) => Sites.FirstOrDefault(s => TimeGroups.SiteMatches(host, s));

    public static bool IsApp(string process) => Apps.Contains(process, StringComparer.OrdinalIgnoreCase);
}

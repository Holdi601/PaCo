using System.Globalization;
using PaCo.Shared.I18n;

namespace PaCo.Android;

/// <summary>
/// Phone UI texts – the same catalog as the Windows client (client.{lang}.json, German source text = key), so the
/// lock screen says the same on PC and phone and every text is translated once for all 39 languages.
/// </summary>
internal static class L
{
    public static readonly Catalog Catalog = new(typeof(L).Assembly, "PaCo.Android.I18n.client");

    /// <summary>Phone language for setup screens; child-facing texts use the child's language from the rules.</summary>
    public static string Lang { get; set; } = Languages.Normalize(CultureInfo.CurrentUICulture.Name);

    public static string T(string german) => Catalog.Get(Lang, german);

    public static string F(string german, params object?[] args) => Catalog.Format(Lang, german, args);

    public static string In(string lang, string german, params object?[] args) =>
        args.Length == 0 ? Catalog.Get(lang, german) : Catalog.Format(lang, german, args);
}

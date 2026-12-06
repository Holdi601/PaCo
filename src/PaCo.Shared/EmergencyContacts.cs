using System.Text.RegularExpressions;

namespace PaCo.Shared;

/// <summary>
/// Someone the child can ALWAYS call or text on the phone – also when the time is used up or a parent locked it.
/// Emergency numbers (112, 110, …) work in addition, they never need to be listed.
/// </summary>
public sealed record EmergencyContact(string Name, string Number);

public static partial class EmergencyContacts
{
    public const int Max = 12;

    /// <summary>
    /// One contact per line, e.g. "Mama: +49 170 1234567" or "Oma 0711 123456". Returns the contacts and the lines that
    /// could not be read (shown to the parent instead of silently dropping a number the child may need).
    /// </summary>
    public static (List<EmergencyContact> Contacts, List<string> Invalid) Parse(string? text)
    {
        var contacts = new List<EmergencyContact>();
        var invalid = new List<string>();
        foreach (var raw in (text ?? "").Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            var m = Line().Match(line);
            var number = m.Success ? NormalizeNumber(m.Groups["num"].Value) : "";
            var name = m.Success ? m.Groups["name"].Value.Trim().TrimEnd(':', ',', ';', '-', '–').Trim() : "";
            if (number.Count(char.IsDigit) < 3 || number.Length > 20 || name.Length > 40)
            {
                invalid.Add(line);
                continue;
            }
            if (contacts.Any(c => c.Number == number)) continue;
            contacts.Add(new EmergencyContact(name.Length > 0 ? name : number, number));
        }
        return (contacts.Take(Max).ToList(), invalid);
    }

    public static string Format(IEnumerable<EmergencyContact> contacts) =>
        string.Join("\n", contacts.Select(c => c.Name == c.Number ? c.Number : $"{c.Name}: {c.Number}"));

    /// <summary>Keeps a leading "+" and the digits; "00" at the start becomes "+"; "+49 (0)170" drops the "(0)".</summary>
    public static string NormalizeNumber(string number)
    {
        var t = number.TrimStart();
        if (t.StartsWith('+') || t.StartsWith("00", StringComparison.Ordinal)) number = number.Replace("(0)", "");
        var digits = new string(number.Where(char.IsDigit).ToArray());
        if (number.TrimStart().StartsWith('+')) return "+" + digits;
        return digits.StartsWith("00", StringComparison.Ordinal) ? "+" + digits[2..] : digits;
    }

    /// <summary>Whether two numbers are the same line, e.g. "+49 170 123" and "0170 123" for a German phone.</summary>
    public static bool SameNumber(string a, string b)
    {
        var x = NormalizeNumber(a);
        var y = NormalizeNumber(b);
        if (x.Length == 0 || y.Length == 0) return false;
        if (x == y) return true;
        // Compare the subscriber part: national numbers drop the trunk "0", international ones add a country code.
        var tx = x.TrimStart('+').TrimStart('0');
        var ty = y.TrimStart('+').TrimStart('0');
        var n = Math.Min(tx.Length, ty.Length);
        return n >= 7 && tx[^n..] == ty[^n..];
    }

    [GeneratedRegex(@"^(?<name>.*?)[\s:,;–-]*(?<num>(?:\+|\(?\d)[\d\s/().-]*\d)\s*$")]
    private static partial Regex Line();
}

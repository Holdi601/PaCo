using Android.Content;
using Android.OS;
using Android.Telephony;

namespace PaCo.Android;

/// <summary>
/// Emergency numbers of the country the phone is in. Android knows them from the SIM and the mobile network
/// (also abroad); the table is only the fallback when there is no SIM/network information.
/// </summary>
internal static class Emergency
{
    /// <summary>Country (ISO 3166, lower case) → (number, label) – police first.</summary>
    private static readonly Dictionary<string, (string Number, string Label)[]> Fallback = new()
    {
        ["jp"] = [("110", "警察"), ("119", "消防・救急")],
        ["cn"] = [("110", "报警"), ("120", "急救"), ("119", "火警")],
        ["tw"] = [("110", "報案"), ("119", "消防・救護")],
        ["hk"] = [("999", "999")],
        ["kr"] = [("112", "경찰"), ("119", "소방・구급")],
        ["de"] = [("110", "Polizei"), ("112", "Feuerwehr / Rettungsdienst")],
        ["gb"] = [("999", "999"), ("112", "112")],
        ["ie"] = [("112", "112"), ("999", "999")],
    };

    public static IReadOnlyList<(string Number, string Label)> Numbers(Context ctx)
    {
        var result = new List<(string, string)>();
        var tm = (TelephonyManager?)ctx.GetSystemService(Context.TelephonyService);
        try
        {
            if (Build.VERSION.SdkInt >= BuildVersionCodes.Q && tm?.EmergencyNumberList is { } lists)
            {
                foreach (var n in lists.Values.SelectMany(l => l))
                {
                    if (n.Number is not { Length: > 0 } number || result.Any(r => r.Item1 == number)) continue;
                    if (number.Length > 4) continue; // carrier-specific long numbers are not useful as a button
                    result.Add((number, number));
                }
            }
        }
        catch (Java.Lang.SecurityException) { }
        if (result.Count > 0) return result.Take(3).ToList();

        var country = (tm?.NetworkCountryIso is { Length: 2 } n2 ? n2 : tm?.SimCountryIso ?? "").ToLowerInvariant();
        return Fallback.TryGetValue(country, out var list) ? list : [("112", "112")]; // 112 works in all of Europe and on GSM phones worldwide
    }

    /// <summary>Opens the phone app with the number filled in – emergency calls always go through the system dialer.</summary>
    public static Intent DialIntent(string number) =>
        new Intent(Intent.ActionDial, global::Android.Net.Uri.Parse("tel:" + number)).AddFlags(ActivityFlags.NewTask);

    /// <summary>Calls a contact directly (PaCo has the call permission as device owner).</summary>
    public static Intent CallIntent(string number) =>
        new Intent(Intent.ActionCall, global::Android.Net.Uri.Parse("tel:" + number)).AddFlags(ActivityFlags.NewTask);

    public static Intent SmsIntent(string number) =>
        new Intent(Intent.ActionSendto, global::Android.Net.Uri.Parse("smsto:" + number)).AddFlags(ActivityFlags.NewTask);
}

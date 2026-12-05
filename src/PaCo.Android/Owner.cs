using Android.App.Admin;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Provider;
using Android.Telecom;
using PaCo.Shared;

namespace PaCo.Android;

/// <summary>What PaCo can do as device owner – protections and pausing apps.</summary>
internal static class Owner
{
    private static Context Ctx => global::Android.App.Application.Context;

    private static DevicePolicyManager Dpm => (DevicePolicyManager)Ctx.GetSystemService(Context.DevicePolicyService)!;

    public static ComponentName Admin => new(Ctx, Java.Lang.Class.FromType(typeof(AdminReceiver)));

    public static bool IsOwner => Dpm.IsDeviceOwnerApp(Ctx.PackageName);

    /// <summary>
    /// Locks the doors a child could use to get rid of PaCo: uninstalling, factory reset, safe mode (starts the
    /// phone without PaCo), other users, changing date/time, installing APKs from outside the store. Applied again on
    /// every start, so nothing stays switched off.
    /// </summary>
    public static void ApplyProtections()
    {
        if (!IsOwner) return;
        var restrictions = new List<string>
        {
            UserManager.DisallowFactoryReset, UserManager.DisallowSafeBoot, UserManager.DisallowAddUser,
            UserManager.DisallowRemoveUser, UserManager.DisallowConfigDateTime, UserManager.DisallowInstallUnknownSources,
            UserManager.DisallowAppsControl,
            // Location stays on, so the parents always see where the phone is (what PaCo records is their choice).
            UserManager.DisallowConfigLocation,
            // The web filter is PaCo's always-on VPN – no other VPN, no switching it off.
            UserManager.DisallowConfigVpn,
        };
        if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
        {
            restrictions.Add(UserManager.DisallowInstallUnknownSourcesGlobally);
            // "Private DNS" is set by PaCo (family filter when adult content is blocked).
            restrictions.Add(UserManager.DisallowConfigPrivateDns);
        }
#if !DEBUG
        // USB debugging would allow removing PaCo from a PC. (Debug builds keep it for development.)
        restrictions.Add(UserManager.DisallowDebuggingFeatures);
#endif
        foreach (var r in restrictions)
        {
            try { Dpm.AddUserRestriction(Admin, r); }
            catch (Exception ex) { Log.Error($"Einschränkung {r}", ex); }
        }
        Dpm.SetUninstallBlocked(Admin, Ctx.PackageName, true);
        Dpm.SetAutoTimeRequired(Admin, true);
        if (Build.VERSION.SdkInt >= BuildVersionCodes.R)
        {
            try { Dpm.SetLocationEnabled(Admin, true); }
            catch (Exception ex) { Log.Warn($"Standort einschalten: {ex.Message}"); }
        }
        // Permissions PaCo needs for itself – granted by the owner, the child cannot take them away.
        foreach (var p in new[] { global::Android.Manifest.Permission.CallPhone, global::Android.Manifest.Permission.ReadPhoneState,
                     global::Android.Manifest.Permission.PostNotifications, global::Android.Manifest.Permission.AccessFineLocation,
                     global::Android.Manifest.Permission.AccessBackgroundLocation })
        {
            try { Dpm.SetPermissionGrantState(Admin, Ctx.PackageName!, p, PermissionGrantState.Granted); }
            catch (Exception ex) { Log.Warn($"Berechtigung {p}: {ex.Message}"); }
        }
    }

    /// <summary>
    /// The parents removed the phone on the website (signed rules say "revoked"): lift every restriction and give up
    /// the device-owner role, so PaCo can be uninstalled like any app. Without this the phone could only be freed by
    /// a factory reset – which PaCo blocks.
    /// </summary>
    public static void Release()
    {
        if (!IsOwner) return;
        Log.Info("Gerät wurde auf der Website entfernt – Geräteverwaltung wird abgegeben");
        foreach (var r in new[]
                 {
                     UserManager.DisallowFactoryReset, UserManager.DisallowSafeBoot, UserManager.DisallowAddUser,
                     UserManager.DisallowRemoveUser, UserManager.DisallowConfigDateTime, UserManager.DisallowInstallUnknownSources,
                     UserManager.DisallowAppsControl, UserManager.DisallowConfigLocation, UserManager.DisallowDebuggingFeatures,
                     UserManager.DisallowInstallUnknownSourcesGlobally, UserManager.DisallowConfigPrivateDns,
                     UserManager.DisallowConfigVpn,
                 })
        {
            try { Dpm.ClearUserRestriction(Admin, r); }
            catch (Exception ex) { Log.Warn($"Einschränkung {r} aufheben: {ex.Message}"); }
        }
        SetFamilyDns(false);
        SetFilter(false);
        SetBrowserPolicies(null);
        try
        {
            Dpm.SetAutoTimeRequired(Admin, false);
            Dpm.SetUninstallBlocked(Admin, Ctx.PackageName, false);
            Dpm.ClearDeviceOwnerApp(Ctx.PackageName);
        }
        catch (Exception ex) { Log.Error("Geräteverwaltung abgeben", ex); }
    }

    private static bool? _familyDns;

    /// <summary>
    /// Adult content blocked: the whole phone resolves names through the family filter ("Private DNS", DNS over TLS) –
    /// every browser and app. Off = Android's default (automatic). Runs in the background (the call may take seconds).
    /// </summary>
    public static void SetFamilyDns(bool on)
    {
        if (!IsOwner || Build.VERSION.SdkInt < BuildVersionCodes.Q || _familyDns == on) return;
        _familyDns = on;
        _ = Task.Run(() =>
        {
            try
            {
                var result = on
                    ? Dpm.SetGlobalPrivateDnsModeSpecifiedHost(Admin, WebTopics.FamilyDotHost)
                    : Dpm.SetGlobalPrivateDnsModeOpportunistic(Admin);
                if ((int)result != 0)
                {
                    Log.Warn($"Privates DNS ({(on ? "Familienfilter" : "automatisch")}): Fehler {result}");
                    _familyDns = null; // try again at the next tick
                }
                else Log.Info(on ? "Familienfilter (privates DNS) eingeschaltet" : "Privates DNS wieder automatisch");
            }
            catch (Exception ex)
            {
                Log.Warn($"Privates DNS: {ex.Message}");
                _familyDns = null;
            }
        });
    }

    private static bool? _filter;

    /// <summary>
    /// The web filter (<see cref="DnsVpn"/>) as always-on VPN: the system starts it at boot and restarts it, and the
    /// child cannot switch it off or set up another VPN (<see cref="UserManager.DisallowConfigVpn"/>). Not in lockdown
    /// mode: the filter only carries name lookups, and lockdown would cut off all other traffic. Should the filter not
    /// run, "Private DNS" keeps adult content out (see <see cref="SetFamilyDns"/>).
    /// </summary>
    public static void SetFilter(bool on)
    {
        if (!IsOwner || _filter == on) return;
        try
        {
            Dpm.SetAlwaysOnVpnPackage(Admin, on ? Ctx.PackageName : null, false);
            _filter = on;
            Log.Info(on ? "Webfilter als dauerhaftes VPN eingetragen" : "Webfilter (dauerhaftes VPN) ausgetragen");
        }
        catch (Exception ex) { Log.Error("Dauerhaftes VPN", ex); }
        if (!on) DnsVpn.Stop(Ctx);
    }

    /// <summary>Browsers that read Chromium policies as managed configuration (set by the device owner).</summary>
    private static readonly string[] ChromiumBrowsers =
        ["com.android.chrome", "com.chrome.beta", "com.chrome.dev", "com.chrome.canary", "com.microsoft.emmx", "com.brave.browser"];

    private static string? _browserKey;

    /// <summary>
    /// The browser rules of the PC for Chrome, Edge and Brave on the phone: blocked sites (also single pages), SafeSearch,
    /// YouTube restricted mode, no incognito tabs, and no DNS over HTTPS of their own (every lookup goes through
    /// PaCo's filter). Null removes them.
    /// </summary>
    public static void SetBrowserPolicies(WebFilterPolicy? web)
    {
        if (!IsOwner) return;
        var key = web is null ? "" : PaCoJson.Serialize(web);
        if (key == _browserKey) return;
        foreach (var pkg in ChromiumBrowsers)
        {
            try { Dpm.SetApplicationRestrictions(Admin, pkg, web is null ? new Bundle() : ChromiumPolicies(web, edge: pkg == "com.microsoft.emmx")); }
            catch (Exception ex) { Log.Warn($"Browser-Regeln {pkg}: {ex.Message}"); }
        }
        _browserKey = key;
        Log.Info(web is null ? "Browser-Regeln entfernt" : $"Browser-Regeln gesetzt ({web.BlockedSites.Count} gesperrte Seiten)");
    }

    private static Bundle ChromiumPolicies(WebFilterPolicy web, bool edge)
    {
        var b = new Bundle();
        var sites = web.BlockedSites.AsEnumerable();
        if (web.AiChatbots == AiChatbotMode.Block) sites = sites.Concat(AiChatbots.Sites);
        var list = sites.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (list.Length > 0) b.PutStringArray("URLBlocklist", list);
        if (web.BlockPrivateBrowsing) b.PutInt(edge ? "InPrivateModeAvailability" : "IncognitoModeAvailability", 1);
        if (web.ForceSafeSearch)
        {
            b.PutBoolean("ForceGoogleSafeSearch", true);
            if (edge) b.PutInt("ForceBingSafeSearch", 2); // strict
        }
        if (web.YouTubeRestricted) b.PutInt("ForceYouTubeRestrict", 2); // strict
        b.PutString("DnsOverHttpsMode", "off");
        if (web.FamilyDns) b.PutInt("SafeSitesFilterBehavior", 1); // the browser's own adult filter on top
        return b;
    }

    /// <summary>
    /// Apps that are NEVER paused, so the child can always reach help: the phone app, the SMS app, contacts, the
    /// alarm clock, the home screen, keyboards, system settings and PaCo itself. Plus what the parents allow always.
    /// </summary>
    public static HashSet<string> NeverPause(IEnumerable<string>? alsoAllowed = null)
    {
        var pm = Ctx.PackageManager!;
        var set = new HashSet<string>(StringComparer.Ordinal) { Ctx.PackageName! , "com.android.settings", "com.android.systemui" };
        var telecom = (TelecomManager?)Ctx.GetSystemService(Context.TelecomService);
        if (telecom?.DefaultDialerPackage is { } dialer) set.Add(dialer);
        if (Telephony.Sms.GetDefaultSmsPackage(Ctx) is { } sms) set.Add(sms);
        foreach (var intent in new[]
                 {
                     new Intent(Intent.ActionDial),
                     new Intent(Intent.ActionMain).AddCategory(Intent.CategoryHome),
                     new Intent(Intent.ActionView, ContactsContract.Contacts.ContentUri),
                     new Intent(Intent.ActionSendto, global::Android.Net.Uri.Parse("smsto:")),
                     // The alarm clock – a paused clock app must never miss the morning alarm.
                     new Intent(global::Android.Provider.AlarmClock.ActionShowAlarms),
                 })
        {
            foreach (var ri in pm.QueryIntentActivities(intent, (PackageInfoFlags)0))
                if (ri.ActivityInfo?.PackageName is { } p) set.Add(p);
        }
        // Keyboards (otherwise no number or SMS can be typed).
        var ime = (global::Android.Views.InputMethods.InputMethodManager?)Ctx.GetSystemService(Context.InputMethodService);
        foreach (var i in ime?.EnabledInputMethodList ?? []) set.Add(i.PackageName!);
        foreach (var a in alsoAllowed ?? []) set.Add(a);
        return set;
    }

    /// <summary>Web browsers: apps that open any web address (blocked sites are only reported while one is in front).</summary>
    public static HashSet<string> Browsers()
    {
        var intent = new Intent(Intent.ActionView, global::Android.Net.Uri.Parse("https://example.com/")).AddCategory(Intent.CategoryBrowsable);
        return Ctx.PackageManager!.QueryIntentActivities(intent, PackageInfoFlags.MatchAll)
            .Select(r => r.ActivityInfo?.PackageName).OfType<string>().ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>Apps with an icon on the home screen (what a child can open).</summary>
    public static Dictionary<string, string> LaunchableApps()
    {
        var pm = Ctx.PackageManager!;
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var ri in pm.QueryIntentActivities(new Intent(Intent.ActionMain).AddCategory(Intent.CategoryLauncher), (PackageInfoFlags)0))
        {
            var p = ri.ActivityInfo?.PackageName;
            if (p is null || result.ContainsKey(p)) continue;
            result[p] = ri.LoadLabel(pm)?.ToString() ?? p;
        }
        return result;
    }

    /// <summary>Pauses exactly <paramref name="pause"/> and un-pauses every other app PaCo paused before.</summary>
    public static void SetPaused(ISet<string> pause, ISet<string> pausedBefore)
    {
        if (!IsOwner) return;
        var resume = pausedBefore.Where(p => !pause.Contains(p)).ToArray();
        if (resume.Length > 0) Dpm.SetPackagesSuspended(Admin, resume, false);
        var add = pause.Where(p => !pausedBefore.Contains(p)).ToArray();
        if (add.Length == 0) return;
        var failed = Dpm.SetPackagesSuspended(Admin, add, true) ?? [];
        if (failed.Length > 0) Log.Warn($"Nicht pausierbar: {string.Join(", ", failed)}");
    }
}

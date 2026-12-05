# PaCo for the child's Android phone

.NET for Android (`net10.0-android`), so time rules, unlock codes, signed policies, alarm keywords and all exercises
come from `PaCo.Shared` – the same code as on the Windows PCs. The phone is just another device of the family on the
same server API (`/api/device/*`): pairing code from the website, signed policy, usage reports, events.

## Why device owner

PaCo runs as **device owner** (Android Enterprise "fully managed device", without Google's management server). Only
this mode lets an app reliably:

- prevent its own uninstallation, factory reset, safe mode, new users and changes of date/time,
- pause apps (`setPackagesSuspended`) when time is up or an app is blocked,
- grant itself the permissions it needs (location, phone) and set an always-on VPN for the web filter,
- configure browsers (Chrome managed configuration: SafeSearch, no incognito, no own secure DNS).

Setup (once), both started on the PaCo website under "Geräte" → "Handy des Kindes hinzufügen":

- **QR code** (recommended, after a factory reset): tap the welcome screen six times, scan the code. Android downloads
  `PaCo-Kind.apk` from the family's own server (`/download/paco-kind.apk`, checked against the SHA-256 in the code),
  asks PaCo for the mode (`ProvisioningModeActivity`: fully managed) and hands over server, one-time pairing code and
  child (`PROVISIONING_ADMIN_EXTRAS_BUNDLE`). PaCo then connects and assigns itself without anyone typing.
- **USB** (no reset): the website hands out `PaCo-Handy-USB.ps1` (= `tools/android/setup-child-phone.ps1` with server
  and code filled in): installs PaCo, grants usage access, opens PaCo with server and code, then `dpm
  set-device-owner`. Android requires that no account (Google …) is on the phone at that moment.

Removing the phone on the website lifts every restriction and gives up the device-owner role (`Owner.Release`), so
PaCo can then be uninstalled like any app.

## Apps need the parents' approval

The apps on the phone at setup are allowed. Every app installed later (Play Store or any other store) is paused at
once (`PACKAGE_ADDED`) and the parents get a push message; they allow or block it on the website ("Handy-Apps" on
the child's rules page). The signed rules carry the allowed packages (`AllowedPhoneApps`); everything else with an
icon stays paused – except the always-reachable apps below. APK files from other sources cannot be installed at all
(`DISALLOW_INSTALL_UNKNOWN_SOURCES`). Optional per child: allow new store apps automatically (notice only).

## Time groups and learning apps

The child's time groups from the website apply on the phone too (package names stand in for program names; pick them
from the app list in the group). A **limited group** (e.g. games 1 h a day, summed with the child's PCs) pauses its
apps when the time is used up. Apps in a **learning group** use up no phone time while the day's learning time
lasts; the app's name stands in for the program description, so only the app the parents picked counts. If the
parents allow learning after the time is up, the lock screen lists the learning apps with a button each – everything
else stays paused until the learning time is used up. Apps blocked on the website are paused if installed.
Warnings come as notifications 5 and 1 minute before the end of the phone time, a group's time or the learning time.

## Tasks, alarm, topics and battery

- **Tasks**: while the parents' task is open, the phone shows the lock screen (reason "task open"). The task's code
  (entered in the PaCo app) is reported as `TasksDone`; the server ends the task and frees every device.
- **Alarm**: if the parents chose it, the phone plays a siren 30 seconds after the lock if the screen stays on – on
  the alarm channel (`USAGE_ALARM`), with the alarm volume put back to the maximum every tick and restored afterwards.
  Never during a call, while ringing or while a learning app is in use. A "total silence" Do Not Disturb mode may
  still mute it.
- **Topics**: the apps of blocked topics are paused and their sites blocked (web filter below). A topic code opens the
  topic (apps, sites, family filter) until its time is over.
- **Battery**: level and charging state go to the server with every sync.

## Web filter

The same web rules as on the PCs (blocked sites, topics, SafeSearch, YouTube restricted mode, AI chatbots, sites of
time groups whose time is used up), in two layers:

- **DNS filter for every app** (`DnsVpn`): a local VPN that carries nothing but name lookups – all other traffic goes
  past it as before. PaCo is the **always-on VPN** set by the device owner, so it starts at boot and the child cannot
  switch it off or set up another VPN (`DISALLOW_CONFIG_VPN`). Blocked sites "do not exist"; Google, Bing, DuckDuckGo
  and YouTube answer with their safe variant (`forcesafesearch.google.com`, `restrict.youtube.com`, …). With adult
  content blocked, every lookup goes to Cloudflare for Families (`1.1.1.3`), without fallback. Other resolvers are cut
  off: known DNS-over-HTTPS names do not resolve, public resolver addresses (8.8.8.8, 1.1.1.1, …) are routed into the
  VPN where only plain DNS is answered, and Firefox's canary name tells it to leave its own DoH off. Not in lockdown
  mode – that would cut off all non-DNS traffic; if the filter ever does not run, Private DNS with the family filter
  stands in for adult content.
- **Browser policies** (managed configuration for Chrome, Edge and Brave): the blocklist incl. single pages
  (`youtube.com/shorts`), SafeSearch, YouTube restricted mode, no incognito tabs, no DNS over HTTPS of their own, and
  Chrome's own adult filter when adult content is blocked. Chrome shows its "blocked by your administrator" page.
- **Reports**: a lookup of a blocked site while a browser is in front is reported like on the PC ("Gesperrte Website
  aufgerufen", at most every 10 minutes per site); AI chatbots once a day (sites and the known chatbot apps, which
  are paused if the parents block chatbots).

Not covered: apps with their own encrypted DNS to unlisted servers or by IP address, and VPN/proxy apps – the latter
need the parents' approval like every app.

## Keyword alarms

The parents' alarm keywords (self-harm, bullying, grooming, own words) are checked on the phone like on the PC –
locally, only a hit with a short snippet goes to the server, with the help hint for the child on self-harm words:

- **Notifications** (`ChatListener`): the text of incoming notifications – chat messages (WhatsApp, Signal, SMS, …),
  including the messages of grouped chat notifications. Always on while alarms are on.
- **Screen text** (`ScreenText`, an accessibility service): the visible text of the app in front and what the child
  types (searches, messages), every 8 seconds at most while something changes; password fields are skipped. Only when
  the parents switch on "Auch sichtbaren Text im aktiven Fenster prüfen".

Android lets no app – not even the device owner – grant these two to itself. The USB setup script grants both via
adb; on the QR path the parents tap them on once (PaCo shows the buttons "für die Eltern" on its screen; Android 13+
may first need "Eingeschränkte Einstellungen zulassen" in PaCo's app info). If one is off later, the parents get an
"Alarm-Prüfung aus" warning once a day.

## Exercises

The same exercises as on the PC (same topics, levels, rules and texts): when the day's time is used up – or "erst
üben" opens the day – the lock screen shows a big "★ Übung" button. Words to tap appear as a row of buttons,
choices as radio buttons/checkboxes, other answers as input fields. A passed block adds the parents' minutes (also
stopping the lock alarm), the results go to the website's learning overview; languages without own generators use the
translated exercise bank from the server.

## Location

Phones report their position **every minute** (mode "Dauerhaft", the default for phones; "Jetzt orten" and "Aus" as
on the PCs). Location stays switched on (`DISALLOW_CONFIG_LOCATION`); the website's map thins the points.

## Always reachable in an emergency (non-negotiable)

However limited the phone is, the child can **always** reach help:

- the phone app (dialer) and the SMS app are never paused; emergency numbers work in every state,
- the parents' **emergency contacts** (website: child → "Im Notfall immer erreichbar") are on the PaCo lock screen
  as call and SMS buttons,
- incoming calls are never blocked.

## Milestones

1. **Foundation** (done): device owner + protections, QR and USB setup, pairing and sync, time counting from app
   usage, time rules, pausing all apps except the always-allowed ones when time is up, lock screen with time left,
   unlock codes and emergency contacts, location every minute, new apps wait for the parents' approval.
2. **Apps** (done): time groups with daily limits, learning apps (also after the time is up), blocked apps, warnings.
3. **Web filter** (done): local DNS filter as always-on VPN (blocked sites, adult content via a family DNS resolver,
   SafeSearch), browser policies for Chrome/Edge/Brave, blocked-site and chatbot reports.
4. **Alarms and exercises** (done): keyword alarms from notifications (chats) and screen text, warning when the
   access is off, exercises on the phone for extra time.

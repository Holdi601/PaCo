<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Security Concept

PaCo assumes two adversaries: **attackers from the internet** (the server is publicly accessible) and
**the child at the PC** (standard Windows account, technically curious, physical access to the PC).

## Server

| Measure | Implementation |
|---|---|
| Transport | HTTPS only (own Kestrel-TLS with Let's Encrypt certificate, automatic reload upon renewal), HSTS |
| Login | ASP.NET Core Identity, PBKDF2 password hashes, password ≥ 12 characters |
| 2FA | TOTP (RFC 6238, e.g. Google Authenticator), **mandatory** for all accounts, 8 emergency codes |
| Brute-force | Account lockout after 5 failed attempts (15 min), IP rate limiting on login pages and device API |
| Accounts | No self-registration. Accounts are created only via CLI (super-admin) or invitation link (7 days, one-time use). |
| Sessions | Cookies `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; anti-forgery token for all forms; “sign out everywhere” |
| Tenant isolation | Global EF Core query filter on `FamilyId` for **every** family table (default: nothing visible), plus write protection in `SaveChanges`, with tests |
| Browser protection | Strict Content Security Policy (no inline scripts), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Devices | Own random token per device (256 bits), only the SHA-256 hash is stored. Pairing code one-time use, valid for 24 h. |
| Container | Runs as non-root, read-only filesystem, `no-new-privileges`, all capabilities removed |

## Alerts, Screenshots, Push

| Topic | Implementation |
|---|---|
| Data minimisation | Keywords are checked **on the device** (PC, phone). Only matches with a maximum 300-character excerpt go to the server, never entire chats. There is no keylogger: what is typed on the phone is only seen by the PaCo accessibility service (if the parents switch on "also check visible text in the active window"), checked in memory and discarded; password fields are skipped. |
| Switching off the alarm check on the phone | The child can switch off notification access and the accessibility service in the settings (Android lets no app prevent that). PaCo checks this every minute and tells the parents "alarm check off" once a day. |
| Screenshots | Only upon explicit click by parents. They are stored **encrypted** outside of `wwwroot` using ASP.NET Data Protection and deleted after the time the family chose (default 7 days, see “Family → Privacy”). Retrieval only works via a logged-in page with family filter: A foreign or guessed ID results in “not found”. |
| IDs | Random GUIDs (122 bits). Even a known ID grants no access (family filter, tested). |
| Upload | Devices can only upload to open requests from their own family for their own child, JPEG only, max. 6 MB. |
| Push | Own ntfy server: anonymous read-only, sending only with PaCo's token. The topic per family is secret (128 bits) and can be rotated. iPhone wake-up calls via ntfy.sh contain no content. |

## Children's PC

| Child attack | Countermeasure |
|---|---|
| Terminate program (Task Manager) | The service and session agent run as **SYSTEM**; a standard account cannot terminate them. The service restarts automatically after a crash. |
| Stop / uninstall service | Requires administrator rights. Upon uninstallation, parents are notified. If a PC does not log on at all (e.g., PaCo is switched off), parents receive a push notification after a configurable number of days (default 7, per device), and another one as soon as it returns. If the PC is on the server's network, the optional home network guardian detects within 15 minutes that the PC is powered on but PaCo is silent. |
| Edit rules file | The folder `C:\ProgramData\PaCo` is readable only by SYSTEM/administrators. Rules are additionally **signed by the server** (ECDSA P-256); manipulated or foreign rules are rejected. |
| Copy device data | `device.bin` is encrypted and bound to this PC using DPAPI. |
| Disconnect from internet | Rules remain valid **offline**. Time is counted locally and reported later. Offline, there is **no** additional time, except via a parental unlock code. |
| Adjust clock / timezone | Standard accounts are not allowed to set the clock. The timezone is ignored (the family's timezone applies). Clocks set back are reported; online, server time is used. |
| Wrong server (DNS-/hosts redirection, own proxy, "placeholder server" with more time) | The connection uses TLS with standard certificate validation; the server address is protected in `C:\ProgramData\PaCo`, and the hosts file can only be changed by admins. Additionally: rules, extra time, and updates are **signed with the server key** stored during pairing, and even the **server time** counts only if signed, bound to the device and a random number (nonce) of the respective request – a wrong server cannot forge rules or time, nor replay old responses. Unsigned time is discarded and reported to parents. |
| Guess unlock code | 100,000 possibilities; after 5 failed attempts, an exponential lockout up to 60 min. Codes are valid for only one child, one day, and once. |
| Get around the phone's web filter (other DNS, VPN app, DNS over HTTPS) | The filter is the device owner's always-on VPN; the child may not set up or switch off a VPN (`DISALLOW_CONFIG_VPN`) nor set Private DNS. Public DNS servers are routed into the filter, known DNS-over-HTTPS services do not resolve, Chrome/Edge/Brave may not use DoH of their own. New apps (VPN apps too) need the parents' OK. Not covered: apps with their own encrypted DNS to unknown servers. |
| Fake a task or topic code, or silence the alarm | Task and topic codes use the same per-child key (HMAC) as unlock codes and work only once; a topic code opens only its topic, pornography and gambling only for profiles marked of age. The alarm sound is played by the session agent running as SYSTEM, which puts every speaker back to full volume every 2 seconds; on the phone it uses the alarm channel. The family DNS filter sits in the browser policies (only admins can change them) or in Private DNS, which the child may not change. |
| Bypass lock screen (Alt+Tab, Win key, Task Manager) | The lock screen runs on its **own Windows desktop**. The child's programs are not accessible there, and a guardian switches back immediately. |
| Sabotage session agent | If the lock screen cannot be displayed, the child is **logged off** (fail closed). |
| Safe mode (e.g., Shift + Restart → Troubleshoot → Startup Settings, works without admin password) | The service is registered for safe mode (with and without network) and locks there just as well – tested in a test VM. Parents are notified that the PC started in safe mode. |
| System tools (Registry Editor, Command Prompt, PowerShell, Script Hosts, winget) | Windows user policies in the child's account (as in Group Policy Editor): `DisableRegistryTools`, `DisableCMD` (batch files continue to run), PowerShell scripts disabled, Windows Script Host disabled, plus `DisallowRun` with all blocked programs – Windows refuses to start them with a message. Whatever still starts is terminated by PaCo. Each tool can be individually blocked and unblocked on the website; the corresponding policy follows automatically. The keys are read-only for the child; PaCo removes exactly its values again when the account is no longer a child account or when PaCo is uninstalled. |
| Install apps yourself (Microsoft Store, winget) | The Store and winget are blocked by default (can be disabled per child on the website). The Windows policy "Disable Store" only works in Enterprise/Education editions, so PaCo blocks the Store app itself. |
| Rename blocked program | Additionally, the original filename is checked from the version information of the Exe. |
| Different browser / incognito mode | Browser policies for Edge, Chrome and Firefox (blocklists, SafeSearch, no InPrivate). Other browsers can be blocked. The registry keys are read-only for the child. |
| Multiple accounts / user switching | Each session is monitored individually. New Windows accounts appear on the website. |

## Security audit (November 2026)

A pentest of the server (website, accounts, family separation, device interface) and a hardening check of the
Windows client revealed no critical vulnerabilities; family separation, CSRF protection, XSS protection and security headers withstood
all tests. Fixed issues included, among others:

- The client's native libraries are unpacked into the protected `C:\ProgramData\PaCo\bundle` instead of the world-writable `C:\Windows\Temp` (previously, DLL injection into a SYSTEM process would have been possible).
- Lock screen on a desktop with a random name, accessible only to SYSTEM; the service requires confirmation,
  otherwise the child is logged off. If the connection drops during the lock, the child is also logged off.
- Data folder: created anew during initial installation and cleaned up at every start (foreign owners, own
  permissions, shortcuts). Updates: no following of shortcuts, limited size, file locked until start.
- Signed documents have a type (rules, update, time) and cannot be swapped between each other.
- Unlock codes: key per child instead of per family; a PC receives only the keys for its children.
- Server: device templates are accepted only as known texts with simple placeholders (previously they could
  bring down pages), quantity limits and retention periods for device data, authenticator codes valid only once,
  sessions server-side (logging out really ends them), no inferences about existing accounts, push to the family
  when the server operator invites someone or creates an access link, device authentication before reading data.
- Regularly: CodeQL analysis and checking for vulnerable packages (GitHub Actions, weekly), Dependabot.

Also implemented (November 2026):

- **Release signature** with an offline key (only on the developer PC); the server only accepts signed releases.
- **Encrypted secrets**: 2FA keys, emergency codes, family keys and signing keys are stored only
  encrypted; the keyring is encrypted with the master key from `.env` (not in the data folder).
  Passwords are anyway stored only as irreversible hashes – even the server operator cannot read them.
- **Re-entry of password** before new emergency codes or re-setting up the authenticator app.
- The super-admin can reset **only the password**, **only the 2FA** or **both**. A password link never opens
  the account alone (the 2FA remains required); the family receives a push message in each case.
- **Encrypted nightly backup** to a second NAS (see docs/operations.md).

## Known limitations

- **Physical access with admin or BIOS knowledge** (booting from USB, advancing the BIOS clock) can circumvent any
  software solution. Therefore, a BIOS password and a secret admin password are required.
- **Learning time** recognises learning apps by program name and program description, learning websites by the browser's
  address bar. Anyone who deliberately rewrites the program description of a game could disguise it as a learning app.
- **Learning mode**: PaCo closes only programs with windows that belong to the child account, plus known music and
  audiobook players in the system tray and all browsers once at start-up. An unknown player that continues playing
  in the background without a window would not be detected. Firefox applies 'learning pages only' only after a restart
  (which PaCo triggers when starting learning mode). Individual pages are recognised by PaCo via the address bar; if a page internally switches to
  other content (e.g. another YouTube video), the tab is closed.
- **Multiple PCs offline simultaneously**: Each PC knows the usage of others only up to the last contact.
- **Web filters** work in Edge, Chrome and Firefox. For a network-wide filter (all devices, including phones) you can
  additionally run a DNS filter like AdGuard Home.
- **Deliberately not blocked**, so that the PC remains usable: Task Manager, Settings/Control Panel, Run dialog and programs in the user folder (AppLocker/software restriction would block games like Roblox, Minecraft or Discord). A child can only terminate their own programs with the Task Manager, not PaCo.
- The installer is not code-signed, therefore Windows SmartScreen shows a warning.

## Reporting security vulnerabilities

Please do not report publicly as an issue, but directly to the operator of the repository.

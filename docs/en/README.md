<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Self-hosted parental control for Windows

**➡ Project website with images and setup guide: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo limits children's **screen time** on Windows PCs, filters **websites and programs**, and shows parents
**live** who is currently using the PC and for how long. The server runs on your own home server (Docker). There is no cloud and
no subscription, and children's data never leaves your own network.

> Created as a replacement for Microsoft Family Safety, which kept stopping enforcing time limits after a few weeks in our case.

## Features

**For parents (web interface, also on mobile)**
- Overview per child: used today, remaining time, *currently at PC*, current program, status per device (online/offline)
- One tap for **+15 / +30 / +60 minutes** or “unlimited today”. If the PC is online, this takes effect within seconds.
- **Lock now** (individually or all children)
- **Unlock codes** (e.g. “30 minutes”). They work even if the child's PC is **offline**, and apply only
to that child, only today, and only once.
  A code is entered on the lock screen, via the PaCo icon in the notification area ("Enter code …") or in the PaCo
  app on the phone.
- **Tasks with a code** (e.g. "take out the rubbish"): all of the child's devices stay locked until the task's code is
  entered. Print the code and hang it up where the task is done; it works only once. Parents see right away on which
  device the task was reported done.
- **Alarm while locked** (optional, per child or per task): if a locked device stays on and is used for 30 seconds,
  PaCo plays an unpleasant sound – PC and phone are set to full volume for it, turning it down does not help. It stops
  once the code is entered, an exercise is solved or time is given, or when the device is switched off or its screen
  locked. Never during a phone call; the previous volume comes back afterwards.
- **Block whole topics** (social networks, videos, YouTube, online games, gambling, anonymous chats, pornography) – the
  matching sites on the PC and the phone, plus the matching apps on the phone. Pornography is also blocked through a family filter (DNS
  from Cloudflare for Families) in the browser on the PC and on the whole phone. A **topic code** opens a blocked topic
  for a while, e.g. as a reward after a finished task (also meant for therapy). Pornography and gambling can only be
  opened for profiles marked **of age**.
- **Battery level** of every device (PC and phone) with the time of the last report, on the overview and the devices page
- Weekly schedule: minutes per day and allowed time period (e.g. 14:00–19:00), with copy to other days
- Multiple PCs: daily time for all PCs combined or per PC; individual PCs (e.g. school laptop) without time limit
- **Time limits for apps, websites and categories** (e.g. “Games 60 min”, “Videos 30 min”) – only what is in the
foreground is counted; afterwards programs are closed and websites blocked until midnight
- **Learning time**: learning apps and learning websites in the foreground do not consume PC time
- **Learning mode** (optional): If time is up, learning apps, learning websites and **tools** (e.g.
calculator) remain usable – also **individual pages or videos** (e.g. exactly one YouTube video, otherwise no YouTube).
Everything else is closed, embedded foreign pages remain blocked, background music stops.
- **Exercises for extra time** (German and maths, primary school according to KMK standards): each task newly generated, e.g.
reading comprehension with ever new stories; difficulty 1–10 fixed or automatic; X minutes per solved exercise;
optional “exercise first, then PC time”; statistics on which question types are difficult
Other languages: Reading and maths exercises are translated and checked using a free AI (locally with Ollama or DeepL Free)
`python tools/exercises/build_bank.py --lang fr`; interface texts similarly with
`python tools/i18n/ai_translate.py`; all together around the clock: `python tools/ai/run_all.py`
- On time expiry, optionally **lock screen** or **immediate logout**, each preceded by sound off; warning 5 and 1 minute before
- Blocked programs, blocked websites (with templates), SafeSearch, YouTube safety, no private browsing,
block other browsers
- Statistics: 14-day history, programs per day, events (blocked, logged out, wrong code …)
- Warnings: child account with admin rights, device offline for a long time, clock tampered with, uninstallation
- **Alerts**: Keywords (suicide, drugs, violence, sexual content, bullying, grooming, extremism, custom) in
searches, window titles and chats are detected **locally**. Only the hit with a short snippet is reported,
**immediately as push to mobile** via the **PaCo parent app for Android** (straight from your own server, no Google services; its own app PIN so a child who knows the phone code cannot open it) or alternatively a self-hosted [ntfy](https://ntfy.sh). For suicide keywords, the
child sees a help offer.
- **Screenshot on demand**: encrypted storage, visible only to your own family, deleted after 7 days by default.
The child is optionally informed.
- **Family**: Parents invite additional parents into their family.
- **Security check** of the child's PC (during setup and daily): standard account, admin password, UAC,
virus protection, firewall, SmartScreen, guest account, auto-login. Where possible with automatic correction.
- **Auto-update** of PCs on demand. Updates come only via your own server and are signed.
- **Location** per device (on request / every 15 minutes) via Windows location service, with map
(OpenStreetMap) and IP history. Works also at the login screen, e.g. in case of theft. Storage for 30 days by default.
- **Kept as long as the family wishes** (Family → Privacy): location history, screenshots, alarms, device log and
  usage statistics are deleted automatically after any number of days – or kept forever.

- **39 languages**: all EU official languages, further European languages (incl. Norwegian, Icelandic, Ukrainian,
Turkish, Serbian) as well as Chinese (simplified and traditional/Taiwan), Japanese and Korean. Each
parent chooses their language on the website. Per child, the language can be set on the PC (lock screen,
hints). Alert keywords are available in every language, and the help offer lists the emergency numbers of the country.

**For the server operator (super-admin)**
- Create families, invite parents via **invitation link** (valid for 7 days, one-time use). There is no open registration.
- Lock accounts, reset access (forgotten password / lost phone), manage families
- The admin sees **no** children's data. Each family only sees their own children and devices.

**On the child's PC**
- A single installer with built-in .NET runtime. No pre-installation required (Windows 10/11, x64).
- Download the program from the website, start it in the admin account and tick the child accounts. Done.
- Warnings 10 / 5 / 1 minute before expiry, remaining time in system tray

**On the child's phone (Android, [details](../../src/PaCo.Android/README.md))**
- PaCo is set up as device owner (QR code when setting up the phone) and the child cannot remove it. Calls, SMS and
  the parents' emergency contacts always work.
- Phone time, time groups and learning apps as on the PC; new apps wait for the parents' OK
- **Web filter for every app**: blocked sites and topics, SafeSearch, YouTube restricted mode and the family filter run
  through a name filter (DNS) as always-on VPN that the child cannot switch off. Chrome, Edge and Brave also get the
  browser rules (single pages too, no incognito tabs). Visits to blocked sites and AI chatbots show up in the events
  as on the PC.
- **Alarms** as on the PC: keywords in incoming notifications (chat messages) and – if switched on – in the text on
  the screen. If that access is switched off, the parents get an "alarm check off" warning.
- **Exercises** for extra time as on the PC, right on the phone's lock screen (also "practise first, then play").

## Structure

```
 Eltern (Browser) ──HTTPS + Login + 2FA──▶  PaCo-Server (ASP.NET Core, SQLite, Docker)
                                              │  signiert Regeln (ECDSA P-256)
 Kinder-PC                                    │
 ┌──────────────────────────────┐   HTTPS     │
 │ PaCo-Dienst (LocalSystem)    │◀───────────▶┘  Geräte-Token, alle 15–30 s
 │  • Zeit zählen & durchsetzen │
 │  • Regeln signiert gecacht   │  → funktioniert offline weiter
 │  • Browser-/App-Sperren      │
 ├──────────────────────────────┤
 │ Sitzungs-Agent (SYSTEM, in   │  Sperrbildschirm auf eigenem Desktop,
 │ der Kinder-Sitzung)          │  Ton aus, Warnungen, Programm-Statistik
 └──────────────────────────────┘
```

| Folder | Content |
|---|---|
| `src/PaCo.Shared` | Common core: rules, time logic, signatures, unlock codes |
| `src/PaCo.Server` | Web server, parent interface, device API |
| `src/PaCo.Client` | Windows: installer, service, session agent (a single `PaCo.exe`) |
| `tests/PaCo.Tests` | Unit, API and end-to-end tests of the web interface |
| `deploy/` | Dockerfile, docker-compose, example configuration |
| `docs/` | Guides and security concept |

## Documentation

- [Set up the server](server-setup.md): Docker, HTTPS certificate, router, first admin
- [Set up your child's PC](client-install.md): Guide for parents
- [Security](security.md): Protection against tampering, limits, threat model
- [Operations](operations.md): Logs, troubleshooting, backup, updates
- [Development](development.md): Build, tests, architecture details

## Quick start (server)

**No technical knowledge required:** Unpack `PaCo-Server-Einfach.zip` from the latest release and run `setup.cmd` (Windows with
Docker Desktop) or `setup.sh` (Linux) – a ready-made image, DuckDNS, certificate and port forwarding via UPnP are
set up automatically ([instructions](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Then open `https://<your-address>:8790`, log in with the temporary password shown, set your own password
and configure the authenticator app.

## Privacy

- All data is stored on your own server (SQLite file in the data folder).
- Stored are usage times per program, events and rules, **no** screenshots and **no**
  keystrokes.
- The repository contains **no** credentials, keys or user data. A pre-commit hook prevents this
  (see [docs/development.md](development.md)).

# PaCo – Kinderschutz für Windows, selbst gehostet

**➡ Projekt-Website mit Bildern und Einrichtungs-Anleitung: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo begrenzt die **Bildschirmzeit** von Kindern an Windows-PCs, filtert **Webseiten und Programme** und zeigt Eltern
**live**, wer gerade wie lange am PC ist. Der Server läuft auf dem eigenen Heimserver (Docker). Es gibt keine Cloud und
kein Abo, und die Kinderdaten verlassen das eigene Netz nicht.

> Entstanden als Ersatz für Microsoft Family Safety, das bei uns nach einigen Wochen immer wieder aufgehört hat,
> Zeitlimits durchzusetzen.

## Funktionen

**Für Eltern (Weboberfläche, auch am Handy)**
- Übersicht pro Kind: heute genutzt, Restzeit, *ist gerade am PC*, aktuelles Programm, Status je Gerät (online/offline)
- Ein Tipp für **+15 / +30 / +60 Minuten** oder „heute unbegrenzt“. Ist der PC online, wirkt das nach wenigen Sekunden.
- **Jetzt sperren** (einzeln oder alle Kinder)
- **Freischaltcodes** (z. B. „30 Minuten“). Sie funktionieren auch, wenn der Kinder-PC **offline** ist, und gelten nur
  für dieses Kind, nur heute und nur einmal. Eingeben lässt sich ein Code am Sperrbildschirm, über das PaCo-Symbol im
  Infobereich („Code eingeben …“) oder in der PaCo-App am Handy.
- **Aufgaben mit Code** (z. B. „Müll runterbringen“): Alle Geräte des Kindes bleiben gesperrt, bis der Code der Aufgabe
  eingegeben wird. Den Code druckt man aus und hängt ihn dort auf, wo die Aufgabe erledigt wird; er gilt nur einmal.
  Eltern sehen sofort, auf welchem Gerät die Aufgabe als erledigt gemeldet wurde.
- **Alarm bei Sperre** (optional, pro Kind oder pro Aufgabe): Bleibt ein gesperrtes Gerät 30 Sekunden lang an und wird
  benutzt, spielt PaCo einen unangenehmen Ton – PC und Handy werden dafür auf volle Lautstärke gestellt, Leiserdrehen
  hilft nicht. Er hört auf, sobald der Code eingegeben, eine Übung gelöst oder Zeit gegeben wird, oder wenn das Gerät
  ausgeschaltet bzw. sein Bildschirm gesperrt wird. Nie während eines Telefonats; danach kommt die alte Lautstärke zurück.
- **Ganze Themen sperren** (Soziale Netzwerke, Videos, YouTube, Online-Spiele, Glücksspiel, anonyme Chats,
  Pornografie) – die passenden Seiten am PC und am Handy, dazu am Handy die passenden Apps. Pornografie sperrt PaCo zusätzlich über einen
  Familien-Filter (DNS von Cloudflare for Families) im Browser am PC und auf dem ganzen Handy. Mit einem **Themen-Code**
  lässt sich ein gesperrtes Thema für eine Weile öffnen, z. B. als Belohnung nach einer erledigten Aufgabe (gedacht auch
  für Therapien). Pornografie und Glücksspiel lassen sich nur für Profile öffnen, die als **volljährig** markiert sind.
- **Akkustand** jedes Geräts (PC und Handy) mit Zeitpunkt der letzten Meldung auf der Übersicht und bei den Geräten
- Wochenplan: Minuten pro Tag und erlaubter Zeitraum (z. B. 14:00–19:00), mit Kopieren auf andere Tage
- Mehrere PCs: Tageszeit für alle PCs zusammen oder pro PC; einzelne PCs (z. B. Schul-Laptop) ohne Zeitlimit
- **Zeitlimits für Apps, Webseiten und Kategorien** (z. B. „Spiele 60 Min“, „Videos 30 Min“) – gezählt wird nur, was im
  Vordergrund ist; danach werden Programme geschlossen und Webseiten bis Mitternacht gesperrt
- **Lernzeit**: Lern-Apps und Lern-Webseiten im Vordergrund verbrauchen keine PC-Zeit
- **Lernmodus** (optional): Ist die Zeit aufgebraucht, bleiben Lern-Apps, Lern-Webseiten und **Hilfsmittel** (z. B.
  Taschenrechner) nutzbar – auch **einzelne Seiten oder Videos** (z. B. genau ein YouTube-Video, sonst kein YouTube).
  Alles andere wird geschlossen, eingebettete fremde Seiten bleiben gesperrt, Musik im Hintergrund hört auf.
- **Übungen gegen Zusatzzeit** (Deutsch und Mathe, Grundschule nach KMK-Standards): jede Aufgabe neu erzeugt, z. B.
  Leseverständnis mit immer neuen Geschichten; Schwierigkeit 1–10 fest oder automatisch; X Minuten pro gelöster Übung;
  optional „erst üben, dann PC-Zeit“; Statistik, welche Fragearten schwerfallen
  Andere Sprachen: Lese- und Matheaufgaben werden mit einer kostenlosen KI (lokal mit Ollama oder DeepL Free)
  übersetzt und geprüft – `python tools/exercises/build_bank.py --lang fr`; Oberflächentexte genauso mit
  `python tools/i18n/ai_translate.py`; alles zusammen rund um die Uhr: `python tools/ai/run_all.py`
- Bei Zeitablauf wahlweise **Sperrbildschirm** oder **sofortiges Abmelden**, jeweils vorher Ton aus; Warnung 5 und 1 Minute vorher
- Gesperrte Programme, gesperrte Webseiten (mit Vorlagen), SafeSearch, YouTube-Jugendschutz, kein privates Surfen,
  andere Browser sperren
- Statistik: 14-Tage-Verlauf, Programme pro Tag, Ereignisse (gesperrt, abgemeldet, falscher Code …)
- Warnungen: Kinderkonto mit Admin-Rechten, Gerät lange offline, Uhr verstellt, Deinstallation
- **Alarme**: Stichwörter (Suizid, Drogen, Gewalt, sexuelle Inhalte, Mobbing, Grooming, Extremismus, eigene) in
  Suchen, Fenstertiteln und Chats werden **lokal** erkannt. Gemeldet wird nur der Treffer mit kurzem Ausschnitt,
  **sofort als Push aufs Handy** über die **PaCo-Eltern-App für Android** (direkt vom eigenen Server, ohne Google-Dienste; eigene App-PIN, damit ein Kind, das den Handy-Code kennt, sie nicht öffnen kann) oder alternativ ein selbst gehostetes [ntfy](https://ntfy.sh). Bei Suizid-Stichwörtern sieht das
  Kind ein Hilfsangebot.
- **Bildschirmfoto auf Knopfdruck**: verschlüsselt gespeichert, nur für die eigene Familie sichtbar, standardmäßig nach 7 Tagen gelöscht.
  Das Kind wird optional informiert.
- **Familie**: Eltern laden weitere Elternteile in ihre Familie ein.
- **Sicherheits-Check** des Kinder-PCs (beim Einrichten und täglich): Standardkonto, Admin-Passwort, UAC,
  Virenschutz, Firewall, SmartScreen, Gastkonto, Auto-Login. Wo möglich mit automatischer Korrektur.
- **Auto-Update** der PCs auf Knopfdruck. Updates kommen nur über den eigenen Server und nur signiert.
- **Standort** pro Gerät (aus / auf Anforderung / alle 15 Minuten) über den Windows-Ortungsdienst, mit Karte
  (OpenStreetMap) und IP-Verlauf. Funktioniert auch am Anmeldebildschirm, z. B. bei Diebstahl. Speicherung standardmäßig 30 Tage.
- **Aufbewahrung nach Wunsch der Familie** (Familie → Datenschutz): Standortverlauf, Bildschirmfotos, Alarme,
  Geräteprotokoll und Nutzungsstatistik werden nach beliebig vielen Tagen automatisch gelöscht – oder für immer behalten.

- **39 Sprachen**: alle EU-Amtssprachen, weitere europäische Sprachen (u. a. Norwegisch, Isländisch, Ukrainisch,
  Türkisch, Serbisch) sowie Chinesisch (vereinfacht und traditionell/Taiwan), Japanisch und Koreanisch. Jedes
  Elternteil wählt seine Sprache auf der Website. Pro Kind lässt sich die Sprache am PC einstellen (Sperrbildschirm,
  Hinweise). Die Alarm-Stichwörter gibt es in jeder Sprache, und das Hilfsangebot nennt die Notrufnummern des Landes.

**Für den Server-Betreiber (Super-Admin)**
- Familien anlegen, Eltern per **Einladungslink** einladen (7 Tage gültig, einmalig). Es gibt keine offene Registrierung.
- Konten sperren, Zugang zurücksetzen (Passwort vergessen / Handy verloren), Familien verwalten
- Der Admin sieht **keine** Kinderdaten. Jede Familie sieht nur ihre eigenen Kinder und Geräte.

**Auf dem Kinder-PC**
- Ein einziges Installationsprogramm mit eingebauter .NET-Laufzeit. Es braucht keine Vorinstallation (Windows 10/11, x64).
- Das Programm von der Website laden, im Admin-Konto starten und die Kinderkonten ankreuzen. Fertig.
- Warnungen 10 / 5 / 1 Minute vor Ablauf, Restzeit im Infobereich

**Auf dem Kinder-Handy (Android, [Details](src/PaCo.Android/README.md))**
- PaCo wird als Geräteverwaltung eingerichtet (QR-Code beim Einrichten des Handys) und lässt sich vom Kind nicht
  entfernen. Telefon, SMS und die Notfallkontakte der Eltern gehen immer.
- Handyzeit, Zeitgruppen und Lern-Apps wie am PC; neue Apps warten auf das OK der Eltern
- **Webfilter für alle Apps**: gesperrte Seiten und Themen, SafeSearch, YouTube-Jugendschutz und der Familien-Filter
  laufen über einen Namensfilter (DNS) als dauerhaftes VPN, das das Kind nicht abschalten kann. Chrome, Edge und Brave
  bekommen zusätzlich die Browser-Regeln (auch einzelne Seiten, keine Inkognito-Tabs). Aufrufe gesperrter Seiten und
  KI-Chatbots erscheinen in den Ereignissen wie beim PC.
- **Alarme** wie am PC: Stichwörter in eingehenden Benachrichtigungen (Chat-Nachrichten) und – wenn eingeschaltet – im
  Text auf dem Bildschirm. Ist der Zugriff darauf aus, kommt eine Warnung „Alarm-Prüfung aus“.
- **Übungen** für Extra-Zeit wie am PC, direkt auf dem Sperrbildschirm des Handys (auch „erst üben, dann spielen“).

## Aufbau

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

| Ordner | Inhalt |
|---|---|
| `src/PaCo.Shared` | Gemeinsamer Kern: Regeln, Zeitlogik, Signaturen, Freischaltcodes |
| `src/PaCo.Server` | Webserver, Eltern-Oberfläche, Geräte-API |
| `src/PaCo.Client` | Windows: Installer, Dienst, Sitzungs-Agent (eine einzige `PaCo.exe`) |
| `tests/PaCo.Tests` | Unit-, API- und Ende-zu-Ende-Tests der Weboberfläche |
| `deploy/` | Dockerfile, docker-compose, Beispiel-Konfiguration |
| `docs/` | Anleitungen und Sicherheitskonzept |

## Dokumentation

- [Server einrichten](docs/server-setup.md): Docker, HTTPS-Zertifikat, Router, erster Admin
- [Kinder-PC einrichten](docs/client-install.md): Anleitung für Eltern
- [Sicherheit](docs/security.md): Schutz gegen Manipulation, Grenzen, Bedrohungsmodell
- [Betrieb](docs/operations.md): Logs, Fehlersuche, Backup, Updates
- [Entwicklung](docs/development.md): Build, Tests, Architekturdetails

## Schnellstart (Server)

**Ohne Technik-Kenntnisse:** `PaCo-Server-Einfach.zip` aus dem neuesten Release entpacken und `setup.cmd` (Windows mit
Docker Desktop) bzw. `setup.sh` (Linux) starten – fertiges Image, DuckDNS, Zertifikat und Portfreigabe per UPnP werden
automatisch eingerichtet ([Anleitung](deploy/easy/LIESMICH.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Danach `https://<deine-adresse>:8790` öffnen, mit dem angezeigten vorläufigen Passwort anmelden, ein eigenes Passwort
setzen und die Authenticator-App einrichten.

## Datenschutz

- Alle Daten liegen auf dem eigenen Server (SQLite-Datei im Datenordner).
- Gespeichert werden Nutzungszeiten pro Programm, Ereignisse und Regeln, **keine** Bildschirmfotos und **keine**
  Tastatureingaben.
- Das Repository enthält **keine** Zugangsdaten, Schlüssel oder Nutzerdaten. Ein Pre-Commit-Hook verhindert das
  (siehe [docs/development.md](docs/development.md)).

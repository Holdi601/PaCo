<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Kannerschutz fir Windows, selwer gehostet

**➡ Projekt-Websäit mat Biller an Installatiouns-Anleedung: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo limitéiert d'**Bildschirmzäit** vu Kanner op Windows-PCs, filtert **Websäiten a Programmer** an weist den Elteren
**live**, wien grad wéi laang um PC ass. De Server leeft op dem eegenen Heemserver (Docker). Et gëtt keng Cloud an
keen Abo, an d'Kannerdaten verloossen dat eegent Netz net.

> Entstanen als Ersatz fir Microsoft Family Safety, dat bei eis no e puer Wochen ëmmer nees opgehalen huet,
> Zäitlimitten duerchzesetzen.

## Funktiounen

**Fir Elteren (Weboberfläch, och um Handy)**
- Iwwerbléck pro Kand: haut benotzt, Reschtzäit, *ass grad um PC*, aktuellt Programm, Status pro Apparat (online/offline)
- E Tipp fir **+15 / +30 / +60 Minutten** oder „haut onbegrenzt“. Ass de PC online, wirkt dat no e puer Sekonnen.
- **Elo spären** (eenzel oder all Kanner)
- **Fräischaltcodes** (z. B. „30 Minutten“). Si funktionéieren och, wann de Kanner-PC **offline** ass, a gëllen nëmmen
  fir dëst Kand, nëmmen haut an nëmmen eemol.
- Wochplang: Minutten pro Dag an erlaabte Zäitraum (z. B. 14:00–19:00), mat Kopéieren op aner Deeg
- Méi PCs: Dageszäit fir all PCs zesummen oder pro PC; eenzel PCs (z. B. Schoul-Laptop) ouni Zäitlimit
- **Zäitlimitten fir Apps, Websäiten a Kategorien** (z. B. „Spiller 60 Min“, „Videoen 30 Min“) – gezielt gëtt nëmmen,
  wat am Virdergrond ass; duerno ginn Programmer zougemaach a Websäite bis Mëtternuecht gespaart
- **Lernzäit**: Lern-Apps a Lern-Websäiten am Virdergrond verbrauche keng PC-Zäit
- **Lernmodus** (optional): Ass d'Zäit opgebraucht, bleiwen Lern-Apps, Lern-Websäiten an **Hëllefsmittele** (z. B.
  Rechner) benotzbar – och **eenzel Säiten oder Videoen** (z. B. genee ee YouTube-Video, soss kee YouTube).
  Alles anert gëtt zougemaach, agebettet friem Säite bleiwen gespaart, Musek am Hannergrond hält op.
- **Übunge géint Zousatzzäit** (Däitsch a Mathematik, Primärschoul no KMK-Standards): all Aufgab nei generéiert, z. B.
  Liesverstännnis mat ëmmer neie Geschichter; Schwieregkeet 1–10 fest oder automatesch; X Minutten pro geléister Übung;
  optional „éischt üben, dann PC-Zäit“; Statistik, wéi eng Froe-Aarten schwéier falen
  Aner Sproochen: Lies- a Mathematikaufgabe ginn mat enger gratis KI (lokal mat Ollama oder DeepL Free)
  iwwersat a gepréift – `python tools/exercises/build_bank.py --lang fr`; Oberflächentexter genee sou mat
  `python tools/i18n/ai_translate.py`; alles zesummen ronderëm d'Auer: `python tools/ai/run_all.py`
- Bei Zäitoflaf optional **Sperrbildschirm** oder **soforteg Ofmellung**, jiddwerfall virdrun Ton aus; Warnung 5 an 1 Minutt virdrun
- Gespaart Programmer, gespaart Websäiten (mat Templates), SafeSearch, YouTube-Jugendschutz, keen private Surfen,
  aner Browser spären
- Statistik: 14-Dages-Verlaf, Programmer pro Dag, Evenementer (gespaart, ofgemellt, falsche Code …)
- Warnungen: Kannerkont mat Admin-Rechter, Apparat laang offline, Auer verstellt, Deinstallatioun
- **Alarmen**: Stichwieder (Suizid, Drogen, Gewalt, sexuell Inhalter, Mobbing, Grooming, Extremismus, eegen) an
  Sichen, Fenstertitelen a Chats ginn **lokal** erkannt. Gemellt gëtt nëmmen den Treffer mat kuerzem Ausschnëtt,
  **sofort als Push op d'Handy** iwwer e selwer gehosteten [ntfy](https://ntfy.sh). Bei Suizid-Stichwieder gesäit d'Kand
  en Hëllefangebot.
- **Bildschirmfoto op Knäppchen**: verschlësselt gespäichert, nëmme fir déi eegen Famill sichtbar, no 7 Deeg geläscht.
  D'Kand gëtt optional informéiert.
- **Famill**: Elteren lueden weider Elterendeeler an hir Famill an.
- **Sicherheets-Check** vum Kanner-PC (beim Aarichten an all Dag): Standardkont, Admin-Passwuert, UAC,
  Virenschutz, Firewall, SmartScreen, Gäschtkont, Auto-Login. Wou méiglech mat automatischer Korrektur.
- **Auto-Update** vun de PCs op Knäppchen. Updates kommen nëmmen iwwer den eegenen Server an nëmme signéiert.
- **Standuert** pro Apparat (aus / op Ufro / all 15 Minutten) iwwer de Windows-Ortungsdienst, mat Kaart
  (OpenStreetMap) an IP-Verlaf. Funktionéiert och um Login-Bildschirm, z. B. bei Diebstuel. Späicherung 30 Deeg.

- **39 Sproochen**: all EU-Amtssproochen, weider europäesch Sproochen (u. a. Norwegesch, Islännesch, Ukrainesch,
  Tierkesch, Serbesch) souwéi Chinesesch (vereinfacht an traditionell/Taiwan), Japanesch a Koreanesch. All
  Elterendeel wielt seng Sprooch op der Websäit. Pro Kand léisst sech d'Sprooch um PC astellen (Sperrbildschirm,
  Hinweiser). D'Alarm-Stichwieder gëtt et an all Sprooch, an d'Hëllefangebot nennt d'Noutrufnummere vum Land.

**Fir de Server-Betreiber (Super-Admin)**
- Familljen uleeën, Elteren iwwer **Einladungslink** anladen (7 Deeg gülteg, eemoleg). Et gëtt keng oppen Registratioun.
- Konte spären, Zougang zrécksetzen (Passwuert vergiess / Handy verluer), Familljen verwalten
- Den Admin gesäit **keng** Kannerdaten. All Famill gesäit nëmmen hir eegen Kanner an Apparater.

**Um Kanner-PC**
- Ee eenzegt Installatiounsprogramm mat agebauter .NET-Lafzäit. Et brauch keng Virinstallatioun (Windows 10/11, x64).
- D'Programm vun der Websäit eroflueden, am Admin-Kont starten an d'Kannerkonten ukräizen. Fäerdeg.
- Warnungen 10 / 5 / 1 Minutt virum Oflaf, Reschtzäit am Infobereich

## Opbau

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
| `src/PaCo.Shared` | Gemenge Kär: Reegelen, Zäitlogik, Signaturen, Fräischaltcodes |
| `src/PaCo.Server` | Webserver, Elteren-Oberfläch, Apparater-API |
| `src/PaCo.Client` | Windows: Installer, Déngscht, Sessioun-Agent (een eenzeg `PaCo.exe`) |
| `tests/PaCo.Tests` | Unit-, API- an Ende-zu-Ende-Tester vun der Weboberfläch |
| `deploy/` | Dockerfile, docker-compose, Beispill-Konfiguratioun |
| `docs/` | Anleedungen a Sécherheetskonzept |

## Dokumentatioun

- [Server opriichten](server-setup.md): Docker, HTTPS-Zertifikat, Router, éischten Admin
- [Kanner-PC opriichten](client-install.md): Uleedung fir Elteren
- [Sécherheet](security.md): Schutz géint Manipulatioun, Grenzen, Bedrohungsmodell
- [Betrib](operations.md): Logs, Feelerbehebung, Backup, Updates
- [Entwécklung](development.md): Build, Tests, Architekturdetails

## Schnellstart (Server)

**Ouni Technik-Kenntnesser:** `PaCo-Server-Einfach.zip` aus dem neiste Release entpacken an `setup.cmd` (Windows mat
Docker Desktop) bzw. `setup.sh` (Linux) starten – fäerdegt Image, DuckDNS, Zertifikat a Portfreigabe per UPnP ginn
automatesch opgeriicht ([Uleedung](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Duerno `https://<deine-adresse>:8790` opmaachen, mam ugewisenen virleefege Passwuert aloggen, eege Passwuert setzen an d'Authenticator-App opriichten.

## Dateschutz

- All Donnéeën leien um eege Server (SQLite-Fichier am Datenordner).
- Gespäichert ginn Benotzungszeiten pro Programm, Evenementer a Reegelen, **keng** Screenshots an **keng**
  Tastatureingaben.
- D'Repository enthält **keng** Zougangsdonnéeën, Schlësselen oder Benotzerdaten. E Pre-Commit-Hook verhënnert dat
  (kuckt [docs/development.md](development.md)).

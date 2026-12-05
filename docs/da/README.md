<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Børnebeskyttelse for Windows, selvhostet

**➡ Projektside med billeder og installationsvejledning: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo begrænser børns **skærmtid** på Windows-PC'er, filtrerer **websider og programmer** og viser forældre
**live**, hvem der er ved PC'en og hvor længe. Serveren kører på din egen hjemmeserver (Docker). Der er ingen cloud og
intet abonnement, og børnenes data forlader ikke dit eget netværk.

> Opstod som erstatning for Microsoft Family Safety, der hos os efter et par uger igen og igen holdt op med
> at håndhæve tidsgrænser.

## Funktioner

**For forældre (webgrænseflade, også på mobil)**
- Oversigt pr. barn: brugt i dag, resttid, *er lige ved PC'en*, aktuelt program, status pr. enhed (online/offline)
- Et tip til **+15 / +30 / +60 minutter** eller „ubegrænset i dag“. Hvis PC'en er online, træder det i kraft efter få sekunder.
- **Lås nu** (enkeltvis eller alle børn)
- **Aktiveringskoder** (f.eks. „30 minutter“). De virker også, hvis børne-PC'en er **offline**, og gælder kun
  for dette barn, kun i dag og kun én gang.
- Ugeplan: Minutter pr. dag og tilladt tidsrum (f.eks. 14:00–19:00), med kopiér til andre dage
- Flere PC'er: Dagsforbrug for alle PC'er samlet eller pr. PC; enkelte PC'er (f.eks. skolebærbar) uden tidsgrænse
- **Tidsgrænser for apps, websider og kategorier** (f.eks. „Spil 60 min“, „Videoer 30 min“) – der tælles kun det, der er i
  forgrunden; derefter lukkes programmer og websider blokeres indtil midnat
- **Læretid**: Læreapps og lærewwebsider i forgrunden bruger ikke PC-tid
- **Læremodus** (valgfrit): Når tiden er opbrugt, kan læreapps, lærewwebsider og **hjælpemidler** (f.eks.
  lommeregner) stadig bruges – også **enkelte sider eller videoer** (f.eks. præcis én YouTube-video, ellers ingen YouTube).
  Alt andet lukkes, indlejrede eksterne sider forbliver blokeret, musik i baggrunden stopper.
- **Øvelser for ekstra tid** (dansk og matematik, folkeskole efter KMK-standarder): hver opgave genereres på ny, f.eks.
  læseforståelse med altid nye historier; sværhedsgrad 1–10 fast eller automatisk; X minutter pr. løst øvelse;
  valgfrit „først øv, så PC-tid“; statistik over hvilke spørgsmålstyper der er svære
  Andre sprog: Læse- og matematikopgaver oversættes og verificeres med en gratis AI (lokalt med Ollama eller DeepL Free)
  `python tools/exercises/build_bank.py --lang fr`; grænsefladetekster på samme måde med
  `python tools/i18n/ai_translate.py`; alt sammen døgnet rundt: `python tools/ai/run_all.py`
- Ved tidsudløb kan du vælge enten **låseskærm** eller **øjeblikkelig log ud**, hvor lyden slukkes forinden; advarsel 5 og 1 minut før
- Blokerede programmer, blokerede websider (med skabeloner), SafeSearch, YouTube-sikkerhedsfunktioner, ingen privat browsing,
  blokering af andre browsere
- Statistik: 14-dages historik, programmer pr. dag, hændelser (blokeret, logget ud, forkert kode …)
- Advarsler: Barnets konto med administratorrettigheder, enhed offline i lang tid, uret ændret, afinstallation
- **Alarmer**: Nøgleord (selvmord, stoffer, vold, seksuelt indhold, mobning, grooming, ekstremisme, egne) i
  søgninger, vinduestitler og chats genkendes **lokalt**. Der rapporteres kun træffet med et kort uddrag,
  **øjeblikkeligt som push til mobilen** via en selvhostet [ntfy](https://ntfy.sh). Ved selvmordsnøgleord ser barnet
  et tilbud om hjælp.
- **Skærmbillede på knaptryk**: krypteret gemt, kun synligt for din egen familie, slettet efter 7 dage.
  Barnet informeres valgfrit.
- **Familie**: Forældre inviterer flere forældre til deres familie.
- **Sikkerhedstjek** af børne-PC'en (ved opsætning og dagligt): Standardkonto, administratoradgangskode, UAC,
  antivirusbeskyttelse, firewall, SmartScreen, gæstekonto, automatisk login. Hvor muligt med automatisk rettelse.
- **Automatisk opdatering** af PC'er på knaptryk. Opdateringer kommer kun via din egen server og er kun signeret.
- **Placering** pr. enhed (fra / på anmodning / hver 15. minut) via Windows lokaliseringstjeneste, med kort
  (OpenStreetMap) og IP-historik. Virker også på loginskærmen, f.eks. ved tyveri. Gemmes i 30 dage.

- **39 sprog**: alle EU-officielle sprog, yderligere europæiske sprog (bl.a. norsk, islandsk, ukrainsk,
  tyrkisk, serbisk) samt kinesisk (forenklet og traditionelt/Taiwan), japansk og koreansk. Hver
  forælder vælger sit sprog på hjemmesiden. Sproget kan indstilles pr. barn på PC'en (låseskærm,
  meddelelser). Alarmnøgleordene findes på alle sprog, og hjælpefunktionen angiver landets nødnumre.

**For serveradministratoren (superadmin)**
- Opret familier, inviter forældre via **invitationslink** (gyldigt i 7 dage, engangsbrug). Der er ingen åben registrering.
- Lås konti, nulstil adgang (glemt adgangskode / mistet telefon), administrer familier
- Administratoren ser **ingen** børneoplysninger. Hver familie ser kun sine egne børn og enheder.

**På børnenes PC**
- Et enkelt installationsprogram med indbygget .NET-runtime. Det kræver ingen forinstallation (Windows 10/11, x64).
- Download programmet fra hjemmesiden, start det i administratorkontoen og markér børnekontoerne. Færdig.
- Advarsler 10 / 5 / 1 minut før udløb, resterende tid vist i statusfeltet

## Opbygning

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

| Mappe | Indhold |
|---|---|
| `src/PaCo.Shared` | Fælles kerne: Regler, tidslogik, signaturer, låseopkoder |
| `src/PaCo.Server` | Webserver, forældregrænseflade, enheds-API |
| `src/PaCo.Client` | Windows: Installer, tjeneste, sessions-agent (en enkelt `PaCo.exe`) |
| `tests/PaCo.Tests` | Enhedstests, API- og sluttil-slut-tests af webgrænsefladen |
| `deploy/` | Dockerfile, docker-compose, eksempelkonfiguration |
| `docs/` | Vejledninger og sikkerhedskoncept |

## Dokumentation

- [Opsæt server](server-setup.md): Docker, HTTPS-certifikat, router, første admin
- [Opsæt børns PC](client-install.md): Vejledning til forældre
- [Sikkerhed](security.md): Beskyttelse mod manipulation, grænser, trusselsmodel
- [Drift](operations.md): Logs, fejlfinding, backup, opdateringer
- [Udvikling](development.md): Build, tests, arkitekturdetaljer

## Hurtigstart (server)

**Uden teknisk viden:** Pak `PaCo-Server-Einfach.zip` ud fra den seneste release og kør `setup.cmd` (Windows med
Docker Desktop) eller `setup.sh` (Linux) – færdigt image, DuckDNS, certifikat og portåbning via UPnP opsættes
automatisk ([vejledning](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Åbn derefter `https://<din-adresse>:8790`, log ind med det viste midlertidige adgangskode, sæt din egen adgangskode
og opsæt authenticator-appen.

## Privatliv

- Alle data ligger på din egen server (SQLite-fil i datamappen).
- Der gemmes brugstider pr. program, hændelser og regler, **ingen** skærmbilleder og **ingen**
  tastaturindtastninger.
- Repositoryet indeholder **ingen** loginoplysninger, nøgler eller brugerdata. En pre-commit-hook forhindrer dette
  (se [docs/development.md](development.md)).

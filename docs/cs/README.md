<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Ochrana dětí pro Windows, self-hosted

**➡ Webová stránka projektu s obrázky a návodem k nastavení: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo omezuje **čas strávený u obrazovky** dětí na PC s Windows, filtruje **webové stránky a programy** a rodičům
ukazuje **živě**, kdo právě jak dlouho je u PC. Server běží na vašem domácím serveru (Docker). Neexistuje žádný cloud ani
předplatné a data dětí neopouštějí vaši síť.

> Vzniklo jako náhrada za Microsoft Family Safety, které u nás po několika týdnech přestalo opakovaně dodržovat
casové limity.

## Funkce

**Pro rodiče (webové rozhraní, i na mobilu)**
- Přehled pro každé dítě: dnes využito, zbývající čas, *právě je u PC*, aktuální program, stav každého zařízení (online/offline)
- Jeden klik pro **+15 / +30 / +60 minut** nebo „dnes neomezeně“. Pokud je PC online, projeví se to během několika sekund.
- **Zablokovat nyní** (jednotlivě nebo všechna děti)
- **Kódy pro odblokování** (např. „30 minut“). Fungují i když je dětský PC **offline**, a platí pouze
  pro toto dítě, pouze dnes a pouze jednou.
- Týdenní plán: minuty za den a povolené časové období (např. 14:00–19:00), s možností kopírování na jiné dny
- Více PC: denní čas pro všechny PC dohromady nebo pro každý PC zvlášť; jednotlivé PC (např. školní notebook) bez časového limitu
- **Časové limity pro aplikace, webové stránky a kategorie** (např. „Hry 60 min“, „Videa 30 min“) – počítá se pouze to,
  co je v popředí; poté jsou programy ukončeny a webové stránky do půlnoci zablokovány
- **Doba učení**: vzdělávací aplikace a vzdělávací webové stránky v popředí nespotřebovávají čas u PC
- **Režim učení** (volitelný): Pokud je čas vyčerpán, zůstávají vzdělávací aplikace, vzdělávací webové stránky a **pomůcky**
  (např. kalkulačka) použitelné – i **jednotlivé stránky nebo videa** (např. přesně jedno video na YouTube, jinak žádný YouTube).
  Vše ostatní je ukončeno, vložené cizí stránky zůstávají blokovány, hudba na pozadí se zastaví.
- **Cvičení za dodatečný čas** (čeština a matematika, základní škola podle standardů KMK): každá úloha je generována znovu,
  např. porozumění textu s vždy novými příběhy; obtížnost 1–10 pevně nebo automaticky; X minut za vyřešené cvičení;
  volitelně „nejprve cvičit, pak čas u PC“; statistika, které typy otázek dělají potíže
  Jiné jazyky: úlohy z čtení a matematiky jsou překládány a kontrolovány pomocí bezplatné AI (lokálně s Ollama nebo DeepL Free)
  `python tools/exercises/build_bank.py --lang fr`; texty rozhraní stejně tak pomocí
  `python tools/i18n/ai_translate.py`; vše dohromady nonstop: `python tools/ai/run_all.py`
- Při vypršení času volitelně **obrazovka zablokování** nebo **okamžité odhlášení**, vždy předtím vypnout zvuk; varování 5 a 1 minutu předem
- Blokované programy, blokované webové stránky (s šablonami), SafeSearch, ochrana mládeže na YouTube, žádné soukromé surfování,
  blokování jiných prohlížečů
- Statistiky: 14denní přehled, programy za den, události (blokováno, odhlášeno, špatný kód …)
- Varování: dětský účet s administrátorskými právy, zařízení dlouho offline, nastavené hodiny, odinstalace
- **Alarmy**: klíčová slova (sebevražda, drogy, násilí, sexuální obsah, šikana, groomingu, extremismus, vlastní) ve
  vyhledávání, názvech oken a chatech jsou rozpoznávána **lokálně**. Odesílá se pouze zásah s krátkým úryvkem,
  **okamžitě jako push na mobil** přes self-hosted [ntfy](https://ntfy.sh). U klíčových slov souvisejících se sebevraždou
  dítě uvidí nabídku pomoci.
- **Snímek obrazovky na stisk tlačítka**: šifrovaně uložen, viditelný pouze pro vaši rodinu, po 7 dnech smazán.
  Dítě je volitelně informováno.
- **Rodina**: rodiče zvou další rodiče do své rodiny.
- **Kontrola zabezpečení** dětského PC (při nastavení a denně): standardní účet, heslo administrátora, UAC,
  antivirová ochrana, firewall, SmartScreen, hostitelský účet, automatické přihlášení. Kde je to možné, s automatickou opravou.
- **Automatická aktualizace** PC na stisk tlačítka. Aktualizace přicházejí pouze přes váš vlastní server a pouze podepsané.
- **Poloha** pro každé zařízení (z / na vyžádání / každých 15 minut) prostřednictvím služby Windows Location,
  s mapou (OpenStreetMap) a historií IP. Funguje i na přihlašovací obrazovce, např. při krádeži. Uchování dat 30 dní.

- **39 jazyků**: všechny úřední jazyky EU, další evropské jazyky (mj. norština, islandština, ukrajinština,
  turečtina, srbština) a čínština (zjednodušená a tradiční/tchajwanská), japonština a korejština. Každý
  rodič si vybere svůj jazyk na webu. Pro každé dítě lze nastavit jazyk na PC (obrazovka zablokování,
  upozornění). Klíčová slova alarmů jsou dostupná v každém jazyce a nabídka pomoci uvádí tísňová čísla dané země.

**Pro provozovatele serveru (Super-Admin)**
- Vytváření rodin, zvání rodičů prostřednictvím **odkazu pro pozvání** (platný 7 dní, jednorázový). Neexistuje žádná otevřená registrace.
- Blokování účtů, resetování přístupu (zapomenuté heslo / ztracený telefon), správa rodin
- Admin **nevidí** žádná data dětí. Každá rodina vidí pouze své vlastní děti a zařízení.

**Na dětském PC**
- Jeden jediný instalační program s vestavěnou .NET runtime. Nevyžaduje žádnou předinstalaci (Windows 10/11, x64).
- Stáhnout program z webu, spustit v administrátorském účtu a zaškrtnout dětské účty. Hotovo.
- Varování 10 / 5 / 1 minutu před vypršením, zbývající čas v oznamovací oblasti

## Struktura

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

| Složka | Obsah |
|---|---|
| `src/PaCo.Shared` | Společné jádro: pravidla, časová logika, podpisy, kódy pro odblokování |
| `src/PaCo.Server` | Webový server, rozhraní pro rodiče, API zařízení |
| `src/PaCo.Client` | Windows: instalátor, služba, agent relace (jeden jediný `PaCo.exe`) |
| `tests/PaCo.Tests` | Unit-, API- a end-to-end testy webového rozhraní |
| `deploy/` | Dockerfile, docker-compose, ukázková konfigurace |
| `docs/` | Návody a bezpečnostní koncept |

## Dokumentace

- [Nastavení serveru](server-setup.md): Docker, HTTPS certifikát, router, první admin
- [Nastavení PC dětí](client-install.md): Návod pro rodiče
- [Bezpečnost](security.md): Ochrana proti manipulaci, limity, model hrozeb
- [Provoz](operations.md): Logy, ladění chyb, zálohování, aktualizace
- [Vývoj](development.md): Sestavení, testy, detaily architektury

## Rychlý start (server)

**Bez technických znalostí:** Rozbalte `PaCo-Server-Einfach.zip` z nejnovějšího vydání a spusťte `setup.cmd` (Windows s
Docker Desktop) nebo `setup.sh` (Linux) – hotový image, DuckDNS, certifikát a povolení portu přes UPnP se nastaví
automaticky ([Návod](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Poté otevřete `https://<deine-adresse>:8790`, přihlaste se pomocí zobrazeného dočasného hesla, nastavte vlastní heslo
a nastavte aplikaci Authenticator.

## Ochrana soukromí

- Všechna data jsou uložena na vlastním serveru (soubor SQLite v datové složce).
- Ukládají se doby používání pro jednotlivé programy, události a pravidla, **žádné** snímky obrazovky a **žádné**
  stisknutí kláves.
- Repozitář neobsahuje **žádné** přihlašovací údaje, klíče nebo uživatelská data. Pre-commit hook tomu zabraňuje
  (viz [docs/development.md](development.md)).

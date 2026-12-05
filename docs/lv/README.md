<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Bērnu aizsardzība Windows sistēmām, pašhostēts

**➡ Projekta vietne ar attēliem un iestatīšanas rokasgrāmatu: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo ierobežo bērnu **ekrāna laiku** Windows datoros, filtrē **tīmekļa vietnes un programmas** un parāda vecākiem
**reāllaikā**, kas pašlaik cik ilgi lieto datoru. Serveris darbojas jūsu pašu mājas serverī (Docker). Nav mākoņa pakalpojuma un
nav abonementa, un bērnu dati neatstāj jūsu tīklu.

> Izstrādāts kā aizstājējs Microsoft Family Safety, kas pie mums pēc dažām nedēļām atkal un atkal pārtrauca
> laika ierobežojumu piemērošanu.

## Funkcijas

**Vecākiem (tīmekļa saskarne, arī telefonā)**
- Pārskats par katru bērnu: šodien izmantotais laiks, atlikušais laiks, *pašlaik lieto datoru*, pašreizējā programma, statuss pa ierīcēm (tiešsaistē/offline)
- Viens klikšķis **+15 / +30 / +60 minūtēm** vai „šodien neierobežoti“. Ja dators ir tiešsaistē, tas stājas spēkā pēc dažām sekundēm.
- **Bloķēt tagad** (atsevišķi vai visus bērnus)
- **Atbloķēšanas kodi** (piem., „30 minūtes“). Tie darbojas arī tad, ja bērna dators ir **offline**, un der tikai
  šim bērnam, tikai šodien un tikai vienu reizi.
- Nedēļas grafiks: minūtes dienā un atļautais laika periods (piem., 14:00–19:00), ar kopēšanu uz citām dienām
- Vairāki datori: dienas laiks visiem datoriem kopā vai katram datoram atsevišķi; atsevišķiem datoriem (piem., skolas portatīvais dators) bez laika ierobežojuma
- **Laika ierobežojumi lietotnēm, tīmekļa vietnēm un kategorijām** (piem., „Spēles 60 min“, „Video 30 min“) – tiek skaitīts tikai tas, kas ir
  priekšplānā; pēc tam programmas tiek aizvērtas un tīmekļa vietnes bloķētas līdz pusnaktij
- **Mācību laiks**: mācību lietotnes un mācību tīmekļa vietnes priekšplānā neiztērē datora laiku
- **Mācību režīms** (pēc izvēles): Ja laiks ir iztērēts, mācību lietotnes, mācību tīmekļa vietnes un **palīdzekļi** (piem.,
  kalkulators) paliek pieejami – arī **atsevišķas lapas vai video** (piem., tieši viens YouTube video, citādi ne YouTube).
  Viss pārējais tiek aizvērts, iegultās svešas vietnes paliek bloķētas, mūzika fonā apstājas.
- **Uzdevumi papildu laikam** (vācu valoda un matemātika, pamatskola saskaņā ar KMK standartiem): katrs uzdevums tiek ģenerēts no jauna, piem.,
  lasīšanas izpratne ar vienmēr jaunām stāstiem; grūtības pakāpe 1–10 fiksēta vai automātiska; X minūtes par atrisinātu uzdevumu;
  pēc izvēles „vispirms mācies, tad datora laiks“; statistika, kādi jautājumu veidi sagādā grūtības
  Citas valodas: lasīšanas un matemātikas uzdevumus tulkot un pārbaudīt ar bezmaksas AI (lokāli ar Ollama vai DeepL Free)
  `python tools/exercises/build_bank.py --lang fr`; saskarnes tekstus tāpat ar
  `python tools/i18n/ai_translate.py`; visu kopā diennakts režīmā: `python tools/ai/run_all.py`
- Laika beigās pēc izvēles **bloķēšanas ekrāns** vai **tūlītēja atslēgšanās**, abos gadījumos iepriekš izslēdzot skaņu; brīdinājums 5 un 1 minūti pirms
- Bloķētās programmas, bloķētās tīmekļa vietnes (ar veidnēm), SafeSearch, YouTube jaunatnes aizsardzība, nav privātas pārlūkošanas,
  citu pārlūku bloķēšana
- Statistika: 14 dienu vēsture, programmas dienā, notikumi (bloķēts, atslēgts, nepareizs kods …)
- Brīdinājumi: bērna konts ar administratora tiesībām, ierīce ilgi offline, pulkstenis pārkārtots, deinstalācija
- **Brīdinājumi**: atslēgas vārdi (suicīds, narkotikas, vardarbība, seksuāls saturs, mobings, grooming, ekstrēmisms, pašu definēti) meklējumos,
  logu virsrakstos un čatos tiek **lokāli** konstatēti. Tiek ziņots tikai par trāpījumu ar īsu fragmentu,
  **nekavējoties kā push paziņojums uz telefonu**, izmantojot pašhostētu [ntfy](https://ntfy.sh). Pie suicīda atslēgas vārdiem bērns
  redz palīdzības piedāvājumu.
- **Ekrānuzņēmums pēc klikšķa**: šifrēti saglabāts, redzams tikai jūsu ģimenei, dzēsts pēc 7 dienām.
  Bērns tiek informēts pēc izvēles.
- **Ģimene**: vecāki aicina savā ģimenē citus vecākus.
- **Drošības pārbaude** bērna datoram (iestatīšanas laikā un ikdienas): standarta konts, administratora parole, UAC,
  vīrusu aizsardzība, ugunsmūris, SmartScreen, viesu konts, automātiskā pieteikšanās. Kur iespējams, ar automātisku korekciju.
- **Automātiska atjaunināšana** datoriem pēc klikšķa. Atjauninājumi nāk tikai caur jūsu pašu serveri un tikai parakstīti.
- **Atrašanās vieta** pa ierīcēm (izslēgta / pēc pieprasījuma / ik 15 minūtes) caur Windows atrašanās vietas pakalpojumu, ar karti
  (OpenStreetMap) un IP vēsturi. Darbojas arī pieteikšanās ekrānā, piem., zādzības gadījumā. Saglabāšana 30 dienas.

- **39 valodas**: visas ES oficiālās valodas, citas Eiropas valodas (starp citu norvēģu, islandiešu, ukraiņu,
  turku, serbu) kā arī ķīniešu (vienkāršotā un tradicionālā/Taiwan), japāņu un korejiešu. Katrs
  vecāks izvēlas savu valodu vietnē. Par katru bērnu var iestatīt valodu datorā (bloķēšanas ekrāns,
  paziņojumi). Brīdinājumu atslēgas vārdi ir pieejami katrā valodā, un palīdzības piedāvājums norāda valsts ārkārtas
  numurus.

**Servera operatoram (super-administrators)**
- Izveidot ģimenes, aicināt vecākus ar **aicinājuma saiti** (derīga 7 dienas, vienreizēja). Nav atvērtas reģistrācijas.
- Bloķēt kontus, atiestatīt piekļuvi (aizmirsta parole / pazaudēts telefons), pārvaldīt ģimenes
- Administrators **neredz** bērnu datus. Katra ģimene redz tikai savus bērnus un ierīces.

**Bērna datorā**
- Viens vienīgs instalācijas programmas ar iebūvētu .NET runtime. Nav nepieciešama iepriekšēja instalācija (Windows 10/11, x64).
- Lejupielādēt programmu no vietnes, palaist administratora kontā un atzīmēt bērnu kontus. Gatavs.
- Brīdinājumi 10 / 5 / 1 minūti pirms laika beigām, atlikušais laiks informācijas joslā

## Struktūra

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

| Mape | Saturs |
|---|---|
| `src/PaCo.Shared` | Kopējais kodols: noteikumi, laika loģika, paraksti, atbloķēšanas kodi |
| `src/PaCo.Server` | Tīmekļa serveris, vecāku saskarne, ierīču API |
| `src/PaCo.Client` | Windows: instalētājs, pakalpojums, sesijas aģents (viena vienīga `PaCo.exe`) |
| `tests/PaCo.Tests` | Vienības, API un gala-līdz-galam testiem tīmekļa saskarnei |
| `deploy/` | Dockerfile, docker-compose, konfigurācijas piemērs |
| `docs/` | Rokasgrāmatas un drošības koncepcija |

## Dokumentācija

- [Servera iestatīšana](server-setup.md): Docker, HTTPS sertifikāts, maršrutētājs, pirmais administrators
- [Bērnu datora iestatīšana](client-install.md): Norādījums vecākiem
- [Drošība](security.md): Aizsardzība pret manipulāciju, robežas, draudu modelis
- [Ekspluatācija](operations.md): Žurnālfaili, kļūdu novēršana, rezerves kopijas, atjauninājumi
- [Izstrādāšana](development.md): Būvēšana, testi, arhitektūras detaļas

## Ātrā palaišana (serveris)

**Bez tehniskām zināšanām:** Atspiediet `PaCo-Server-Einfach.zip` no jaunākās versijas un palaidiet `setup.cmd` (Windows ar
Docker Desktop) vai `setup.sh` (Linux) – gatvs attēls, DuckDNS, sertifikāts un porta atvēršana caur UPnP tiek
iestatīti automātiski ([Norādījums](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Pēc tam atveriet `https://<jusu-adrese>:8790`, piesakieties ar parādīto pagaidu paroli, iestatiet savu paroli un
iestatiet autentifikatora lietotni.

## Privātuma politika

- Visi dati glabājas jūsu pašu serverī (SQLite fails datu mapē).
- Tiek saglabāti programmu lietošanas laiki, notikumi un noteikumi, **ne** ekrānuzņēmumi un **ne**
  tastatūras ievades.
- Repozitorijā **nav** pieejas datu, atslēgu vai lietotāju datu. Pre-Commit āķis to novērš
  (skatiet [docs/development.md](development.md)).

<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Barnavörn fyrir Windows, sjálfsþjónusta

**➡ Verkefnavefur með myndum og uppsetningarleiðbeiningum: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo takmarkar **skjástund** barna á Windows-tölvum, síar **vefsíður og forrit** og sýnir foreldrum
**beint**, hver er að nota tölvuna og hversu lengi. Þjónninn keyrir á eigin heimþjón (Docker). Engin skýjaþjónusta og
ekkert áskrift, og barnagögn yfirgefa ekki eigið net.

> Upphaflega þróað sem staðgengill fyrir Microsoft Family Safety, sem hætti að framfylgja tímamörkum reglulega
> hjá okkur eftir nokkrar vikur.

## Eiginleikar

**Fyrir foreldra (vefgjöt, einnig í síma)**
- Yfirlit per barn: notað í dag, afgangstími, *er að nota tölvuna núna*, virkt forrit, staða hvers tækis (tengt/ó tengt)
- Eitt smellur fyrir **+15 / +30 / +60 mínútur** eða „ótakmarkað í dag“. Ef talvan er tengd netinu, tekur ákvörðunin gildi eftir nokkrar sekúndur.
- **Læsa núna** (eitt barn eða öll börn)
- **Aflásunar kóðar** (t.d. „30 mínútur“). Þeir virka einnig þegar barnatölvan er **ó tengd**, og gilda aðeins
  fyrir þetta barn, aðeins í dag og aðeins einu sinni.
- Vikuáætlun: mínútur á dag og leyfilegt tímabil (t.d. 14:00–19:00), með afritun á aðra daga
- Fleiri tölvur: dagsstundir fyrir allar tölvur samanlagt eða per tölvu; einstakar tölvur (t.d. skólatölva) án tímamarka
- **Tímamörk fyrir forrit, vefsíður og flokka** (t.d. „Leikir 60 mín“, „Myndbönd 30 mín“) – aðeins það sem er í forgrunni er talið; síðan eru forrit lokuð og vefsíður læstar til miðnættis
- **Námstími**: Námforrit og námsvöfssíður í forgrunni eyða ekki tölvutíma
- **Námshamur** (valkvæmt): Ef tíminn er uppbrunnur, halda námforrit, námsvöfssíður og **aðstoðarverkfæri** (t.d.
  reiknivél) að vera notanleg – einnig **einstakar síður eða myndbönd** (t.d. nákvæmlega eitt YouTube-myndband, annars engin YouTube).
  Allt annað er lokað, innfelldar þriðja aðila síður halda áfram að vera læstar, tónlist í bakgrunni hættir.
- **Æfingar fyrir aukatíma** (þýska og stærðfræði, grunnskóla samkvæmt KMK staðlum): hver dæmi er nýbúið til, t.d.
  lesturskilningur með alltaf nýjum sögum; erfiðleikastig 1–10 fast eða sjálfvirkt; X mínútur per leyst æfingu;
  valkvæmt „æfa fyrst, síðan tölvutími“; tölfræði um hvaða tegundir spurninga eru erfiðar
  Aðrar tungumál: Lestur- og stærðfræðidæmi eru þýdd og staðfest með ókeypis gervigreind (staðbundið með Ollama eða DeepL Free)
  `python tools/exercises/build_bank.py --lang fr`; viðmótstexti á sama hátt með
  `python tools/i18n/ai_translate.py`; allt saman allan sólarhringinn: `python tools/ai/run_all.py`
- Við tímaútrun, valkvæmt **læsiskjá** eða **strax útskráning**, báðum tilfellum er hljóð slökkt áður; viðvörun 5 og 1 mínútu áður
- Læst forrit, læstar vefsíður (með sniðum), SafeSearch, YouTube unglingavörn, einkarekin vafra óheimilt,
  aðrir vafrar læstir
- Tölfræði: 14 daga saga, forrit á dag, atburðir (læst, útskráning, rangur kóði …)
- Viðvaranir: Barnareikningur með stjórnunarheimildum, tæki ó tengt lengi, klukka stillt að nýju, afskráning
- **Viðvaranir**: Lykilorð (sjálfsvíg, fíkniefni, ofbeldi, kynferðisefni, einelti, grooming, öfgahyggja, eigin) í
  leitum, gluggatitlum og spjallum eru greind **staðbundið**. Aðeins niðurstaðan með stuttu útdrætti er tilkynnt,
  **strax sem ýti á síma** í gegnum sjálfsþjónað [ntfy](https://ntfy.sh). Við lykilorð um sjálfsvíg sér barnið
  hjálparboð.
- **Skjáskot með einum smell**: dulkóðað geymt, aðeins sýnilegt fyrir eigin fjölskyldu, eytt eftir 7 daga.
  Barnið er valkvæmt upplýst.
- **Fjölskylda**: Foreldrar bjóða fleiri foreldrum inn í sína fjölskyldu.
- **Öryggisathugun** á barnatölvunni (við uppsetningu og daglega): Staðalreikningur, stjórnunarlykilorð, UAC,
  veiruvörn, eldveggur, SmartScreen, gestareikningur, sjálfvirk innskráning. Þar sem mögulegt er með sjálfvirkri leiðréttingu.
- **Sjálfvirk uppfærsla** tölva með einum smell. Uppfærslur koma aðeins í gegnum eigin þjón og aðeins undirritaðar.
- **Staðsetning** per tæki (úr / á beiðni / á 15 mínútna fresti) í gegnum Windows staðsetningarþjónustu, með korti
  (OpenStreetMap) og IP-sögu. Virkar einnig á innskráningarskjánum, t.d. við þjófnað. Geymsla í 30 daga.

- **39 tungumál**: öll opinber tungumál ESB, fleiri evrópsk tungumál (m.a. norska, íslenska, úkraínska,
  tyrkneska, serbneska) auk kínversku (einfaldað og hefðbundin/Taívan), japönsku og kóresku. Hvert
  foreldri velur sitt tungumál á vefsíðunni. Per barn er hægt að stilla tungumálið á tölvunni (læsiskjá,
  tilkynningar). Viðvörnarlykilorðin eru í öllum tungumálum, og hjálparboðið nefnir neyðarnúmer landsins.

**Fyrir þjónustustjórnanda (Super-Admin)**
- Búa til fjölskyldur, bjóða foreldrum með **boðstengli** (7 daga gildistími, einu sinni). Engin opin skráning er.
- Læsa reikningum, endurstilla aðgang (gleymt lykilorð / tapað síma), stjórna fjölskyldum
- Stjórnandinn sér **engin** barnagögn. Hver fjölskylda sér aðeins eigin börn og tæki.

**Á barnatölvunni**
- Eitt uppsetningarforrit með innbyggðri .NET keyrsluumhverfi. Það þarf ekki foruppséttingu (Windows 10/11, x64).
- Sækja forritið af vefsíðunni, keyra í stjórnunarreikningi og haka við barnareikningana. Búinn.
- Viðvaranir 10 / 5 / 1 mínútu áður en tíminn rennur út, afgangstími í upplýsingasvæði

## Uppbygging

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

| Mappa | Innihald |
|---|---|
| `src/PaCo.Shared` | Sameiginlegur kjarni: reglur, tímalóg, undirritanir, aflásunar kóðar |
| `src/PaCo.Server` | Vefþjónn, foreldragjöt, tækja-API |
| `src/PaCo.Client` | Windows: Uppsetningarforrit, þjónusta, setningasamskipti (eitt einasta `PaCo.exe`) |
| `tests/PaCo.Tests` | Einingapróf, API-próf og end-a-end próf vefviðmótsins |
| `deploy/` | Dockerfile, docker-compose, dæmi um stillingar |
| `docs/` | Leiðbeiningar og öryggisáætlun |

## Skjölun

- [Stilla netþjóninn](server-setup.md): Docker, HTTPS-vottorð, router, fyrsti admin
- [Stillta tölvu barnsins](client-install.md): Leiðbeiningar fyrir foreldra
- [Öryggi](security.md): Vernd gegn óviðeigandi aðgerðum, mörk, ógnarlíkan
- [Rekstur](operations.md): Loggfærslur, villuleit, öryggisafrit, uppfærslur
- [Þróun](development.md): Bygging, prófanir, arkitektúrsmátriði

## Fljótalýsing (netþjónn)

**Án tæknikunnáttu:** Pakkaðu `PaCo-Server-Einfach.zip` úr nýjustu útgáfunni og keyrðu `setup.cmd` (Windows með
Docker Desktop) eða `setup.sh` (Linux) – tilbúin mynd, DuckDNS, vottorð og portopnun í gegnum UPnP eru sett upp
sjálfkrafa ([Leiðbeiningar](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Opnaðu síðan `https://<þín-adressa>:8790`, skráðu þig inn með tímabundnu lykilorði sem birtist, settu eigið
lykilorð og stilltu auðkenningarforritið.

## Persónuvernd

- Öll gögn eru geymd á þínum eigin netþjóni (SQLite skrá í gagnamöppunni).
- Geymt er notkunartími fyrir hvert forrit, atburðir og reglur, **engar** skjámyndir og **engar**
  lyklaborðsinnslur.
- Gagnasafnið inniheldur **engar** aðgangsupplýsingar, lykla eða notendagögn. Pre-Commit-hook kemur í veg fyrir
  þetta (sjá [docs/development.md](development.md)).

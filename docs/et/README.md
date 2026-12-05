<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Lastekaitse Windowsile, isehostitud

**➡ Projekti veebileht piltide ja seadistusjuhendiga: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo piirab laste **ekraaniaega** Windowsi arvutites, filtreerib **vebilehti ja programme** ning näitab vanematele
**reaalajas**, kes parasjagu kui kaua arvuti ees on. Server töötab sinu koduses serveris (Docker). Pilveteenust ja
tellimust ei ole ning laste andmed ei lahkuta sinu võrgust.

> Loodud Microsoft Family Safety asendajaks, mis meil mõne nädala pärast hakkas aeg-ajalt ajapiirangute
> jõustamisest loobuma.

## Funktsioonid

**Vanematele (veebiliides, ka mobiilis)**
- Ülevaade lapse kohta: täna kasutatud, järelejäänud aeg, *on parasjagu arvuti ees*, aktuaalne programm, seadme olek (võrgus/pole võrgus)
- Nupp **+15 / +30 / +60 minutit** või „täna piiramatu“. Kui arvuti on võrgus, jõustub see mõne sekundi jooksul.
- **Blokeeri kohe** (üksikult või kõik lapsed)
- **Vabastuskoodid** (nt „30 minutit“). Need töötavad ka siis, kui lapse arvuti on **võrguühenduseta**, ja kehtivad ainult
  sellele lapsele, ainult täna ja ainult ühe korra.
- Nädalaplaan: minutid päevas ja lubatud ajavahemik (nt 14:00–19:00), kopeerimise võimalusega teistele päevadele
- Mitu arvutit: päevaajad kõigi arvutite kokkuvõttes või arvuti kohta; üksikud arvutid (nt kooli sülearvuti) ilma ajapiiranguta
- **Ajapiirangud rakendustele, veebilehtedele ja kategooriatele** (nt „Mängud 60 min“, „Videod 30 min“) – loetakse ainult seda, mis on
  esiplaanil; pärast piirangu täitumist suletakse programmid ja veebilehed blokeeritakse keskööni
- **Õppimisaeg**: õpperakendused ja õppeveebilehed esiplaanil ei tarbi arvutiaega
- **Õpperežiim** (valikuline): Kui aeg on otsas, jäävad õpperakendused, õppeveebilehed ja **abivahendid** (nt.
  kalkulaator) kasutatavaks – ka **üksikud lehed või videod** (nt. täpselt üks YouTube'i video, muu YouTube blokeeritud).
  Kõik muu suletakse, manustatud võõrad lehed jäävad blokeerituks, taustal mängiv muusika peatub.
- **Harjutused lisaja saamiseks** (eesti keel ja matemaatika, põhikool vastavalt riiklikule õppekavale): iga ülesanne genereeritakse uuesti, nt.
  lugemise mõistmine alati uute lugudega; raskusaste 1–10 fikseeritud või automaatne; X minutit lahendatud harjutuse kohta;
  valikuline „kõigepealt harjuta, siis arvutiaeg“; statistika, millised küsimustüübid on rasked
  Teised keeled: lugemis- ja matemaatikaülesanded tõlgitakse ja kontrollitakse tasuta tehisintellektiga (kohalikult Ollama või DeepL Free abil)
  `python tools/exercises/build_bank.py --lang fr`; liidestekstid samamoodi
  `python tools/i18n/ai_translate.py`; kõik kokku ööpäevaringselt: `python tools/ai/run_all.py`
- Aja lõppedes valikuliselt **blokeerimisekraan** või **kohene väljalogimine**, mõlemal juhul eelnevalt heli välja;
  hoiatus 5 ja 1 minut enne
- Blokeeritud programmid, blokeeritud veebilehed (mallidega), SafeSearch, YouTube'i noortekaitse, privaatne sirvimine keelatud,
  muude brauserite blokeerimine
- Statistika: 14-päevane ajalugu, programmid päevas, sündmused (blokeeritud, väljalogitud, vale kood …)
- Hoiatused: lapse konto administraatori õigustega, seade kaua võrguühenduseta, kell nihutatud, desinstallimine
- **Alarmid**: märksõnad (intsest, narkootikumid, vägivald, seksuaalne sisu, kiusamine, grooming, ekstremism, omad)
  otsingutes, akende pealkirjades ja vestlustes tuvastatakse **kohalikult**. Teatatakse ainult tabamusest koos lühikese lõiguga,
  **kohe push-teatisena telefoni** isehostitud [ntfy](https://ntfy.sh) kaudu. Intsidendi märksõnade korral näeb laps
  abipakkumist.
- **Ekraanipilt nupuvajutusega**: krüpteeritult salvestatud, ainult sinu perele nähtav, kustutatud 7 päeva pärast.
  Laps teavitatakse valikuliselt.
- **Perekond**: vanemad kutsuvad perekonda täiendavaid vanemaid.
- **Turvakontroll** lapse arvutis (seadistamisel ja igapäevaselt): standardkonto, administraatori parool, UAC,
  viirustõrje, tulemüür, SmartScreen, külaliskonto, automaatne sisselogimine. Võimalusel automaatse parandamisega.
- **Automaatne uuendamine** arvutites nupuvajutusega. Uuendused tulevad ainult läbi sinu serveri ja ainult allkirjastatult.
- **Asukoht** seadme kaupa (välja / nõudmisel / iga 15 minuti tagant) Windowsi asukohateenuse kaudu, koos kaardiga
  (OpenStreetMap) ja IP-ajalooga. Töötab ka sisselogimisekraanil, nt varguse korral. Salvestus 30 päeva.

- **39 keelt**: kõik EL-i ametlikud keeled, muud Euroopa keeled (sh norra, islandi, ukraina,
  türgi, serbia) ning hiina (lihtsustatud ja traditsiooniline/Taiwan), jaapani ja korea. Iga
  vanem valib veebilehel oma keele. Lapse kaupa saab arvutis keelt seadistada (blokeerimisekraan,
  teavitused). Alarmide märksõnad on saadaval igas keeles ja abipakkumine sisaldab riigi hädaabinumbreid.

**Serveri haldajale (superadmin)**
- Perekontode loomine, vanemate kutsumine **kutselingiga** (kehtiv 7 päeva, ühekordne). Avatud registreerimist ei ole.
- Konto blokeerimine, ligipääsu lähtestamine (unustatud parool / kaotatud telefon), perekondade haldamine
- Admin **ei näe** laste andmeid. Iga pere näeb ainult oma lapsi ja seadmeid.

**Lapse arvutis**
- Üksainus installimise programm sisseehitatud .NET-i käitusajaga. Eelinstallimist ei vaja (Windows 10/11, x64).
- Laadi programm veebilehelt, käivita administraatori kontos ja märgi ära lapsekontod. Valmis.
- Hoiatused 10 / 5 / 1 minut enne aja lõppu, järelejäänud aeg teavitusalas

## Struktuur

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

| Kaust | Sisaldab |
|---|---|
| `src/PaCo.Shared` | Ühine tuum: reeglid, aja logika, allkirjad, vabastuskoodid |
| `src/PaCo.Server` | Veebiserver, vanemate liides, seadmete API |
| `src/PaCo.Client` | Windows: installer, teenus, sessiooniagent (üksainus `PaCo.exe`) |
| `tests/PaCo.Tests` | Ühik-, API- ja veebiliidese otsterminalitestid |
| `deploy/` | Dockerfile, docker-compose, näidisconfiguratsioon |
| `docs/` | Juhendid ja turvakontseptsioon |

## Dokumentatsioon

- [Serveri seadistamine](server-setup.md): Docker, HTTPS-sertifikaat, ruuter, esimene administraator
- [Lapse arvuti seadistamine](client-install.md): Juhend vanematele
- [Turvalisus](security.md): Kaitse manipuleerimise vastu, piirangud, ohumudel
- [Käitamine](operations.md): Logid, veaotsing, varukoopia, uuendused
- [Arendus](development.md): Ehitus, testid, arhitektuuri üksikasjad

## Kiirkäivitus (server)

**Ilma tehniliste teadmisteta:** Paki lahti uusimast versioonist `PaCo-Server-Einfach.zip` ja käivita `setup.cmd` (Windows koos
Docker Desktopiga) või `setup.sh` (Linux) – valmis image, DuckDNS, sertifikaat ja pordi avamine UPnP kaudu seadistatakse
automaatselt ([juhend](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Seejärel ava `https://<sinu-aadress>:8790`, logi sisse kuvatud ajutise parooliga, määra oma parool ja
seadista autentimisarvutusrakendus.

## Andmekaitse

- Kõik andmed asuvad sinu enda serveris (SQLite-fail andmete kaustas).
- Salvestatakse programmide kasutusajad, sündmused ja reeglid, **mitte** ekraanipildid ega **mitte**
  klahvivajutused.
- Hoidla ei sisalda **mitte**登录andmeid, võtmeid ega kasutajaandmeid. Pre-commit-hook takistab seda
  (vaata [docs/development.md](development.md)).

<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Lastensuojelu Windowsille, itse hosted

**➡ Projektin verkkosivusto kuvineen ja asennusohjeineen: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo rajoittaa lasten **näyttöaikaa** Windows-tietokoneilla, suodattaa **verkkosivustoja ja ohjelmia** ja näyttää vanhemmille
**livenä**, kuka on juuri nyt PC:n ääressä ja kuinka kauan. Palvelin toimii omalla kotipalvelimella (Docker). Pilvipalvelua tai
tilausta ei ole, eikä lasten tietoja lähetetä oman verkon ulkopuolelle.

> Syntynyt korvaamaan Microsoft Family Safety, joka meillä lopetti ajan rajoitusten toteuttamisen toistuvasti muutaman viikon jälkeen.

## Ominaisuudet

**Vanhemmille (verkkokäyttöliittymä, myös puhelimella)**
- Yleiskatsaus per lapsi: tänään käytetty, jäljellä oleva aika, *on juuri PC:n ääressä*, nykyinen ohjelma, laitteen tila (online/offline)
- Yksi napautus **+15 / +30 / +60 minuuttia** tai „rajoittamaton tänään“. Jos PC on online, muutos astuu voimaan muutaman sekunnin kuluttua.
- **Lukitse nyt** (yksittäin tai kaikki lapset)
- **Avauskoodit** (esim. „30 minuuttia“). Ne toimivat myös, jos lapsen PC on **offline**, ja ne ovat voimassa vain
  tälle lapselle, vain tänään ja vain kerran.
- Viikkosuunnitelma: minuutit päivittäin ja sallittu aikaväli (esim. 14:00–19:00), kopiointi muille päiville
- Useat PC:t: päiväaika kaikille PC:ille yhteensä tai per PC; yksittäiset PC:t (esim. koulun kannettava) ilman aikarajaa
- **Aikarajat sovelluksille, verkkosivustoille ja kategorioille** (esim. „Pelit 60 min“, „Videot 30 min“) – lasketaan vain se, mikä on
  etualalla; sen jälkeen ohjelmat suljetaan ja verkkosivustot lukitaan keskiyöhön asti
- **Oppimisaika**: oppimissovellukset ja oppimisverkkosivustot etualalla eivät kuluta PC-aikaa
- **Oppimistila** (valinnainen): Kun aika on käytetty loppuun, oppimissovellukset, oppimisverkkosivustot ja **työkalut** (esim.
  laskin) pysyvät käytettävissä – myös **yksittäiset sivustot tai videot** (esim. juuri yksi YouTube-video, ei muuta YouTubea).
  Kaikki muu suljetaan, upotetut ulkopuoliset sivustot pysyvät lukittuna, taustalla oleva musiikki lakkaa.
- **Harjoitukset lisäaikaa vastaan** (suomi ja matematiikka, peruskoulu KMK-standardien mukaisesti): jokainen tehtävä luodaan uudelleen, esim.
  lukemisen ymmärtäminen aina uusilla tarinoilla; vaikeustaso 1–10 kiinteä tai automaattinen; X minuuttia ratkaistua harjoitusta kohti;
  valinnainen „harjoittele ensin, sitten PC-aika“; tilastot siitä, minkä tyyppiset kysymykset ovat vaikeita
  Muut kielet: lukemis- ja matematiikkatehtävät käännetään ja tarkistetaan ilmaisen tekoälyn avulla (paikallisesti Ollama tai DeepL Free)
  `python tools/exercises/build_bank.py --lang fr`; käyttöliittymän tekstit samalla tavalla
  `python tools/i18n/ai_translate.py`; kaikki yhdessä ympäri vuorokauden: `python tools/ai/run_all.py`
- Ajan umpeutuessa vaihtoehtoisesti **lukitusnäyttö** tai **välitön uloskirjautuminen**, kummassakin tapauksessa ääni pois edeltä; varoitus 5 ja 1 minuuttia ennen
- Lukitut ohjelmat, lukitut verkkosivustot (malleilla), SafeSearch, YouTuben nuorisonsuojaus, ei yksityistä selaamista,
  muiden selainten lukitus
- Tilastot: 14 päivän historia, ohjelmat päivittäin, tapahtumat (lukittu, uloskirjautunut, väärä koodi …)
- Varoitukset: lapsitili järjestelmänvalvojan oikeuksilla, laite pitkään offline, kello asetettu väärin, poisto
- **Hälytykset**: avainsanat (itsemurha, huumeet, väkivalta, seksuaalinen sisältö, kiusaaminen, grooming, ekstremismi, omat) haussa,
  ikkunoiden otsikoissa ja chatissa tunnistetaan **paikallisesti**. Raportoidaan vain osuma lyhyellä katkelmalla,
  **välittömästi push-ilmoituksena puhelimeen** itse hosted [ntfy](https://ntfy.sh) -palvelulla. Itsemurha-avainsanojen kohdalla lapsi
  näkee avustustarjouksen.
- **Näyttökuvake painikkeen painalluksella**: salattu tallennus, vain oman perheen nähtävissä, poistetaan 7 päivän jälkeen.
  Lasta voidaan halutessa informoida.
- **Perhe**: vanhemmat kutsuvat muita huoltajia perheeseensä.
- **Tietoturvatarkastus** lapsen PC:lle (asennuksen yhteydessä ja päivittäin): oletustili, järjestelmänvalvojan salasana, UAC,
  virustorjunta, palomuuri, SmartScreen, vierastili, automaattinen kirjautuminen. Mahdollisuuksien mukaan automaattinen korjaus.
- **Automaattinen päivitys** PC:ille painikkeen painalluksella. Päivitykset tulevat vain oman palvelimen kautta ja vain allekirjoitettuna.
- **Sijainti** per laite (päällä / pyynnöstä / 15 minuutin välein) Windowsin sijaintipalvelun kautta, kartalla
  (OpenStreetMap) ja IP-historialla. Toimii myös kirjautumisnäytöllä, esim. varkauden sattuessa. Tallennus 30 päivää.

- **39 kieltä**: kaikki EU:n viralliset kielet, muut eurooppalaiset kielet (mm. norja, islanti, ukraina,
  turkki, serbia) sekä kiina (yksinkertaistettu ja perinteinen/Taiwan), japani ja korea. Jokainen
  huoltaja valitsee oman kielensä verkkosivustolla. Lapsen PC:llä kieli voidaan asettaa lapsikohtaisesti (lukitusnäyttö,
  ilmoitukset). Hälytysavainsanoja on jokaisella kielellä, ja avustustarjous mainitsee maan hätänumerot.

**Palvelimen ylläpitäjälle (Super-Admin)**
- Luo perheet, kutsu vanhemmat **kutsulinkillä** (voimassa 7 päivää, kertakäyttöinen). Avointa rekisteröitymistä ei ole.
- Lukitse tilit, nollaa pääsy (unohtunut salasana / hukattu puhelin), hallinnoi perheitä
- Järjestelmänvalvoja ei näe **lasten tietoja**. Jokainen perhe näkee vain omat lapsensa ja laitteensa.

**Lapsen PC:llä**
- Yksi asennusohjelma sisäänrakennetulla .NET-aikajolla. Ei vaadi esiasennusta (Windows 10/11, x64).
- Lataa ohjelma verkkosivustolta, käynnistä järjestelmänvalvojan tilillä ja valitse lasten tilit. Valmis.
- Varoitukset 10 / 5 / 1 minuuttia ennen ajan umpeutumista, jäljellä oleva aika ilmoitusalueella

## Rakenne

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

| Kansio | Sisältö |
|---|---|
| `src/PaCo.Shared` | Yhteinen ydin: säännöt, aikalogiikka, allekirjoitukset, avauskoodit |
| `src/PaCo.Server` | Web-palvelin, vanhempien käyttöliittymä, laite-API |
| `src/PaCo.Client` | Windows: asennusohjelma, palvelu, istuntoagentti (yksi ainoa `PaCo.exe`) |
| `tests/PaCo.Tests` | Yksikkö-, API- ja päästä päähän -testit verkkokäyttöliittymälle |
| `deploy/` | Dockerfile, docker-compose, esimerkkikonfiguraatio |
| `docs/` | Ohjeet ja tietoturvakonsepti |

## Dokumentaatio

- [Palvelimen asennus](server-setup.md): Docker, HTTPS-varmenne, reititin, ensimmäinen järjestelmänvalvoja
- [Lasten tietokoneen asennus](client-install.md): Ohje vanhemmille
- [Tietoturva](security.md): Suoja manipulointia vastaan, rajat, uhkamalli
- [Ylläpito](operations.md): Lokit, virheenkorjaus, varmuuskopiot, päivitykset
- [Kehitys](development.md): Käännös, testit, arkkitehtuurin yksityiskohdat

## Pika-asennus (palvelin)

**Ilman teknisiä tietoja:** pura `PaCo-Server-Einfach.zip` uusimmasta julkaisusta ja käynnistä `setup.cmd` (Windowsissa Docker Desktopilla) tai `setup.sh` (Linuxissa) – valmis image, DuckDNS, varmenne ja portin avaus UPnP:n kautta määritetään automaattisesti ([Ohje](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Avaa sen jälkeen `https://<sinun-osoitteesi>:8790`, kirjaudu sisään näytetyllä väliaikaisella salasanalla, aseta oma salasana ja määritä todennussovellus.

## Tietosuoja

- Kaikki data sijaitsee omalla palvelimellasi (SQLite-tiedosto datakansiossa).
- Tallennetaan käyttöajat ohjelmaa kohden, tapahtumat ja säännöt, **ei** näyttökuvia eikä **ei**
  näppäimistön syötteitä.
- Repositorio ei sisällä **mitään** kirjautumistietoja, avaimia tai käyttäjätietoja. Pre-commit-hook estää tämän
  (katso [docs/development.md](development.md)).

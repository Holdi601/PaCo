<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-palvelin – helppo asennus

Vanhemmille, joilla ei ole teknistä osaamista: Palvelin toimii tietokoneella tai pienellä kotipalvelimella, joka on mieluiten aina päällä
(Windows-tietokone, Linux-tietokone, Raspberry Pi 4/5, NAS Dockerilla). Skripti kysyy kaiken tarvittavan. Se määrittää itse osoitteen, varmenteen,
portin avauksen ja push-viestit.

## Mitä tarvitset

- **Docker**: Windowsissa [Docker Desktop](https://www.docker.com/products/docker-desktop/), Linuxissa Docker Composella
- **Ilmainen DuckDNS-tili**: [duckdns.org](https://www.duckdns.org), kirjaudu esimerkiksi Googlella tai GitHubilla.
  Luo sinne nimi, esimerkiksi `familie-mueller-paco`, ja kopioi **Token**.
  - **Onko sinulla jo DuckDNS Home Assistantille?** Käytä samaa Tokenia ja luo vain *toinen* nimi
    PaColle (enintään 5 nimeä on ilmaisia). Home Assistant jatkaa toimintaansa muuttumattomana.
- **Reititin, jossa on UPnP**, tai vapauta kaksi porttia manuaalisesti (katso alla).

## Asennus

1. Tallenna tämä kansio pysyvästi johonkin paikkaan, esim. `C:\PaCo-Server` tai `~/paco-server`.
2. Käynnistä:
   - **Windows**: Kaksoisklikkaa tiedostoa **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Syötä DuckDNS-nimi, token ja sähköpostiosoitteesi. 2–5 minuutin kuluttua skripti näyttää PaCo-sivun osoitteen
   ja väliaikaisen salasanasi.
4. **Tärkeää:** Kopioi tiedoston `.env` sisältö salasananhallintaohjelmaasi. Se sisältää pääavaimen.

Tämän jälkeen kirjaudut PaCo-sivustolle, lisäät lapset ja asennat PaCon heidän tietokoneilleen.

## Reititin

Skripti avaa portit **8790** (PaCo) ja **8792** (Push) UPnP:n kautta. Jos tämä ei toimi:

- **FRITZ!Box**: *Kotiverkko → Verkko → Verkkoasetukset →* ota käyttöön „UPnP-tilatietojen lähettäminen“,
  ja aseta kohdassa *Internet → Julkaisut →* palvelintietokoneelle „Tämän laitteen itsenäiset porttijaot sallitaan“.
  Luo siellä myös manuaalisesti kaksi porttijakoa (TCP 8790 ja 8792) tälle tietokoneelle.
- **Muut reitittimet**: etsi käyttöoppaasta termejä „UPnP“ tai „portin edelleenohjaus“.
- Jos skripti ilmoittaa **„ei omaa julkista IPv4-osoitetta“** (DS-Lite/CGNAT, esim. joissakin kaapeli- ja valokuituliittymissä),
  palvelinta ei voi tavoittaa ulkoa. Pyydä operaattorilta julkinen IPv4-osoite; se on usein maksuton.

## Hyvä tietää

- **Päivitykset**: Käynnistä `setup.cmd` tai `setup.sh` uudelleen. Uusi image haetaan, asetukset säilyvät.
- **Palvelin-tietokoneen tulisi pysyä päällä.** Jos se on pois päältä, lapsien tietokoneilla ovat voimassa viimeksi tunnetut säännöt.
  Muutokset ja ilmoitukset saapuvat vasta, kun palvelin on jälleen käynnissä. Windowsissa sammuta lepotila virransäästöasetuksista.
  Docker Desktop käynnistyy automaattisesti Windowsin kirjautumisen jälkeen.
- **Tiedot** sijaitsevat Docker-volumissa (`paco-server_paco-data` jne.), eivät tässä kansiossa. Poista vain komennolla `docker compose down -v`.
- **Ongelmat**: `docker compose logs duckdns` näyttää osoitteen ja varmenteen, `docker compose logs paco` näyttää palvelimen.

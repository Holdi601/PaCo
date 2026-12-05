<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Lasten tietokoneen käyttöönotto (opas vanhemmille)

Kesto: noin 5 minuuttia. Tarvitset lapsen tietokoneen ja **järjestelmänvalvojan tilin** tällä tietokoneella.

## Tarkista ennen

- **Lapsella on oma Windows-tili**, joka **ei ole järjestelmänvalvoja**. Asennusohjelmassa voit muuttaa
  järjestelmänvalvojatilin tavalliseksi tiliksi valitsemalla valintaruudun.
- Tunnet tietokoneella olevan **järjestelmänvalvojan tilin** salasanan (esim. oman tilisi). Lapsen ei saa tietää sitä.
- Suositus: Poista Windows-asetuksista lapsen Microsoft Family -rajoitukset, jotta
  järjestelmät eivät ole keskenään ristiriidassa.

## Asennus

1. Kirjaudu lapsen tietokoneelle **järjestelmänvalvojan tilillä**, älä lapsen tilillä.
2. Avaa PaCo-verkkosivusto → **Laitteet** → **Lataa asennusohjelma**.
   Tiedosto sisältää jo palvelinosoitteen ja kertakäyttöisen liitoskoodin (voimassa 24 tuntia).
3. Käynnistä `PaCo-Setup.exe` ja vastaa Windowsin kysymykseen „Salli muutokset?“ kohdalla **Kyllä**.
   Jos näkyviin tulee viesti „Windows suojasi tietokonetta“, valitse **Lisätietoja → Suorita silti**.
4. Klikkaa **Yhdistä**.
5. Valitse jokaiselle Windows-tilille, mihin lapseen se kuuluu, tai „ei lasta“ aikuisille.
6. **Tarkistus**: PaCo tarkistaa, onko lapsen tili tavallinen tili, onko järjestelmänvalvojan tileillä salasana,
   ovatko virustorjunta, palomuuri ja SmartScreen päällä jne. Kun valitset ruudun „Käytä suositeltuja korjauksia automaattisesti“,
   PaCo korjaa itse ne asiat, jotka se pystyy korjaamaan. **Punaiset pisteet ilman automaatiota hoidetaan itse**, erityisesti
   salasanan asettaminen jokaiselle järjestelmänvalvojan tilille.
7. **Asenna**. Valmis.

Tämän jälkeen määritä ntfy-sovellus verkkosivuston kohdassa **Puhelimen ilmoitukset**, jotta hälytykset tulevat heti puhelimeesi.

Säännöt ovat heti voimassa kaikille kirjautuneille lapsille ja seuraavasta kirjautumisesta alkaen kaikille muille.

## Mitä lapsi näkee

- Kuvake ilmoitusalueella oikeassa alakulmassa. Kun viet hiiren sen päälle, se näyttää jäljellä olevan ajan.
- Ilmoitukset 10, 5 ja 1 minuuttia ennen ajan päättymistä.
- Ajan päättyessä, asetuksesta riippuen:
  - **Lukitusnäyttö**: Ääni sammuu ja musta näyttö ilmestyy. Jatkaaksesi tarvitset vanhempien vapautuskoodin tai lisäajan verkkosivuston kautta. Lapsi voi myös kirjautua ulos sieltä.
  - **Uloskirjautuminen**: Ääni sammuu ja lapsi kirjataan ulos. Jos hän kirjautuu uudelleen sisään, hänellä on 60 sekuntia aikaa
    syöttää vapautuskoodi.

## Vapautuskoodi

Auf der Website bei dem Kind: **Freischaltcode → Dauer wählen → Erzeugen**. Den 10-stelligen Code sagt man dem Kind,
z. B. am Telefon. Er gilt nur heute, nur für dieses Kind und nur einmal, und er funktioniert **auch ohne Internet** auf
dem PC. Nach 5 falschen Eingaben wird die Eingabe für einige Minuten gesperrt.

## Päivittäminen / Poistaminen

- **Päivittäminen**: Käynnistä uusi asennusohjelma järjestelmänvalvojan tilillä ja valitse **Päivitä**. Kaikki
  asetukset säilyvät ennallaan.
- **Poistaminen**: Valitse ensin verkkosivustolla **Laitteet → Poista laite**. Tämän jälkeen poista sovellus tietokoneella järjestelmänvalvojan tilillä kohdasta
  *Asetukset → Sovellukset → PaCo Lastensuojelu → Poista asennus*.

## Vinkkejä parempaan turvallisuuteen

- Aseta **BIOS/UEFI-salasana** ja poista USB-käynnistys käytöstä. Muuten teknisesti taitava lapsi voi
  säätää BIOS:n kellon tai käynnistää toisen järjestelmän.
- Yksikään lapsi ei tiedä järjestelmänvalvojan tilin salasanaa.
- Ota verkkosivustolla kohdassa **Säännöt → Internet** käyttöön vaihtoehto "Estä muut selaimet".

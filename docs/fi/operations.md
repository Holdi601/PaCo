<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Käyttö, virheenkorjaus ja varmuuskopiointi

## Lokit

**Palvelin**

```bash
docker logs --tail 200 -f paco
```

Kirjataan sisäänkirjautumiset (myös epäonnistuneet, IP-osoitteen kanssa), tilien lukitukset, kutsut, kytkennät ja virheet.
Lokit pyörivät automaattisesti (5 × 10 MB).

**Lasten tietokone**

`C:\ProgramData\PaCo\paco.log` (luettavissa vain järjestelmänvalvojana, pyörii 2 MB:n kohdalla). Siinä on muun muassa:

- Palvelimen käynnistys ja versio, tunnistetut lasten istunnot, agentin käynnistys ja yhteys
- jokainen lukitus, vapautus, uloskirjautuminen ja varoitus syyn kanssa
- synkronointivirheet (palvelin ei tavoitettavissa …)
- hyväksytyt tai hylätyt säännöt

Tärkeät tapahtumat (lukittu, kirjattu ulos, väärä koodi, kelloa muutettu, agenttivirhe) lähetetään lisäksi palvelimelle.
Ne näkyvät lapsen **Tilastot**-sivulla ja varoituksena **Yleiskatsauksessa**.

**Verkkosivustolla:**

- **Laitteet → 📋 Lokit** (vanhemmat): kaikki tietokoneen tapahtumat, suodatettavissa *mahdollisten kiertopyrkimysten*
  (kelloa muutettu, väärä koodi, lukittu ohjelma käynnistetty, vikasietotila, käyttö ilman internetiä,
  istunnon ohjelma lopetettu …) ja *teknisten virheiden* mukaan. **„Hae diagnostiikkaloki“**-painikkeella tietokone lataa
  viimeiset `paco.log`-merkintänsä (salattuina tallennettuna, viimeiset 3 säilytetään).
- **Hallinta → 🩺 Laitteiden tila** (pääylläpitäjä): versio, viimeisin yhteys ja tekniset virheet kaikilla laitteilla,
  ilman lasten tietoja.

Asiakasvirheet lähetetään automaattisesti palvelimelle, enintään 20 tunnissa per laite.

Palvelun tila tietokoneella (järjestelmänvalvojan PowerShell):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Yleiset ongelmat

| Ongelma | Syy / Ratkaisu |
|---|---|
| Laite on ”offline” verkkosivustolla | Tietokone on pois päältä tai ei internet-yhteyttä. Etsi lokista ”Sync failed”. Säännöt ovat edelleen voimassa. |
| ”+15 min” ei toimi | Tietokone on offline. Anna lapselle sen sijaan **avauskoodi**. |
| Lasta ei valvota | Verkkosivusto → Laitteet: Onko Windows-tili yhdistetty lapseen? |
| Varoitus ”Järjestelmänvalvojan oikeudet” | Muuta lasten tili tavalliseksi tiliksi (Asetukset → Tilit → Perhe ja muut käyttäjät). |
| Kytkentäkoodi virheellinen | Se on voimassa 24 h ja käytettävissä vain kerran. Lataa verkkosivustolta uusi asennusohjelma. |
| SmartScreen-varoitus asennuksessa | Ohjelma ei ole allekirjoitettu: *Lisätietoja → Suorita silti*. |

## Asiakaspäivitykset

1. **Julkaise uusi versio** (kehittäjä): Nosta `<Version>`-arvoa tiedostossa `Directory.Build.props`, tee commit,
   aseta tag ja pushaa (`git tag v1.2.0 && git push --tags`). GitHub Actions testaa, rakentaa `PaCo-Setup.exe`:n ja
   tallentaa sen SHA-256-tarkistussumman kanssa releaseksi.
   Tämän jälkeen **allekirjoita** kehittäjän tietokoneella: `dotnet run tools/release/sign.cs -- release 1.2.0`. Yksityinen
   avain on vain siellä (salattu Windows-käyttäjälle); palvelin hyväksyy vain allekirjoitetut versiot –
   pelkkä kaapattu GitHub-tili ei voi toimittaa ohjelmistoa lasten tietokoneille.
2. **Hae palvelimelle** (pääylläpitäjä): *Hallinta → Etsi päivityksiä GitHubista*. Palvelin lataa version,
   tarkistaa summan ja tarjoaa version heti, myös uusille asennuksille.
3. **Jaa**: *Hallinta → Päivitä kaikki laitteet* tai vanhemmat voivat päivittää yksittäisen laitteen
   *Laitteet → Asenna päivitys*-kohdasta.

Turvallisuus: Lasten tietokoneet lataavat päivitykset **vain sinun palvelimeltasi**. Jokainen päivitys tulee manifestin
kanssa (versio, SHA-256, koko), jonka palvelin allekirjoittaa omalla avaimellaan. Tietokone tarkistaa allekirjoituksen ja
summan, korvaa ohjelman atomisesti ja käynnistää palvelun uudelleen. Jos uusi versio ei käynnisty, edellinen versio
palautetaan automaattisesti.

## Varmuuskopiointi

`deploy/backup/backup.sh` varmuuskopioi joka yö **koko asennuksen** salattuna SMB-jakoon
(esim. toinen NAS): PaCo-hakemiston sisältäen `deploy/.env`:n (kaikki kirjautumistiedot ja master-avain),
datahakemiston (tietokanta – kopioitu johdonmukaisesti toiminnassa ollessa –, avainnippu, salattu allekirjoitusavain,
näyttökuvat) ja ntfy-tiedot.

- Salaus: AES-256 (GPG, symmetrinen) **varmuuskopioavaimella** `~/.paco-backup-key`. Tätä avainta
  ei **koskaan** kopioida jakoon. **Säilytä salasananhallinnassa** – ilman sitä varmuuskopiota ei voi palauttaa.
  Myös avoin vierasjako lukee vain lukukelvotonta dataa.
- Asetukset tiedostossa `~/.paco-backup.conf`, esim. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- SMB-siirto tapahtuu pienessä Docker-kuvassa (`deploy/backup/Dockerfile`), isäntäkoneelle ei asenneta mitään.
- Ajastus `crontab -e`:llä: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Palauttaminen

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

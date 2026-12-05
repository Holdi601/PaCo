<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Palvelimen asennus

PaCo-palvelin toimii Docker-säiliönä kotipalvelimella/NAS:lla, jossa on Linux. Se tarjoaa HTTPS:n itse,
reverse-proxya ei tarvita.

> **Helpompi tapa:** Windowsille (Docker Desktop) ja Linuxille on valmis image sekä asennusskripti, joka
> määrittää DuckDNS-osoitteen, Let's Encrypt -varmenteen, UPnP-portinohjauksen, push-ilmoitukset ja ensimmäisen
> kirjautumisen automaattisesti: [deploy/easy](easy-setup.md) (nimellä `PaCo-Server-Einfach.zip` jokaisessa
> julkaisussa). Tässä ohjeessa kuvattu tapa on manuaalinen, esim. oman varmenteen kanssa.

## Vaatimukset

- Linux-palvelin, jossa on Docker ja Docker Compose
- Osoite, jonka kautta palvelin on saavutettavissa internetistä, esim. DynDNS kuten DuckDNS
- Voimassa oleva TLS-varmenne tälle osoitteelle PEM-tiedostoina (varmenneketju ja yksityinen avain), esim.
  Let's Encryptiltä `acme.sh`:n avulla DNS-haasteella
- Vapaa TCP-portti, joka on reitittimessä ohjattu palvelimelle (oletus: `8790`)

> Varmenne on voimassa **nimelle**, ei portille. Jos sinulla on jo varmenne verkkotunnuksellesi, esim.
> toiselle palvelulle, PaCo voi käyttää samoja tiedostoja **vain luku**-oikeudella.

## 1. Koodin haku ja konfigurointi

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Muuttuja | Merkitys |
|---|---|
| `PACO_PUBLIC_URL` | Osoite, jolla lasten tietokoneet saavuttavat palvelimen, esim. `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Portti isäntäkoneella (reitittimen portinohjaus tähän porttiin) |
| `PACO_TLS_DIR` | Kansio, jossa PEM-tiedostot ovat (liitetään vain luku -tilaan) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Varmeneketjun ja avaimen tiedostonimet tässä kansiossa |
| `PACO_DATA_DIR` | Datakansio (tietokanta, allekirjoitusavain). **Varmuuskopioi!** |
| `PACO_UID` / `PACO_GID` | Käyttäjä, jolle datakansio kuuluu ja joka saa lukea TLS-tiedostot (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Master-avain** (`openssl rand -base64 32`). Salaa kaikki tallennetut salaisuudet (2FA, hätäkoodit,
perheavaimet, allekirjoitusavaimet). Se ei ole tarkoituksella datakansion sisällä – pelkkä datakansion kopio on
näin arvoton. Säilytä se myös salasananhallintaohjelmassa. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Käynnistys

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

Ensimmäinen käännös kestää muutaman minuutin. Se kääntää palvelimen **ja** Windows-asennusohjelman.

Ensimmäisellä käynnistyksellä palvelin luo **allekirjoitusavaimen** `policy-signing-key.pem` datakansioon. Kaikki lasten
tietokoneet luottavat juuri tähän avaimeen. Jos se katoaa, kaikki laitteet on paritettava uudelleen, joten se kuuluu
varmuuskopioon (katso [Ylläpito](operations.md)).

## Push-ilmoitukset (ntfy)

Compose-pino käynnistää lisäksi oman [ntfy](https://ntfy.sh)-palvelimen (säiliö `paco-ntfy`). Kertaluonteinen asennus:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Anonyymit käyttäjät saavat vain **lukea**, lähettäminen tapahtuu vain PaCon tokenilla. Jokainen perhe saa salaisen,
satunnaisen aiheen. Vanhemmat määrittävät sovelluksen **Puhelinilmoitukset**-kohdasta verkkosivustolla (ohje QR-koodilla).

## Valinnainen: Vartija kotiverkossa

Jos lasten tietokoneet ovat (ainakin joskus) **samassa verkossa kuin palvelin**, pieni lisäsäiliö
(`paco-lan-watch`) voi ilmoittaa, jos siellä oleva tietokone on päällä mutta PaCo ei kuule siitä – esimerkiksi koska se
on sammutettu tai käynnistetty toinen käyttöjärjestelmä. Vanhemmat saavat push-ilmoituksen 15 minuutin kuluttua
(ohitettavissa laitekohtaisesti). Toisissa verkoissa oleville tietokoneille vartija ei ole hyödyllinen – siihen on
varoitus muutaman päivän yhteyden puuttumisen jälkeen.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Toimintaperiaate: Vartija kysyy minuutin välein ARP:lla, mitkä laiteosoitteet (MAC) vastaavat verkossa – ARP:hon
vastaavat kaikki päällä olevat laitteet myös Windows-palomuurin takana. Se toimii siksi isäntäverkossa ainoalla
oikeudella `NET_RAW` ja lähettää vain osoiteluettelon (tokenilla) PaColle. PaCo vertaa niitä omien tietokoneiden
ilmoittamiin osoitteisiin eikä tallenna mitään muista laitteista. Ennen lepotilaa tietokone kirjautuu hetkeksi ulos,
jotta verkko-ohjain, joka vastaa unessa, ei aiheuta väärää hälytystä. Odotusaikaa voi muuttaa asetuksella
`PaCo__LanSilentMinutes`.

## 3. Reititin

Ohjaa TCP-portit `PACO_PORT` (verkkosivusto, oletus 8790) ja `PACO_NTFY_PORT` (push, oletus 8792) palvelimelle.
Testaa ulkopuolelta, esim. puhelimella ilman Wi-Fiä:
`https://<osoite>:8790` näyttää kirjautumissivun, ja lukkosymbolin tulee olla kelvollinen.

## 4. Super-adminin luominen

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Tulosteessa on **tilapäinen salasana**. Ensimmäisellä kirjautumisella sinun pitää:

1. asettaa oma salasana (vähintään 12 merkkiä) ja
2. määrittää todennussovellus (Google Authenticator, Microsoft Authenticator, Aegis …) ja tallentaa hätäkoodit.

Pääsy menetetty? `admin-reset` nollaa salasanan ja 2FA:n:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Vanhempien kutsuminen

**Hallinta → Kutsu vanhemmat**: Syötä nimi, sähköposti ja perhe (uusi tai olemassa oleva) ja lähetä luotu linkki
esim. viestisovelluksella. Linkki on voimassa 7 päivää ja toimii vain kerran. Näin vanhemmat asettavat salasanansa
ja määrittävät 2FA:n.

## Päivitykset

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Tietokantamuutokset otetaan automaattisesti käyttöön käynnistyksen yhteydessä. Lasten tietokoneet päivität käynnistämällä
uuden asennusohjelman tietokoneella ja valitsemalla **Päivitä** (katso [Lasten tietokone](client-install.md)).

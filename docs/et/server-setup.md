<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Serveri seadistamine

PaCo server töötab Dockeri konteinerina koduse Linuxi serveri/NAS peal. See pakub ise HTTPS-i, reverse-proxys pole vaja.

> **Lihtsam viis:** Windowsile (Docker Desktop) ja Linuxile on olemas valmis image ja seadistus-skript, mis
> seadistab automaatselt DuckDNS aadressi, Let's Encrypt sertifikaadi, UPnP pordi avamise, push-teavitused ja esimese ligipääsu:
> [deploy/easy](easy-setup.md) (saadaval iga release'i juures failina `PaCo-Server-Einfach.zip`). See juhend kirjeldab
> käsitsi seadistamist, nt kasutades oma sertifikaati.

## Eeltingimused

- Linuxi server Dockeri ja Docker Compose'iga
- Aadress, mille kaudu server on internetist kättesaadav, nt DynDNS nagu DuckDNS
- Kehtiv TLS-sertifikaat sellele aadressile PEM-failidena (sertifikaadi ahel ja privaatvõti), nt Let's Encryptilt
  `acme.sh` abil DNS-challenge'i meetodil
- Vaba TCP-port, mis on ruuteris suunatud serverisse (vaikimisi: `8790`)

> Sertifikaat kehtib **nime**, mitte pordi jaoks. Kui sul on juba domeeni jaoks sertifikaat, nt teise teenuse jaoks,
> saab PaCo kasutada samu faile **ainult lugemiseks**.

## 1. Koodi hankimine ja seadistamine

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Muutuja | Tähendus |
|---|---|
| `PACO_PUBLIC_URL` | Aadress, mille kaudu laste arvutid serverit tabavad, nt `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Port hostil (ruuteri suunamine sellele pordile) |
| `PACO_TLS_DIR` | Kaust PEM-failidega (kaasatud ainult lugemiseks) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Sertifikaadi ahela ja võtme failinimed selles kaustas |
| `PACO_DATA_DIR` | Andmete kaust (andmebaas, allkirjastusvõti). **Varunda!** |
| `PACO_UID` / `PACO_GID` | Kasutaja, kellele kuulub andmete kaust ja kes tohib lugeda TLS-faile (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Peavõti** (`openssl rand -base64 32`). Krüpteerib kõik salvestatud saladused (2FA, hädaolukorra koodid, perekonna võtmed, allkirjastusvõtmed). Teadlikult **ei asu** andmete kaustas – seega on andmete kausta koopia üksi väärtusetu. Hoia seda lisaks paroolihalduris. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Käivitamine

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

Esmakordsel ehitamisel kulub mõni minut. Ehitatakse server **ja** Windowsi installiprogramm.

Esimesel käivitamisel loob server andmete kausta **allkirjastusvõtme** `policy-signing-key.pem`. Kõik laste arvutid
usaldavad just seda võtit. Kui see kaob, tuleb kõik seadmed uuesti siduda, mistõttu kuulub see varundusse (vaata [Operatsioon](operations.md)).

## Push-teavitused (ntfy)

Compose stack käivitab lisaks oma [ntfy](https://ntfy.sh) serveri (konteiner `paco-ntfy`). Ühekordne seadistus:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Anonüümsed kasutajad tohivad ainult **lugeda**, saatmine toimub ainult PaCo tokeniga. Iga perekond saab salajase,
juhusuhtelise teema. Vanemad seadistavad rakenduse veebisaidil **Mobiili teavituste** kaudu (juhend QR-koodiga).

## Valikuline: Valve koduvõrgus

Kui laste arvutid asuvad (vähemalt mõnikord) **samal võrgul kui server**, võib väike lisakonteiner
(`paco-lan-watch`) teatada, kui arvuti on seal sisse lülitatud, kuid PaCo selle suhtes vaikib – nt kuna see
lüliti välja või käivitati teine operatsioonisüsteem. Vanemad saavad siis 15 minuti pärast push-teavituse
(seadmekaaluliselt väljalülitatav). Teistes võrkudes olevate arvutite jaoks valve midagi ei tee – selleks on hoiatus
pärast mõne päeva pikkust kontakti puudumist.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Kuidas see töötab: Valve küsib iga minuti tagant ARP-i abil, millised riistvariaadressid (MAC) võrgus vastavad – ARP-ile
vastab iga sisselülitatud seade, isegi Windowsi tulemüüri taga. Seetõttu töötab see hostivõrgus ainuõigusega `NET_RAW`
ja saadab PaCo-le ainult aadresside loendi (koos tokeniga). PaCo võrdleb neid aadresse, mida oma arvutid teatavad,
ja ei salvesta midagi teiste seadmete kohta. Enne uinerežiimi lülitumist logib arvuti lühidalt välja, et vältida
valehäiret juhul, kui võrgukaart vastab une ajal endiselt. Ooteaega saab muuta muutujaga `PaCo__LanSilentMinutes`.

## 3. Ruuter

Suuna TCP-pordid `PACO_PORT` (veebisait, vaikimisi 8790) ja `PACO_NTFY_PORT` (push, vaikimisi 8792) serverisse.
Testi väljastpoolt, nt telefonist ilma WiFi-ühenduseta:
`https://<aadress>:8790` peab näitama sisselogimislehte kehtiva lukusümboliga.

## 4. Super-admini loomine

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Väljund sisaldab **ajutist parooli**. Esimesel sisselogimisel pead sa:

1. määrama oma parooli (vähemalt 12 tähemärki) ja
2. seadistama autentikaatori rakenduse (Google Authenticator, Microsoft Authenticator, Aegis …) ning kirja panema hädaolukorra koodid.

Ligipääs kaotatud? `admin-reset` nullib parooli ja 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Vanemate kutsumine

**Haldus → Kutsu vanemad**: sisesta nimi, e-post ja perekond (uus või olemasolev) ning saada loodud link
nt sõnumisõnumiga. Link kehtib 7 päeva ja toimib ainult korra. Sellega määravad vanemad oma parooli
ja seadistavad 2FA.

## Uuendused

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Andmebaasi muutused rakendatakse automaatselt käivitamisel. Laste arvutite uuendamiseks käivita arvutis uus
installiprogramm ja vali **Uuenda** (vaata [Lapse arvuti](client-install.md)).

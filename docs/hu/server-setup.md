<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Szerver beállítása

A PaCo szerver Docker-konténerként fut egy otthoni szerveren/NAS-on Linux alatt. Maga HTTPS-t használ, nincs szükség
fordított proxyra.

> **Egyszerűbb megoldás:** Windows (Docker Desktop) és Linux esetén elérhető egy kész image és egy beállító szkript, amely
> automatikusan beállítja a DuckDNS címet, a Let's Encrypt tanúsítványt, az UPnP porttovábbítást, a push értesítéseket és az első hozzáférést:
> [deploy/easy](easy-setup.md) (minden kiadásnál `PaCo-Server-Einfach.zip` néven). Az itt található útmutató a
> kézi beállítás menete, pl. saját tanúsítvánnyal.

## Előfeltételek

- Linux szerver Dockerrel és Docker Compose-szal
- Egy cím, amelyen a szerver elérhető az internetről, pl. DynDNS mint a DuckDNS
- Érvényes TLS-tanúsítvány ehhez a címhez PEM fájlokként (tanúsítványlánc és privát kulcs), pl.
  Let's Encrypt által `acme.sh` segítségével DNS-challenge módszerrel
- Egy szabad TCP-port, amely a routeren továbbításra kerül a szerverre (alapértelmezett: `8790`)

> A tanúsítvány az **névre** vonatkozik, nem a portra. Ha már van tanúsítványod a domainhez, pl.
> másik szolgáltatáshoz, a PaCo ugyanazokat a fájlokat **csak olvashatóan** használhatja.

## 1. Kód letöltése és konfigurálása

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Változó | Jelentés |
|---|---|
| `PACO_PUBLIC_URL` | Az a cím, amelyen a gyerekek számítógépei elérik a szervert, pl. `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Port a hoszton (router továbbítása erre a portra) |
| `PACO_TLS_DIR` | Mappa a PEM fájlokkal (csak olvashatóan csatolva) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | A tanúsítványlánc és a kulcs fájlnevei ebben a mappában |
| `PACO_DATA_DIR` | Adatmappa (adatbázis, aláírási kulcs). **Mentsd le!** |
| `PACO_UID` / `PACO_GID` | Az a felhasználó, amelyik birtokolja az adatmappát és olvashatja a TLS fájlokat (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Főkulcs** (`openssl rand -base64 32`). Titkosítja az összes tárolt titkot (2FA, vészkódok, családi kulcsok, aláírási kulcs). Szándékosan **nem** az adatmappában van – így az adatmappa másolata önmagában értéktelen. Emellett tartsd jelszókezelőben. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Indítás

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

Az első build néhány percig tart. Felépíti a szervert **és** a Windows telepítőprogramot.

Az első indításkor a szerver létrehozza az **aláírási kulcsot** `policy-signing-key.pem` néven az adatmappában. Minden gyerekek
számítógépe pontosan ennek a kulcsnak hisz. Ha elveszik, minden eszközt újra párosítani kell, ezért szerepelnie kell a
backupben (lásd [Üzemeltetés](operations.md)).

## Push értesítések (ntfy)

A Compose stack indít egy saját [ntfy](https://ntfy.sh) szervert is (`paco-ntfy` konténer). Egyszeri beállítás:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Az anonim felhasználók csak **olvasni** tudnak, a küldés csak a PaCo tokenjével történik. Minden család kap egy titkos, véletlenszerű
csatornát. A szülők az alkalmazást a weboldalon keresztül állítják be a **Telefon-értesítések** menüpont alatt (QR-kóddal ellátott útmutató).

## Opcionális: Őr az otthoni hálózatban

Ha a gyerekek számítógépei (legalábbis néha) a **szerverrel ugyanabban a hálózatban** vannak, egy kis kiegészítő konténer
(`paco-lan-watch`) jelezheti, ha egy PC be van kapcsolva ott, de a PaCo nem kommunikál vele – pl. mert le lett állítva vagy másik operációs rendszer indult el. Ilyenkor a szülők 15 perc után push értesítést kapnak
(eszközönként kikapcsolható). Más hálózatokban lévő PC-k esetén az őr nem használ – ezért van figyelmeztetés
néhány napos kapcsolat hiánya után.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Hogyan működik: Az őr minden percben ARP-vel kérdezi, mely hardveres címek (MAC) válaszolnak a hálózatban – az ARP-re
minden bekapcsolt eszköz válaszol, még a Windows tűzfal mögött is. Ezért a hoszt hálózatában fut, egyetlen jogosultsággal `NET_RAW`, és csak a címlistát (tokennel) küldi el a PaCo-nak. A PaCo összehasonlítja ezeket azokkal a címekkel, amelyeket a saját PC-k jelentenek, és más eszközökről nem tárol adatot. Alvó mód előtt a PC röviden lejelentkezik, hogy egy alvás közben is válaszoló hálózati kártya ne okozzon hamis riasztást.
A `PaCo__LanSilentMinutes` beállítással módosítható a várakozási idő.

## 3. Router

Továbbítsd a TCP-portokat: `PACO_PORT` (weboldal, alapértelmezett 8790) és `PACO_NTFY_PORT` (push, alapértelmezett 8792) a szerverre. Külső teszt, pl. telefonról Wi-Fi nélkül:
`https://<cím>:8790`-nek meg kell jelenítenie a bejelentkező oldalt, érvényes lakat ikonnal.

## 4. Főadmin létrehozása

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

A kimenet tartalmaz egy **ideiglenes jelszót**. Az első bejelentkezéskor:

1. állíts be saját jelszót (legalább 12 karakter) és
2. állíts be hitelesítő alkalmazást (Google Authenticator, Microsoft Authenticator, Aegis …) és jegyezd fel a vészkódokat.

Elveszett a hozzáférés? Az `admin-reset` visszaállítja a jelszót és a 2FA-t:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Szülők meghívása

**Kezelés → Szülők meghívása**: Írd be a nevet, e-mailt és családot (új vagy meglévő), és küldd el a generált linket
pl. üzenetküldővel. A link 7 napig érvényes és csak egyszer használható. Így a szülők beállítják jelszavukat
és konfigurálják a 2FA-t.

## Frissítések

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Az adatbázis-változásokat az indításnál automatikusan alkalmazza. A gyerekek számítógépeit úgy frissíted, hogy elindítod az új
telepítőprogramot a PC-n és kiválasztod a **Frissítés** lehetőséget (lásd [Gyerekek PC-je](client-install.md)).

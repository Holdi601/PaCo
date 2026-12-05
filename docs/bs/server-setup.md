<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Postavljanje servera

PaCo server radi kao Docker kontejner na kućnom serveru/NAS-u sa Linuxom. Sam poslužuje HTTPS, reverse proxy nije potreban.

> **Jednostavnije je:** Za Windows (Docker Desktop) i Linux postoji gotova slika i skripta za podešavanje koja sama
> postavlja DuckDNS adresu, Let's Encrypt sertifikat, UPnP prosljeđivanje portova, push obavijesti i prvi pristup:
> [deploy/easy](easy-setup.md) (kao `PaCo-Server-Einfach.zip` u svakom izdanju). Ovaj vodič opisuje
> ručni postupak, npr. sa vlastitim sertifikatom.

## Preduvjeti

- Linux server sa Dockerom i Docker Composeom
- Adresa pod kojoj je server dostupan s interneta, npr. DynDNS kao DuckDNS
- Važeći TLS sertifikat za tu adresu u PEM formatu (lanac certifikata i privatni ključ), npr. od Let's Encrypta putem
  `acme.sh` sa DNS izazovom
- Slobodan TCP port prosljeđen s rutera na server (zadano: `8790`)

> Sertifikat vrijedi za **ime**, ne za port. Ako već imaš sertifikat za svoju domenu, npr. za drugi servis, PaCo može
> koristiti iste datoteke **samo za čitanje**.

## 1. Preuzimanje koda i podešavanje

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Varijabla | Značenje |
|---|---|
| `PACO_PUBLIC_URL` | Adresa kojom dječji računari pristupaju serveru, npr. `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Port na hostu (prosljeđivanje s rutera na ovaj port) |
| `PACO_TLS_DIR` | Mapa sa PEM datotekama (montira se samo za čitanje) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Nazivi datoteka lanca certifikata i ključa u ovoj mapi |
| `PACO_DATA_DIR` | Mapa podataka (baza podataka, ključevi potpisa). **Napravi sigurnosnu kopiju!** |
| `PACO_UID` / `PACO_GID` | Korisnik kojem pripada mapa podataka i koji smije čitati TLS datoteke (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Glavni ključ** (`openssl rand -base64 32`). Šifrira sve pohranjene tajne (2FA, hitni kodovi, obiteljski ključevi, ključevi potpisa). Namjerno se **ne** nalazi u mapi podataka – kopija mape podataka sama po sebi je time bezvrijedna. Dodatno ga čuvaj u upravitelju lozinki. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Pokretanje

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

Prvo izgradnja traje nekoliko minuta. Gradi server **i** Windows instalacijski program.

Pri prvom pokretanju server generira **ključ potpisa** `policy-signing-key.pem` u mapi podataka. Svi dječji računari
vjeruju upravo ovom ključu. Ako se izgubi, sve uređaje treba ponovno povezati, stoga ga obavezno uključi u
sigurnosnu kopiju (vidi [Rad](operations.md)).

## Push obavijesti (ntfy)

Compose stack dodatno pokreće vlastiti [ntfy](https://ntfy.sh) server (kontejner `paco-ntfy`). Jednom:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Anonimni korisnici smiju samo **čitati**, slanje je moguće samo s PaCo tokenom. Svaka obitelj dobiva tajnu, slučajnu
temu. Roditelji postavljaju aplikaciju putem **Obavijesti na mobitelu** na web stranici (upute s QR kodom).

## Opcionalno: Nadzornik u kućnoj mreži

Ako se dječji računari (barem ponekad) nalaze u **istoj mreži kao i server**, mali dodatni kontejner
(`paco-lan-watch`) može prijaviti kada je neki PC tamo uključen, a PaCo o tome šuti – npr. jer je isključen ili je
pokrenut drugi operativni sustav. Roditelji tada nakon 15 minuta dobivaju push poruku
(po uređaju se može isključiti). Za PC-eve u drugim mrežama nadzornik ne pomaže – za to postoji upozorenje nakon
nekoliko dana bez kontakta.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Kako radi: Nadzornik svake minute putem ARP-a provjerava koje hardverske adrese (MAC) odgovaraju u mreži – ARP
odgovara svaki uključen uređaj, čak i iza Windows vatrozida. Zato radi u host mreži s jedinom dozvolom `NET_RAW`
i šalje samo popis adresa (s tokenom) PaCo-u. PaCo ih uspoređuje s adresama koje javljaju vlastiti PC-evi i ne
pohranjuje ništa o drugim uređajima. Prije stanja mirovanja se PC kratko odjavi, kako mrežna kartica koja nastavlja
odgovarati tijekom spavanja ne bi izazvala lažnu uzbunu. S `PaCo__LanSilentMinutes` možeš promijeniti vrijeme čekanja.

## 3. Ruter

Prosljedi TCP portove `PACO_PORT` (web stranica, zadano 8790) i `PACO_NTFY_PORT` (push, zadano 8792) na server.
Test izvana, npr. s mobitela bez Wi-Fi-ja:
`https://<adresa>:8790` mora prikazati stranicu za prijavu, s valjanim simbolom katanca.

## 4. Stvaranje super-admina

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Izlaz sadrži **privremenu lozinku**. Pri prvoj prijavi moraš:

1. postaviti vlastitu lozinku (najmanje 12 znakova) i
2. postaviti aplikaciju za autentifikaciju (Google Authenticator, Microsoft Authenticator, Aegis …) i zabilježiti hitne kodove.

Izgubio/la si pristup? `admin-reset` resetira lozinku i 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Pozivanje roditelja

**Upravljanje → Pozovi roditelje**: unesi ime, e-mail i obitelj (novu ili postojeću) i pošalji generiranu poveznicu
npr. putem poruka. Poveznica vrijedi 7 dana i radi samo jednom. Na taj način roditelji postavljaju svoju lozinku
i podešavaju 2FA.

## Ažuriranja

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Promjene baze podataka se automatski primjenjuju pri pokretanju. Dječje računare ažuriraš tako da na PC-u pokreneš novi
instalacijski program i odabereš **Ažuriraj** (vidi [Dječji PC](client-install.md)).

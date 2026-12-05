<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Postavljanje poslužitelja

PaCo server radi kao Docker kontejner na kućnom poslužitelju/NAS-u s Linuxom. Sam uspostavlja HTTPS vezu, obrnuti proxy nije potreban.

> **Jednostavnije:** Za Windows (Docker Desktop) i Linux postoji gotova slika i skripta za postavljanje koja sama
> konfigurira DuckDNS adresu, Let's Encrypt certifikat, UPnP prosljeđivanje porta, push obavijesti i prvi pristup:
> [deploy/easy](easy-setup.md) (kao `PaCo-Server-Einfach.zip` u svakom izdanju). Ovaj vodič opisuje
> ručni postupak, npr. s vlastitim certifikatom.

## Preduvjeti

- Linux poslužitelj s Dockerom i Docker Composeom
- Adresa na kojoj je poslužitelj dostupan s interneta, npr. DynDNS poput DuckDNS-a
- Valjani TLS certifikat za tu adresu u PEM datotekama (lanac certifikata i privatni ključ), npr. od Let's Encrypta putem `acme.sh` s DNS izazovom
- Slobodan TCP port, prosljeđen na poslužitelj putem usmjerivača (zadano: `8790`)

> Certifikat vrijedi za **naziv**, a ne za priključak. Ako već imaš certifikat za svoju domenu, npr. za
> drugu uslugu, PaCo može koristiti iste datoteke **samo za čitanje**.

## 1. Preuzimanje i konfiguracija koda

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Varijabla | Značenje |
|---|---|
| `PACO_PUBLIC_URL` | Adresa putem koje dječji računala dosežu server, npr. `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Port na hostu (preusmjeravanje s rutera na ovaj port) |
| `PACO_TLS_DIR` | Mapa s PEM datotekama (montira se samo za čitanje) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Nazivi datoteka lanca certifikata i ključa u ovoj mapi |
| `PACO_DATA_DIR` | Mapa podataka (baza podataka, potpisni ključevi). **Napravite sigurnosnu kopiju!** |
| `PACO_UID` / `PACO_GID` | Korisnik kojem pripada mapa podataka i koji smije čitati TLS datoteke (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Glavni ključ** (`openssl rand -base64 32`). Šifrira sve spremljene tajne (2FA, hitni kodovi, obiteljski ključevi, potpisni ključevi). Namjerno se **ne** nalazi u mapi podataka – kopija mape podataka sama po sebi je time beskorisna. Dodatno ga čuvajte u upravitelju lozinkama. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Pokretanje

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

Prvo izgradnja traje nekoliko minuta. Izgrađuje server **i** Windows instalacijski program.

Pri prvom pokretanju server generira **ključ potpisa** `policy-signing-key.pem` u podatkovnom direktoriju. Sva dječja računala
vjeruju upravo tom ključu. Ako se izgubi, sve uređaje morate ponovno povezati, stoga ga obavezno uključite u
sigurnosnu kopiju (pogledajte [Rad](operations.md)).

## Push-obavijesti (ntfy)

Compose-stack pokreće dodatno vlastiti [ntfy](https://ntfy.sh) poslužitelj (kontejner `paco-ntfy`). Jednom:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Anonimni korisnici smiju samo **čitati**, a slanje se vrši isključivo putem PaCo tokena. Svaka obitelj dobiva tajnu, nasumičnu
temu. Roditelji postavljaju aplikaciju putem **obavijesti na mobitelu** na web stranici (upute s QR kodom).

## Opcional: Čuvar u kućnoj mreži

Ako su dječja računala (barem ponekad) u **istoj mreži kao i poslužitelj**, mali dodatni kontejner
(`paco-lan-watch`) može prijaviti kada je neko računalo uključeno, a PaCo o tome šuti – npr. jer je isključen
ili je pokrenut drugi operativni sustav. Roditelji tada nakon 15 minuta dobivaju push poruku
(isključivo po uređaju). Za računala u drugim mrežama čuvar ne pomaže – za to postoji upozorenje nakon
nekoliko dana bez kontakta.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Kako funkcionira: Čuvar svake minute putem ARP-a provjerava koje hardverske adrese (MAC) odgovaraju u mreži – ARP
odgovara svaki uključen uređaj, čak i iza Windows vatrozida. Zato radi u host mreži s jedinom dozvolom `NET_RAW` i šalje samo popis adresa (s tokenom) na PaCo. PaCo uspoređuje te adrese s adresama koje prijavljuju vlastiti PC-ovi i ne sprema ništa o drugim uređajima. Prije stanja mirovanja se PC kratko odjavi, kako mrežna kartica koja nastavlja odgovarati tijekom spavanja ne bi izazvala lažni alarm. Vrijeme čekanja može se promijeniti pomoću
`PaCo__LanSilentMinutes`.

## 3. Router

Proslijedi TCP-portove `PACO_PORT` (web stranica, zadano 8790) i `PACO_NTFY_PORT` (push obavijesti, zadano 8792) na poslužitelj. Testiraj izvana, npr. s mobitela bez Wi-Fi-ja:
`https://<adresa>:8790` mora prikazati stranicu za prijavu s valjanim simbolom katanca.

## 4. Kreiranje super-admina

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Izlaz sadrži **privremenu lozinku**. Pri prvoj prijavi moraš:

1. postavite vlastitu lozinku (najmanje 12 znakova) i
2. postavite aplikaciju za autentifikaciju (Google Authenticator, Microsoft Authenticator, Aegis …) i zabilježite rezervne kodove.

Izgubili ste pristup? `admin-reset` resetira lozinku i 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Pozivanje roditelja

**Upravljanje → Pozovi roditelje**: Unesite ime, e-poštu i obitelj (novu ili postojeću) te pošaljite generiranu poveznicu
npr. putem poruka. Poveznica vrijedi 7 dana i može se koristiti samo jednom. Na taj način roditelji postavljaju svoju lozinku
i aktiviraju 2FA.

## Ažuriranja

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Promjene baze podataka automatski se primjenjuju pri pokretanju. Računala djece ažuriraš tako da na računalu pokreneš novi
instalacijski program i odabereš **Ažuriraj** (pogledaj [Računalo djeteta](client-install.md)).

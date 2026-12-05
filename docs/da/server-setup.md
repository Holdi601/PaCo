<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Opsætning af serveren

PaCo-serveren kører som en Docker-container på en hjemmeserver/NAS med Linux. Den taler selv HTTPS, en
reverse-proxy er ikke nødvendig.

> **Det er nemmere:** Til Windows (Docker Desktop) og Linux findes der et færdigt image og et opsætningsskript, der
> selv konfigurerer DuckDNS-adresse, Let's Encrypt-certifikat, UPnP-portvideregivelse, push-beskeder og den første adgang:
> [deploy/easy](easy-setup.md) (som `PaCo-Server-Einfach.zip` ved hver udgivelse). Vejledningen her er
> metoden manuelt, f.eks. med eget certifikat.

## Forudsætninger

- Linux-server med Docker og Docker Compose
- En adresse, hvor serveren kan nås fra internettet, f.eks. DynDNS som DuckDNS
- Et gyldigt TLS-certifikat for denne adresse som PEM-filer (certifikatkæde og privat nøgle), f.eks. fra
  Let's Encrypt via `acme.sh` med DNS-challenge
- En ledig TCP-port, der videresendes til serveren i routeren (standard: `8790`)

> Et certifikat gælder for **navnet**, ikke for porten. Har du allerede et certifikat til dit domæne, f.eks. til
> en anden tjeneste, kan PaCo genbruge de samme filer **kun læsbart**.

## 1. Hent koden og konfigurer

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Variabel | Betydning |
|---|---|
| `PACO_PUBLIC_URL` | Adresse, som børnenes PC'er når serveren på, f.eks. `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Port på værten (router-videresendelse til denne port) |
| `PACO_TLS_DIR` | Mappe med PEM-filerne (monteres skrivebeskyttet) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Filnavne for certifikatkæde og nøgle i denne mappe |
| `PACO_DATA_DIR` | Datamappe (database, signaturnøgle). **Sikkerhedskopiér!** |
| `PACO_UID` / `PACO_GID` | Bruger, som datamappen tilhører, og som må læse TLS-filerne (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Master-nøgle** (`openssl rand -base64 32`). Krypterer alle gemte hemmeligheder (2FA, nødkoder, familie-nøgler, signaturnøgler). Ligger bevidst **ikke** i datamappen – en kopi af datamappen alene er dermed værdiløs. Opbevar den desuden i en passwordmanager. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Start

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

Bygget tager nogle minutter første gang. Det bygger serveren **og** Windows-installationsprogrammet.

Ved første start genererer serveren **signaturnøglen** `policy-signing-key.pem` i datamappen. Alle børnenes PC'er
stoler netop på denne nøgle. Går den tabt, skal alle enheder parres igen, derfor hører den til i
backuppen (se [Drift](operations.md)).

## Push-beskeder (ntfy)

Compose-stakken starter desuden en egen [ntfy](https://ntfy.sh)-server (container `paco-ntfy`). Én gang:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Anonyme brugere må kun **læse**, der sendes kun med PaCos token. Hver familie får et hemmeligt, tilfældigt
emne. Forældrene konfigurerer appen via **Telefon-beskeder** på hjemmesiden (vejledning med QR-kode).

## Valgfrit: Vagt i hjemmenetværket

Står børnenes PC'er (i hvert fald nogle gange) i **samme netværk som serveren**, kan en lille ekstra-container
(`paco-lan-watch`) rapportere, hvis en PC er tændt der, men PaCo tier om den – f.eks. fordi den er slukket
eller et andet operativsystem er startet. Forældrene får så en push-besked efter 15 minutter
(kan deaktiveres pr. enhed). Til PC'er i andre netværk hjælper vagten intet – til det findes advarslen efter
nogle dage uden kontakt.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Sådan virker det: Vagten spørger hvert minut via ARP, hvilke hardwareadresser (MAC) der svarer i netværket – ARP
besvares af enhver tændt enhed, også bag Windows-firewallen. Den kører derfor i værtnetværket med den eneste
rettighed `NET_RAW` og sender kun listen over adresser (med token) til PaCo. PaCo sammenligner dem med
de adresser, som de egne PC'er rapporterer, og gemmer intet om andre enheder. Før dvalestatus melder PC'en sig kort af,
så et netværkskort, der fortsætter med at svare i søvn, ikke udløser en falsk alarm.
Med `PaCo__LanSilentMinutes` kan ventetiden ændres.

## 3. Router

Videresend TCP-portene `PACO_PORT` (hjemmeside, standard 8790) og `PACO_NTFY_PORT` (push, standard 8792) til serveren. Test udefra, f.eks. fra telefonen uden Wi-Fi:
`https://<adresse>:8790` skal vise loginsiden, med gyldigt låsesymbol.

## 4. Opret super-administrator

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Outputtet indeholder en **midlertidig adgangskode**. Ved første login skal du:

1. sætte en egen adgangskode (mindst 12 tegn) og
2. opsætte en authenticator-app (Google Authenticator, Microsoft Authenticator, Aegis …) og notere nødkoderne.

Adgang mistet? `admin-reset` nulstiller adgangskode og 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Invitér forældre

**Administration → Invitér forældre**: Indtast navn, e-mail og familie (ny eller eksisterende) og send det genererede link
f.eks. via en messenger. Linket er gyldigt i 7 dage og virker kun én gang. Dermed sætter forældrene deres adgangskode
og opsætter 2FA.

## Opdateringer

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Ændringer i databasen håndteres automatisk ved start. Du opdaterer børnenes PC'er ved at starte det nye
installationsprogram på PC'en og vælge **Opdater** (se [Børne-PC](client-install.md)).

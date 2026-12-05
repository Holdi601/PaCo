<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Server instellen

De PaCo-server draait als Docker-container op een thuisserver/NAS met Linux. Hij spreekt zelf HTTPS, een
reverse-proxy is niet nodig.

> **Het kan makkelijker:** Voor Windows (Docker Desktop) en Linux is er een kant-en-klaar image en een installatiescript dat
> DuckDNS-adres, Let's-Encrypt-certificaat, UPnP-poortforwarding, push en de eerste toegang zelf instelt:
> [deploy/easy](easy-setup.md) (als `PaCo-Server-Einfach.zip` bij elke release). Deze handleiding is de
> handmatige weg, bijv. met eigen certificaat.

## Vereisten

- Linux-server met Docker en Docker Compose
- Een adres waarop de server vanuit het internet bereikbaar is, bijv. DynDNS zoals DuckDNS
- Een geldig TLS-certificaat voor dit adres als PEM-bestanden (certificaatketen en privésleutel), bijv. van
  Let's Encrypt via `acme.sh` met DNS-challenge
- Een vrije TCP-poort, in de router doorgestuurd naar de server (standaard: `8790`)

> Een certificaat geldt voor de **naam**, niet voor de poort. Heb je al een certificaat voor je domein, bijv. voor
> een andere dienst, dan kan PaCo dezelfde bestanden **alleen-lezend** gebruiken.

## 1. Code ophalen en configureren

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Variabele | Betekenis |
|---|---|
| `PACO_PUBLIC_URL` | Adres waarop de kinder-pc's de server bereiken, bijv. `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Poort op de host (router-forwarding naar deze poort) |
| `PACO_TLS_DIR` | Map met de PEM-bestanden (wordt read-only gemount) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Bestandsnamen van certificaatketen en sleutel in deze map |
| `PACO_DATA_DIR` | Gegevensmap (database, signatuursleutel). **Back-up maken!** |
| `PACO_UID` / `PACO_GID` | Gebruiker die eigenaar is van de gegevensmap en de TLS-bestanden mag lezen (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Hoofdsleutel** (`openssl rand -base64 32`). Versleutelt alle opgeslagen geheimen (2FA, noodcodes, familiesleutels, signatuursleutel). Bewust **niet** in de gegevensmap – een kopie van alleen de gegevensmap is daardoor waardeloos. Bewaar hem ook in je wachtwoordmanager. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Starten

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

De build duurt bij de eerste keer enkele minuten. Hij bouwt de server **en** het Windows-installatieprogramma.

Bij de eerste start genereert de server de **signatuursleutel** `policy-signing-key.pem` in de gegevensmap. Alle kinder-pc's
vertrouwen precies op deze sleutel. Raakt hij verloren, moeten alle apparaten opnieuw gekoppeld worden, daarom hoort hij in
de back-up (zie [Beheer](operations.md)).

## Push-meldingen (ntfy)

De Compose-stack start ook een eigen [ntfy](https://ntfy.sh)-server (container `paco-ntfy`). Eenmalig:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Anonieme gebruikers mogen alleen **lezen**, verzenden gebeurt alleen met het token van PaCo. Elke familie krijgt een geheime, willekeurige
onderwerpregel. De ouders stellen de app in via **Mobiele meldingen** op de website (handleiding met QR-code).

## Optioneel: Wacht in het thuisnetwerk

Staan kinder-pc's (op zijn minst soms) in **hetzelfde netwerk als de server**, kan een kleine extra-container
(`paco-lan-watch`) melden wanneer een pc daar aanstaat, maar PaCo erover zwijgt – bijvoorbeeld omdat deze is uitgeschakeld
of een ander besturingssysteem is gestart. De ouders krijgen dan na 15 minuten een push-melding
(per apparaat uitschakelbaar). Voor pc's in andere netwerken brengt de wacht niets op – daarvoor is er de waarschuwing na
een paar dagen zonder contact.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Hoe het werkt: De wacht vraagt elke minuut via ARP welke hardware-adressen (MAC) in het netwerk reageren – ARP
beantwoordt elk aanstaand apparaat, ook achter de Windows-firewall. Hij draait daarom in het host-netwerk met de enige
rechten `NET_RAW` en stuurt alleen de lijst van adressen (met token) naar PaCo. PaCo vergelijkt deze met
de adressen die de eigen pc's melden, en slaat over andere apparaten niets op. Voor de slaapstand meldt de pc zich kort af,
zodat een netwerkkaart die in slaapstand blijft reageren geen vals alarm veroorzaakt. Met
`PaCo__LanSilentMinutes` kun je de wachttijd aanpassen.

## 3. Router

Stuur de TCP-poorten `PACO_PORT` (website, standaard 8790) en `PACO_NTFY_PORT` (push, standaard 8792) door naar de server. Test van buitenaf, bijv. vanaf je telefoon zonder wifi:
`https://<adres>:8790` moet de inlogpagina tonen, met geldig slot-symbool.

## 4. Super-admin aanmaken

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

De uitvoer bevat een **tijdelijk wachtwoord**. Bij de eerste login moet je:

1. een eigen wachtwoord instellen (minimaal 12 tekens) en
2. een authenticator-app instellen (Google Authenticator, Microsoft Authenticator, Aegis …) en de noodcodes noteren.

Toegang verloren? `admin-reset` stelt het wachtwoord en 2FA opnieuw in:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Ouders uitnodigen

**Beheer → Ouders uitnodigen**: Naam, e-mailadres en familie (nieuw of bestaand) invullen en de gegenereerde link
bijv. via messenger sturen. De link is 7 dagen geldig en werkt slechts één keer. Hiermee stellen de ouders hun wachtwoord
in en richten ze 2FA in.

## Updates

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Database-wijzigingen worden bij het starten automatisch overgenomen. Je werkt de kinder-pc's bij door het nieuwe
installatieprogramma op de pc te starten en **Bijwerken** te kiezen (zie [Kinder-pc](client-install.md)).

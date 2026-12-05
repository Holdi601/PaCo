<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Server opriichten

De PaCo-Server leeft als Docker-Container op engem Heemservers/NAS mat Linux. Hie schwätzt selwer HTTPS, e
Reverse-Proxy ass net néideg.

> **Et geet méi einfach:** Fir Windows (Docker Desktop) an Linux gëtt et e fäerdeg Image an en Opriichtskript, dat
d DuckDNS-Adress, Let's-Encrypt-Zertifikat, UPnP-Portfreigab, Push an den éischten Zougang selwer opriicht:
> [deploy/easy](easy-setup.md) (als `PaCo-Server-Einfach.zip` bei all Release). D'Anleitung hei ass de
Wee vun Hand, z. B. mat engem eegene Zertifikat.

## Viraussetzungen

- Linux-Server mat Docker an Docker Compose
- Eng Adress, ënner där de Server aus dem Internet erreechbar ass, z. B. DynDNS wéi DuckDNS
- E gültegt TLS-Zertifikat fir dës Adress als PEM-Dateien (Zertifikatsketten a private Schlëssel), z. B. vun
  Let's Encrypt iwwer `acme.sh` mat DNS-Challenge
- E fräie TCP-Port, am Router op de Server weidergeleet (Standard: `8790`)

> E Zertifikat gëllt fir den **Numm**, net fir de Port. Wann s du scho e Zertifikat fir deng Domain hues, z. B. fir
> en aneren Déngscht, kann PaCo déi selwecht Dateien **nëmme liesend** benotzen.

## 1. Code holen a konfigurieren

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Variable | Bedeitung |
|---|---|
| `PACO_PUBLIC_URL` | Adress, wéi d'Kanner-PCen de Server erreechen, z. B. `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Port um Host (Router-Weiderleitung op dëse Port) |
| `PACO_TLS_DIR` | Dossier mat den PEM-Dateien (gëtt read-only agebonnen) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Dateinimm vun der Zertifikatsketten an dem Schlëssel an dësem Dossier |
| `PACO_DATA_DIR` | Daten-Dossier (Datenbank, Signaturschlëssel). **Sécheren!** |
| `PACO_UID` / `PACO_GID` | Benotzer, deem den Daten-Dossier gehéiert an deen d'TLS-Dateien liesen däerf (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Master-Schlëssel** (`openssl rand -base64 32`). Verschlësselt all gespäichert Geheimnisser (2FA, Noutfall-Coden, Familljen-Schlëssel, Signaturschlëssel). Ass bewosst **net** am Daten-Dossier – eng Kopie vum Daten-Dossier eleng ass doduerch wäertlos. Zousätzlech am Passwort-Manager opbewahren. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Starten

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

De Build dauert beim éischte Mol e puer Minutten. Hie baut de Server **an** d'Windows-Installatiounsprogramm.

Beim éischte Start erzeugt de Server de **Signaturschlëssel** `policy-signing-key.pem` am Daten-Dossier. All Kanner-PCen
vertrauen genau dësem Schlëssel. Wann hie verluer geet, mussen all Apparater nei gekoppelt ginn, dofir gehéiert en an
d Backup (kuckt [Betrib](operations.md)).

## Push-Benotzerungen (ntfy)

De Compose-Stack start zousätzlech e eegene [ntfy](https://ntfy.sh)-Server (Container `paco-ntfy`). Eemol:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Anonym Benotzer däerfen nëmmen **liesen**, gesent gëtt nëmme mat PaCo säin Token. All Famill kritt e geheime, zoufälleg
Thema. D'Elteren riichten d'App iwwer **Handy-Benotzerungen** op der Websäit an (Anleitung mat QR-Code).

## Optional: Wächter am Heemnetz

Stinn Kanner-PCen (zumindest heiansdo) am **selwechte Netz wéi de Server**, kann e klengen Zousaz-Container
(`paco-lan-watch`) mellen, wann e PC do ageschalt ass, PaCo dorop awer schwéigt – z. B. well et ofgeschalt gouf oder en anert Betribssystem gestart ass. D'Elteren kréien dann no 15 Minutten eng Push-Nofriicht
(pro Apparat ofschaltbar). Fir PCen an aneren Netzer bréngt de Wächter näischt – dofir gëtt et d'Warnung no
e puer Deeg ouni Kontakt.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Wéi et funktionnéiert: De Wächter freet all Minutt per ARP, wéi eng Hardware-Adressen (MAC) am Netz äntweren – ARP
äntwert all ageschalt Apparat, och hannert der Windows-Firewall. Hie leeft dofir am Host-Netz mat der
eenzeger Berechtigung `NET_RAW` a schéckt nëmmen d'Lëscht vun den Adressen (mat Token) un PaCo. PaCo vergläicht se mat
den Adressen, déi déi eegen PCen mellen, a späichert iwwer aner Apparater näischt. Virum Rouzoustand mellt sech
de PC kuerz of, fir datt eng Netzwierkkart, déi am Schlof weider äntwert, kee Feeler-Alarm ausléist. Mat
`PaCo__LanSilentMinutes` léisst sech d'Waardezäit änneren.

## 3. Router

Leet d'TCP-Ports `PACO_PORT` (Websäit, Standard 8790) an `PACO_NTFY_PORT` (Push, Standard 8792) op de Server weider. Test vun baussen, z. B. vum Handy ouni WLAN:
`https://<adresse>:8790` muss d'Login-Säit weisen, mat gültegem Schlass-Symbol.

## 4. Super-Admin unleeën

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

D'Ausgab enthält e **virleefegt Passwort**. Beim éischte Login muss du:

1. en eegent Passwort setzen (mindestens 12 Zeechen) an
2. eng Authenticator-App opriichten (Google Authenticator, Microsoft Authenticator, Aegis …) an d'Noutfall-Coden notéieren.

Zougang verluer? `admin-reset` setzt d'Passwort an 2FA zréck:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Elteren invitéieren

**Verwaltung → Elteren invitéieren**: Numm, E-Mail a Famill (nei oder bestoend) aschreiwen an de generéierte Link
z. B. per Messenger schécken. De Link ass 7 Deeg gülteg a funktionnéiert nëmmen eemol. Domat leeën d'Elteren hiert Passwort
fest an riichten 2FA an.

## Updates

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Datenbank-Ännerunge ginn beim Start automatesch iwwerholl. D'Kanner-PCen aktualiséiers du, andeems du dat neit
Installatiounsprogramm op dem PC startst an **Aktualiséieren** auswiels (kuckt [Kanner-PC](client-install.md)).

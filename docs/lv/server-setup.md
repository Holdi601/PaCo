<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Servera iestatīšana

PaCo serveris darbojas kā Docker konteiners Linux mājas serverī/NAS. Tas pats par sevi izmanto HTTPS, tāpēc reversais
proxys nav nepieciešams.

> **Vienkāršāk:** Windows (Docker Desktop) un Linux lietotājiem ir pieejams gatavs attēls un iestatīšanas skripts, kas
> automātiski iestata DuckDNS adresi, Let's Encrypt sertifikātu, UPnP porta atvēršanu, push paziņojumus un pirmo piekļuvi:
> [deploy/easy](easy-setup.md) (pieejams kā `PaCo-Server-Einfach.zip` katrā izlaidumā). Šeit aprakstītais ceļš ir
> manuālā metode, piemēram, ar savu sertifikātu.

## Priekšnoteikumi

- Linux serveris ar Docker un Docker Compose
- Adrese, pa kuru serveris ir pieejams no interneta, piemēram, DynDNS pakalpojums kā DuckDNS
- Derīgs TLS sertifikāts šai adresei PEM failu formātā (sertifikātu ķēde un privātā atslēga), piemēram, no
  Let's Encrypt izmantojot `acme.sh` ar DNS izaicinājumu
- Brīvs TCP ports, kas maršrutētājā pāradresēts uz serveri (noklusējums: `8790`)

> Sertifikāts ir derīgs **nosaukumam**, nevis portam. Ja tev jau ir sertifikāts savai domēna saitei, piemēram,
> citam pakalpojumam, PaCo var izmantot tos pašus failus tikai **lasīšanai**.

## 1. Koda iegūšana un konfigurēšana

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Mainīgais | Nozīme |
|---|---|
| `PACO_PUBLIC_URL` | Adrese, pa kuru bērnu datoru sasniedz serveri, piemēram, `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Ports uz resursdatora (maršrutētāja pāradresācija uz šo portu) |
| `PACO_TLS_DIR` | Mapa ar PEM failiem (pievienota tikai lasīšanai) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Sertifikātu ķēdes un atslēgas failu nosaukumi šajā mapē |
| `PACO_DATA_DIR` | Datu mape (datubāze, parakstīšanas atslēga). **Veidojiet rezerves kopijas!** |
| `PACO_UID` / `PACO_GID` | Lietotājs, kuram pieder datu mape un kurš drīkst lasīt TLS failus (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Galvenā atslēga** (`openssl rand -base64 32`). Šifrē visus glabātos noslēpumus (2FA, ārkārtas kodus, ģimenes atslēgas, parakstīšanas atslēgas). Apzināti **netiek** glabāta datu mapē – tāpēc tikai datu mapes kopija ir bezvērtīga. Papildus glabājiet to paroles pārvaldītājā. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Palaišana

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

Pirmā būvēšana aizņem dažas minūtes. Tiek būvēts serveris **un** Windows instalatora programma.

Pirmajā palaišanas reizē serveris izveido **parakstīšanas atslēgu** `policy-signing-key.pem` datu mapē. Visi bērnu datori
uzticas tieši šai atslēgai. Ja tā tiek zaudēta, visi ierīces ir jāsavieno no jauna, tāpēc tā jāiekļauj rezerves kopijā
(sk. [Darbība](operations.md)).

## Push paziņojumi (ntfy)

Compose steks papildus palaiž savu [ntfy](https://ntfy.sh) serveri (konteiners `paco-ntfy`). Vienreizēji:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Anonīmi lietotāji drīkst tikai **lasīt**, sūtīšana notiek tikai ar PaCo token. Katra ģimene saņem slepenu, nejaušu
tēmu. Vecāki iestata lietotni caur **Tālruņa paziņojumiem** vietnē (instrukcija ar QR kodu).

## Pēc izvēles: Sargs mājas tīklā

Ja bērnu datori (vismaz reizēm) atrodas **tajā pašā tīklā kā serveris**, mazs papildu konteiners
(`paco-lan-watch`) var ziņot, ja dators tur ir ieslēgts, bet PaCo par to klusē – piemēram, jo tas tika izslēgts vai
tika palaista cita operētājsistēma. Vecāki tad pēc 15 minūtēm saņem push paziņojumu
(katrai ierīcei atspējojams). Cita tīkla datoriem sargs nav noderīgs – tam ir brīdinājums pēc
dažām dienām bez kontakta.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Kā tas darbojas: Sargs ik minūti ar ARP vaicā, kuras aparatūras adreses (MAC) tīklā atbild – ARP
atbild jebkura ieslēgta ierīce, arī aiz Windows ugunsmūra. Tāpēc tas darbojas resursdatora tīklā ar vienīgo
tiesību `NET_RAW` un sūta tikai adrešu sarakstu (ar token) uz PaCo. PaCo salīdzina tos ar adresēm, ko ziņo paši datori,
un nesaglabā neko par citām ierīcēm. Pirms miega režīma dators īsi atslēdzas, lai tīkla karte, kas miega laikā turpina
atbildēt, neizraisītu viltus trauksmi. Ar `PaCo__LanSilentMinutes` var mainīt gaidīšanas laiku.

## 3. Maršrutētājs

Pāradresējiet TCP portus `PACO_PORT` (vietne, noklusējums 8790) un `PACO_NTFY_PORT` (push, noklusējums 8792) uz serveri. Testēšana no ārpuses, piemēram, no telefona bez Wi-Fi:
`https://<adrese>:8790` ir jāparāda pieteikšanās lapa ar derīgu atslēgas simbolu.

## 4. Super-admina izveide

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Izvade satur **pagaidu paroli**. Pirmajā pieslēgšanā tev ir:

1. iestatīt savu paroli (vismaz 12 rakstzīmes) un
2. iestatīt autentifikatora lietotni (Google Authenticator, Microsoft Authenticator, Aegis …) un pierakstīt ārkārtas kodus.

Zaudēta piekļuve? `admin-reset` atiestata paroli un 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Vecāku uzaicināšana

**Pārvaldība → Uzaicināt vecākus**: ievadiet vārdu, e-pastu un ģimeni (jauna vai esoša) un nosūtiet izveidoto saiti,
piemēram, ar ziņojummaiņu. Saite ir derīga 7 dienas un darbojas tikai vienu reizi. Tā vecāki iestata savu paroli
un konfigurē 2FA.

## Atjauninājumi

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Datubāzes izmaiņas tiek automātiski piemērotas palaišanas laikā. Bērnu datorus atjaunini, palaižot jauno
instalatora programmu datorā un izvēloties **Atjaunināt** (sk. [Bērnu dators](client-install.md)).

<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Serverio konfigūravimas

PaCo serveris veikia kaip Docker konteineris namų serveryje/NAS su Linux. Jis pats aptarnauja HTTPS, atvirkštinio proxy nereikia.

> **Paprasčiau:** Windows (Docker Desktop) ir Linux sistemoms yra paruoštas atvaizdas ir konfigūravimo skriptas, kuris
> automatiškai nustato DuckDNS adresą, Let's Encrypt sertifikatą, UPnP prievado perdavimą, pranešimus ir pirmąją prieigą:
> [deploy/easy](easy-setup.md) (kaip `PaCo-Server-Einfach.zip` kiekviename leidime). Šiame dokumente aprašytas
> rankinis būdas, pvz., su savo sertifikatu.

## Reikalavimai

- Linux serveris su Docker ir Docker Compose
- Adresas, kuriuo serveris pasiekiamas iš interneto, pvz., DynDNS kaip DuckDNS
- Galiojantis TLS sertifikatas šiam adresui PEM formatu (sertifikatų grandinė ir privatus raktas), pvz., gautas iš
  Let's Encrypt naudojant `acme.sh` su DNS patvirtinimu
- Laisvas TCP prievadas, nukreiptas maršrutizatoriuje į serverį (numatytasis: `8790`)

> Sertifikatas galioja **vardui**, o ne prievadui. Jei jau turi sertifikatą savo domenui, pvz., kitam servisui,
> PaCo gali naudoti tuos pačius failus tik **skaitymui**.

## 1. Kodo gavimas ir konfigūravimas

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Kintamasis | Reikšmė |
|---|---|
| `PACO_PUBLIC_URL` | Adresas, kuriuo vaikų kompiuteriai pasiekia serverį, pvz., `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Prievadas pagrindiniame kompiuteryje (maršrutizatoriaus nukreipimas į šį prievadą) |
| `PACO_TLS_DIR` | Aplankas su PEM failais (prijungiamas tik skaitymui) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Sertifikatų grandinės ir rakto failų pavadinimai šiame aplanke |
| `PACO_DATA_DIR` | Duomenų aplankas (duomenų bazė, parašų raktai). **Darykite atsargines kopijas!** |
| `PACO_UID` / `PACO_GID` | Naudotojas, kuriam priklauso duomenų aplankas ir kuris gali skaityti TLS failus (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Pagrindinis raktas** (`openssl rand -base64 32`). Šifruoja visus saugomus slaptažodžius (2FA, avarinius kodus, šeimos raktus, parašų raktus). Sąmoningai **nėra** duomenų aplanke – vien duomenų aplanko kopija be jo yra bevertė. Taip pat laikykite slaptažodžių tvarkyklėje. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Paleidimas

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

Pirmasis kūrimas trunka kelias minutes. Sukuriamas serveris **ir** Windows diegimo programa.

Pirmo paleidimo metu serveris sukuria **parašų raktą** `policy-signing-key.pem` duomenų aplanke. Visi vaikų kompiuteriai
pasitiki būtent šiuo raktu. Jei jis prarandamas, visus įrenginius reikia susieti iš naujo, todėl jį būtina įtraukti į
atsarginę kopiją (žr. [Eksploatavimas](operations.md)).

## Pranešimai (ntfy)

Compose stack paleidžia atskirą [ntfy](https://ntfy.sh) serverį (konteineris `paco-ntfy`). Vienkartinis nustatymas:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Anoniminiai vartotojai gali tik **skaityti**, siunčiama tik naudojant PaCo žetoną. Kiekviena šeima gauna slaptažodinį,
atsitiktinį temą. Tėvai sukonfigūruoja programėlę per **Telefono pranešimus** svetainėje (instrukcija su QR kodu).

## Papildomai: Stebėtojas vietiniame tinkle

Jei vaikų kompiuteriai (bent kartais) yra tame pačiame **tinkle kaip serveris**, mažas papildomas konteineris
(`paco-lan-watch`) gali pranešti, kai kompiuteris tame tinkle įjungtas, bet PaCo jo nemato – pvz., nes buvo išjungtas
arba paleista kita operacinė sistema. Tada tėvai po 15 minučių gauna push pranešimą
(kiekvienam įrenginiui galima išjungti). Kompiuteriams kituose tinkluose stebėtojas nenaudingas – tam skirta
įspėjimas po kelių dienų be ryšio.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Kaip tai veikia: Stebėtojas kas minutę per ARP tikrina, kurios fiziniai adresai (MAC) atsako tinkle – ARP atsako kiekvienas
įjungtas įrenginys, net jei už Windows ugniasienės. Todėl jis veikia pagrindiniame tinkle su vienintele teise `NET_RAW`
ir siunčia tik adresų sąrašą (su žetonu) į PaCo. PaCo palygina juos su adresais, kuriuos praneša patys kompiuteriai,
ir nieko neįrašo apie kitus įrenginius. Prieš miego režimą kompiuteris trumpai atsijungia, kad tinklo kortelė, kuri
miegodama vis dar atsako, nesukeltų klaidingo pavojaus signalo. Laiką galima keisti naudojant
`PaCo__LanSilentMinutes`.

## 3. Maršrutizatorius

Nukreipkite TCP prievadus `PACO_PORT` (svetainė, numatytasis 8790) ir `PACO_NTFY_PORT` (pranešimai, numatytasis 8792) į serverį. Patikrinkite iš išorės, pvz., telefonu be Wi-Fi:
`https://<adresas>:8790` turi rodyti prisijungimo puslapį su galiojančiu spynos simboliu.

## 4. Super administratoriaus sukūrimas

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Išvesties rezultate yra **laikinasis slaptažodis**. Pirmą kartą prisijungus reikia:

1. nustatyti savo slaptažodį (mažiausiai 12 ženklų) ir
2. sukonfigūruoti autentifikavimo programėlę (Google Authenticator, Microsoft Authenticator, Aegis …) bei užsirašyti avarinius kodus.

Praradote prieigą? `admin-reset` atstato slaptažodį ir 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Tėvų pakvietimas

**Administravimas → Pakviesti tėvus**: įveskite vardą, el. paštą ir šeimą (naują arba esamą) bei nusiųskite sugeneruotą nuorodą,
pvz., per žinučių siuntimo programėlę. Nuoroda galioja 7 dienas ir veikia tik vieną kartą. Taip tėvai nustato savo slaptažodį
ir sukonfigūruoja 2FA.

## Atnaujinimai

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Duomenų bazės pakeitimai taikomi automatiškai paleidimo metu. Vaikų kompiuterius atnaujinate paleisdami naują
diegimo programą kompiuteryje ir pasirinkdami **Atnaujinti** (žr. [Vaiko kompiuteris](client-install.md)).

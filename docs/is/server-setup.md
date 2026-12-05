<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Setja upp netþjón

PaCo-netþjónninn keyrir sem Docker-gámur á heimilistengingu/NAS með Linux. Hann talar HTTPS sjálfur, þörf er ekki á
öfugri proxy-þjóni.

> **Einfaldara er:** Fyrir Windows (Docker Desktop) og Linux er til tilbúin mynd og uppsetningarskript sem setur upp
> DuckDNS-netfang, Let's Encrypt-vottorð, UPnP-portfrígun, ýtnar tilkynningar og fyrstu aðganginn sjálft:
> [deploy/easy](easy-setup.md) (sem `PaCo-Server-Einfach.zip` í hverri útgáfu). Leiðbeiningarnar hér eru
> handvirk leiðin, t.d. með eigin vottorði.

## Kröfur

- Linux-netþjónn með Docker og Docker Compose
- Netfang þar sem netþjóninn er aðgengilegur frá internetinu, t.d. DynDNS eins og DuckDNS
- Gilt TLS-vottorð fyrir þetta netfang sem PEM-skrár (vottorðakeðja og einkalykill), t.d. frá
  Let's Encrypt í gegnum `acme.sh` með DNS-prófun
- Frjáls TCP-portur, vísaður á netþjóninn í leiðaranum (sjálfgefið: `8790`)

> Vottorð gildir fyrir **nafnið**, ekki portinn. Ef þú ert nú þegar með vottorð fyrir léninu þínu, t.d. fyrir
> annan þjónustu, getur PaCo notað sömu skrár **aðeins til lestrar**.

## 1. Fá kóða og stilla

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Breyta | Merking |
|---|---|
| `PACO_PUBLIC_URL` | Netfang sem börnin tengjast netþjóninum við, t.d. `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Portur á hýsli (leiðari vísar á þennan port) |
| `PACO_TLS_DIR` | Mappa með PEM-skrám (tengd read-only) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Skráanafnögn vottorðakeðju og lyklis í þessari möppu |
| `PACO_DATA_DIR` | Gögnamappa (gagnagrunnur, undirritunarlykill). **Taka afrit!** |
| `PACO_UID` / `PACO_GID` | Notandi sem á gögnamöppuna og má lesa TLS-skrár (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Aðal-lykill** (`openssl rand -base64 32`). Dulkóðar öll geymd leyndarmál (2FA, neyðarkóðar, fjölskyldulyklar, undirritunarlyklar). Er meðvitað **ekki** í gögnamöppunni – afrit af gögnamöppunni ein og sér er því gagnlaust. Geymið aukaafrit í lykilorðastjórnanda. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Ræsa

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

Byggingin tekur nokkrar mínútur í fyrsta skipti. Hún byggir netþjóninn **og** Windows uppsetningarforritið.

Við fyrstu ræsingu býr netþjónninn til **undirritunarlykilinn** `policy-signing-key.pem` í gögnamöppunni. Öll börnin
treysta nákvæmlega þessum lykli. Ef hann glatist verður að tengja öll tæki aftur, því á hann heima í afritinu (sjá [Rekstur](operations.md)).

## Ýtnar tilkynningar (ntfy)

Compose-stakkurinn ræsir einnig eigin [ntfy](https://ntfy.sh)-netþjón (gámur `paco-ntfy`). Einu sinni:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Nafnlaus notendur mega aðeins **lesa**, sendt er aðeins með PaCo-tóknum. Hver fjölskylda fær leyndarmál, handahófskennt
þema. Foreldrar stilla appina í gegnum **Símatilkynningar** á vefsíðunni (leiðbeiningar með QR-kóða).

## Valfrjálst: Vörður í heimilistengingu

Ef börnin (að minnsta kosti stundum) eru á **sama neti og netþjónninn**, getur lítill viðbótargámur
(`paco-lan-watch`) tilkynnt þegar PC er kveiktur þar, en PaCo þagnar um það – t.d. vegna þess að hann var slökkt á
hann eða annað stjórnkerfi ræst. Foreldrar fá þá ýtna skilaboð eftir 15 mínútur (hægt er að slökkva á fyrir hvern PC). Fyrir PC-a á öðrum netum nýtist varðurinn ekki – fyrir það eru viðvörunar eftir nokkra daga án samskipta.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Hvernig virkar það: Varðurinn spyr á hverri mínútu með ARP hvaða vélbúnaðarnetföng (MAC) svara á netinu – ARP
svarar öllum kveiktum tækjum, jafnvel bakvið Windows-eldveggi. Hann keyrir því í hýslaneti með einu leyfinu `NET_RAW` og sendir aðeins lista yfir netföngin (með tókni) til PaCo. PaCo ber þau saman við netföngin sem eigin PC-ar tilkynna, og geymir ekkert um önnur tæki. Áður en svefnhamur tekur við afskráir PC-ið sig stutt, svo að netkort sem svarar áfram í svefn hamnum valdi ekki rangri viðvörun. Með
`PaCo__LanSilentMinutes` er hægt að breyta biðtímanum.

## 3. Leiðari

Vísdu TCP-portana `PACO_PORT` (vefsíða, sjálfgefið 8790) og `PACO_NTFY_PORT` (ýtnar tilkynningar, sjálfgefið 8792) á netþjóninn. Prófaðu frá utan, t.d. úr síma án WiFi:
`https://<netfang>:8790` verður að sýna innskráningarsíðuna með gildu lás-tákni.

## 4. Búa til yfir-admin

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Úttakið inniheldur **tímabundið lykilorð**. Við fyrstu innskráningu verður þú að:

1. setja eigið lykilorð (minnst 12 stafir) og
2. stilla upp Authenticator-app (Google Authenticator, Microsoft Authenticator, Aegis …) og skrifa niður neyðarkóða.

Tapið aðgangi? `admin-reset` endurstillir lykilorð og 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Bjóða foreldrum

**Stjórnun → Bjóða foreldrum**: Sláðu inn nafn, netfang og fjölskyldu (ný eða til) og sendu hlekkinn sem búinn er til
t.d. í gegnum skilaboðaforrit. Hlekkurinn gildir í 7 daga og virkar aðeins einu sinni. Með því setja foreldrar lykilorð sitt
og stilla upp 2FA.

## Uppfærslur

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Breytingar á gagnagrunni eru gerðar sjálfkrafa við ræsingu. Þú uppfærir börnin með því að keyra nýja
uppsetningarforritið á PC-num og velja **Uppfæra** (sjá [Barn-PC](client-install.md)).

<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Socraigh an freastalaí

Rithid freastalaí PaCo mar chointeanóir Docker ar fhreastalaí baile/NAS le Linux. Labhraíonn sé HTTPS go díreach, ní gá
seachfhreastalaí droim ar ais.

> **Níos éasca:** Do Windows (Docker Desktop) agus Linux, tá íomhá réidh agus script socrúcháin ann a shocraíonn
> seoladh DuckDNS, teastas Let's-Encrypt, cead port UPnP, brú agus an chéad rochtain go féin:
> [deploy/easy](easy-setup.md) (mar `PaCo-Server-Einfach.zip` i ngá scaoileadh). Is é an treoir anseo an
> bealach de láimh, m.sh. le do theastas féin.

## Réamhriachtanais

- Freastalaí Linux le Docker agus Docker Compose
- Seoladh inar féidir an freastalaí a rochtain ón idirlíon, m.sh. DynDNS mar DuckDNS
- Teastas TLS bailí don seoladh sin mar chomhaid PEM (slabhra teastais agus eochair phríobháideach), m.sh. ó
  Let's Encrypt trí `acme.sh` le dúshlán DNS
- Port TCP saor, atá curtha ar aghaidh chuig an bhfreastalaí sa ródóir (réamhshocraithe: `8790`)

> Baineann teastas leis an **ainm**, ní leis an bport. Má tá teastas agat cheana féin do d’fhearann, m.sh.
> do sheirbhís eile, is féidir le PaCo na comhaid chéanna a úsáid **léamh-amháin**.

## 1. Faigh an cód agus cumraigh é

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Athróg | Ciall |
|---|---|
| `PACO_PUBLIC_URL` | Seoladh a úsáideann na ríomhairí páistí chun an freastalaí a bhaint amach, m.sh. `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Port ar an óstach (atreorú ródairí chuig an bport seo) |
| `PACO_TLS_DIR` | Fillteán ina bhfuil na comhaid PEM (gléasta mar read-only) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Ainmneacha comhad do shlabhra teastais agus eochair sa fhillteán seo |
| `PACO_DATA_DIR` | Fillteán sonraí (bunachar sonraí, eochracha síniú). **Déan cúltaca!** |
| `PACO_UID` / `PACO_GID` | Úsáideoir a bhfuil an fillteán sonraí ina sheal agus atá ceadaithe comhaid TLS a léamh (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Eochair mháistir** (`openssl rand -base64 32`). Criptálann sé gach rúnda shábháilte (2FA, códanna éigeandála, eochracha teaghlaigh, eochracha síniú). Tá sé **seachas** an fillteán sonraí go deonach – mar sin ní bhíonn luach ar bith le cóip den fhillteán sonraí amháin. Coinnigh é i mbainisteoir pasfhocal freisin. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Tosaigh

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

Tógann an tógáil cúpla nóiméad den chéad uair. Tógann sé an freastalaí **agus** an clár suiteála Windows.

Ag an gcéad tosú, cruthaíonn an freastalaí an **eochair shínithe** `policy-signing-key.pem` sa fhillteán sonraí. Bíonn muinín ag gach ríomhaire páiste
sa eochair seo go díreach. Má chailleann tú í, caithfear na gléasanna go léir a phéireáil arís, mar sin ba chóir í a bheith sa
chúltaca (féach [Oibríocht](operations.md)).

## Fógraí brú (ntfy)

Seolann an Compose-Stack freisin a fhéinfhreastalaí [ntfy](https://ntfy.sh) (coimeádán `paco-ntfy`). Uair amháin:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Is féidir le húsáideoirí anaithnide **léamh** amháin, seoltar teachtaireachtaí le Token PaCo amháin. Faigheann gach teaghlach ábhar rúnda, randamach.
Socraíonn na tuismitheoirí an aip trí **fhógraí gutháin** ar an suíomh Gréasáin (treoirlíne le cód QR).

## Roghnach: Coimeádaí sa líon baile

Má tá ríomhairí páistí (ar a laghad uaireanta) sa **líonra céanna leis an freastalaí**, is féidir le coimeádán beag breise
(`paco-lan-watch`) fógra a thabhairt má bhíonn ríomhaire ann ar siúl, ach go bhfanann PaCo ciúin faoi – mar gheall gur múchadh é
nó go bhfuil córas oibriúcháin eile tosaithe. Gheobhaidh na tuisceacha teachtaireacht brú ansin tar éis 15 nóiméad
(is féidir a chasadh as do gach gléas). Ní thugann an faireoir leas ar ríomhairí i líonraí eile – ach tá an rabhadh ann
tar éis roinnt laethanta gan teagmháil.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Conas a oibríonn sé: Iarrann an Coimeádaí gach nóiméad trí ARP, cén seoltóireacht crua (MAC) atá ag freagairt sa líonra – freagraíonn ARP
gach gléas atá ar siúl, fiú taobh thiar de Windows Firewall. Mar sin, ritheann sé sa líonra óstach leis an
cead amháin `NET_RAW` agus seolann sé ach an liosta seoltóireachtaí (le comhartha) chuig PaCo. Déanann PaCo comparáid eatarthu agus na
seoltóireachtaí a thuairiscíonn na PCanna féin, agus ní stóráil aon rud faoi ghléasanna eile. Sula dtéann an PC i mód codlata, díchláraíonn sé
gan mhoill, ionas nach spreagann cárta líonra atá fós ag freagairt le linn chodlata bréag-alarm. Is féidir an t-am fanachta a athrú le
`PaCo__LanSilentMinutes`.

## 3. Ródaí

Seol na poirt TCP `PACO_PORT` (Láithreán Gréasáin, réamhshocraithe 8790) agus `PACO_NTFY_PORT` (Brúigh, réamhshocraithe 8792) ar aghaidh chuig an bhfreastalaí. Déan tástáil ón taobh amuigh, m.sh., ó ghuthán gan Wi-Fi:
Ní mór do `https://<adresse>:8790` leathanach logála isteach a thaispeáint, le siombail glas bailí.

## 4. Cruthaigh Riarachán Super

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Tá **pasfhocal sealadach** san aschur. Ar an gcéad logáil isteach, caithfidh tú:

1. pasfhocal féin a shocrú (ar a laghad 12 charachtar) agus
2. aip fíordheimhnitheora a bhunú (Google Authenticator, Microsoft Authenticator, Aegis …) agus na códanna éigeandála a scríobh síos.

An bhfuil tú caillte rochtain? Athshocraíonn `admin-reset` an pasfhocal agus 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Tugha tuismitheoirí

**Verwaltung → Eltern einladen**: Name, E-Mail und Familie (neu oder bestehend) eintragen und den erzeugten Link
z. B. per Messenger schicken. Der Link ist 7 Tage gültig und funktioniert nur einmal. Damit legen die Eltern ihr Passwort
fest und richten 2FA ein.

## Nuashonruithe

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Déantar athruithe bunachair sonraí go huathoibríoch ag am tosaithe. Nuashonraíonn tú na ríomhairí páistí trí an t-insteallálaí nua
a thosú ar an ríomhaire agus **Nuashonrú** a roghnú (féach [Ríomhairí Páistí](client-install.md)).

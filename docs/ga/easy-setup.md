<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – Socrú Simplí

Do thuismitheoirí gan eolas teicniúil: Rith an freastalaí ar ríomhaire pearsanta nó ar fhreastalaí beag baile, atá cumhachtaithe chomh minic agus is féidir
(ríomhaire Windows, ríomhaire Linux, Raspberry Pi 4/5, NAS le Docker). Iarrann script gach rud riachtanach. Socraíonn sé an seoladh, an deimhniú,
oscailt poirt agus teachtaireachtaí brú leis féin.

## Cad atá uait

- **Docker**: ar Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), ar Linux Docker le Compose
- **Cuntas DuckDNS saor in aisce**: [duckdns.org](https://www.duckdns.org), clárú m.sh. le Google nó GitHub.
  Cruthaíonn tú ainm ansin, m.sh. `familie-mueller-paco`, agus cóipeálann tú an **Token**.
  - **Tá DuckDNS agat cheana féin do Home Assistant?** Ansin úsáid an Token céanna agus cruthaigh *ainm eile* amháin
    do PaCo (tá suas le 5 ainm saor in aisce). Leanann Home Assistant air gan athrú.
- **Ródaire le UPnP**, nó oscail dhá phort de láimh féin (féach thíos).

## Socrú

1. Cuir an t-eolaí seo in áit bhuan, m.sh. `C:\PaCo-Server` nó `~/paco-server`.
2. Tosaigh:
   - **Windows**: Déchliceáil ar **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Cuir isteach ainm DuckDNS, an Token agus do sheoladh ríomhphoist. Tar éis 2–5 nóiméad taispeánann an script seoladh leathanaigh PaCo
   agus do phasfhocal sealadach.
4. **Tábhachtach:** Cóipeáil ábhar an chomhaid `.env` isteach i do bhainisteoir pasfhocal. Tá an príomheochair ann.

Ina dhiaidh sin logálann tú isteach ar leathanaigh PaCo, cruthaíonn tú na páistí agus suiteáiltear PaCo ar a ríomhairí pearsanta.

## Ródaire

Oscailtear na poirt **8790** (PaCo) agus **8792** (Brú) tríd an script trí UPnP. Mura n-oibríonn sé sin:

- **FRITZ!Box**: *Heimnetz → Netzwerk → Netzwerkeinstellungen →* cuir „Statusinformationen über UPnP übertragen“ ar siúl,
  agus faoi *Internet → Freigaben →* socraigh „Selbstständige Portfreigaben für dieses Gerät erlauben“ don ríomhaire freastalaí.
  Nó cruthaigh dhá oscailt poirt (TCP 8790 agus 8792) de láimh ansin don ríomhaire seo.
- **Ródairí eile**: Cuardaigh „UPnP“ nó „Portweiterleitung“ sa lámhleabhar.
- Má thuairiscíonn an script **„keine eigene öffentliche IPv4“** (DS-Lite/CGNAT, m.sh. ag roinnt nasc cábla agus snáthoptaic),
  ní féidir an freastalaí a bhaint amach ón taobh amuigh. Iarr seoladh IPv4 poiblí ón soláthraí; is minic a bhíonn sé sin saor in aisce.

## Maith a fhios

- **Nuashonruithe**: Tosaigh `setup.cmd` nó `setup.sh` arís. Faightear an íomhá nua, fanann na socruithe slán.
- **Ba chóir don ríomhaire freastalaí fanacht cumhachtaithe.** Má tá sé as, leanann rialacha deireanacha a bhí ar eolas i bhfeidhm ar ríomhairí na bpáistí.
  Tagann athruithe agus fógraí isteach ach amháin nuair a bheidh sé ag rith arís. Faoi Windows, múch an staid chodlata sa phlean cumhachta.
  Tosaíonn Docker Desktop leis féin tar éis logála isteach Windows.
- **Sonraí** i Volumes Docker (`paco-server_paco-data` srl.), ní san eolaí seo. Scrios ach le `docker compose down -v`.
- **Fadhbanna**: Taispeánann `docker compose logs duckdns` an seoladh agus an deimhniú, taispeánann `docker compose logs paco` an freastalaí.

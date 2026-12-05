<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – auðveld uppsetning

Fyrir foreldra án tæknikunnáttu: Netþjónninn keyrir á PC eða litlum heimajafna sem er helst alltaf kveikt
(Windows-PC, Linux-tölva, Raspberry Pi 4/5, NAS með Docker). Skrift spyr um allt nauðsynlegt. Netafangi, vottorði,
portopnun og ýti skilaboðum setur hún upp sjálf.

## Hvað þú þarft

- **Docker**: á Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), á Linux Docker með Compose
- **Ókeypis DuckDNS-aðgangur**: [duckdns.org](https://www.duckdns.org), innskráning t.d. með Google eða GitHub.
  Þar býrðu til nafn, t.d. `familie-mueller-paco`, og afritar **Token**.
  - **Ertu nú þegar með DuckDNS fyrir Home Assistant?** Notaðu sama Token og búðu bara til *annað* nafn fyrir
    PaCo (allt að 5 nöfn eru ókeypis). Home Assistant keyrir óbreytt áfram.
- **Router með UPnP**, eða opnar þú tvo porta handvirkt (sjá neðar).

## Uppsetning

1. Geymdu þessa möppu einhvers staðar varanlega, t.d. `C:\PaCo-Server` eða `~/paco-server`.
2. Ræstu:
   - **Windows**: Tvísmelltu á **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Sláðu inn DuckDNS-nafn, Token og netfangið þitt. Eftir 2–5 mínútur sýnir skriftin netafang PaCo-síðunnar
   og tímabundið lykilorð.
4. **Mikilvægt:** Afritaðu innihald `.env` skránnar í lykilorðastjórnann þinn. Hún inniheldur aðallykilinn.

Eftir það skráir þig inn á PaCo-síðuna, bætir við börnum og setur upp PaCo á PC-um þeirra.

## Router

Skriftin opnar portana **8790** (PaCo) og **8792** (Push) í gegnum UPnP. Ef það virkar ekki:

- **FRITZ!Box**: *Heimnet → Netkerfi → Netkerfisstillingar →* kveiktu á „Senda staðaupplýsingar um UPnP“,
  og undir *Internet → Deilingar →* settu „Leyfa sjálfstæða portopnun fyrir þessa tölvu“ fyrir server-PC.
  Eða búðu til tvo handvirka portadeilingar (TCP 8790 og 8792) fyrir þessa PC undir sama stað.
- **Aðrir router**: Leitaðu í handbókinni að „UPnP“ eða „Port forwarding“.
- Ef skriftin tilkynnir **„engin eigin opinber IPv4“** (DS-Lite/CGNAT, t.d. hjá sumum kapaltengingum og ljósleiðaratengingum),
  er ekki hægt að ná í serverinn utan frá. Biðdu um opinbert IPv4-netafang hjá veitunni; það er oft ókeypis.

## Góðar upplýsingar

- **Uppfærslur**: Ræstu `setup.cmd` eða `setup.sh` aftur. Nýja myndin er sótt, stillingar varðveitast.
- **Server-PC ætti að vera kveiktur.** Ef hann er slökkt gilda síðustu þekktu reglurnar á PC barnanna áfram.
  Breytingar og tilkynningar berast ekki fyrr en hann keyrir aftur. Undir Windows, slökktu á svefnham í orkusparnaðarstillingum.
  Docker Desktop ræsist sjálfkrafa eftir innskráningu í Windows.
- **Gögn** eru geymd í Docker-volumes (`paco-server_paco-data` o.s.frv.), ekki í þessari möppu. Eyða aðeins með `docker compose down -v`.
- **Vandamál**: `docker compose logs duckdns` sýnir netafang og vottorð, `docker compose logs paco` sýnir serverinn.

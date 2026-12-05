<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – einfach Astellung

Fir Elteren ouni technesch Kenntnesser: De Server leeft op engem PC oder klengen Heemservier, deen méiglechst ëmmer un ass
(Windows-PC, Linux-Rechner, Raspberry Pi 4/5, NAS mat Docker). E Skript freet alles Néideg of. Adress, Zertifikat,
Portfreigab an Push-Nachrichten richt et selwer an.

## Wat du brauchs

- **Docker**: ënner Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), ënner Linux Docker mat Compose
- **E gratis DuckDNS-Kont**: [duckdns.org](https://www.duckdns.org), Umeldunge z. B. mat Google oder GitHub.
  Do leefs du en Numm un, z. B. `familie-mueller-paco`, a kopéiers den **Token**.
  - **Du hues scho DuckDNS fir Home Assistant?** Dann huel deeselwechte Token a lee einfach en *zweeten* Numm fir
    PaCo un (bis zu 5 Nimm si gratis). Home Assistant leeft onverännert weider.
- **E Router mat UPnP**, oder du gëss zwee Ports vun Hand fräi (kuck ënnen).

## Astellung

1. Dësen Ordner iwwerall dauerhaft ofleeën, z. B. `C:\PaCo-Server` oder `~/paco-server`.
2. Starten:
   - **Windows**: Duebelklick op **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. DuckDNS-Numm, Token an deng E-Mail-Adress aginn. No 2–5 Minutten weist d'Skript d'Adress vun der PaCo-Säit
   an däi virleefegt Passwuert.
4. **Wichteg:** Den Inhalt vun der Datei `.env` an däi Passwuert-Manager kopéieren. Si enthält de Haaptschlëssel.

Duerno mells du dech op der PaCo-Säit un, leefs d'Kanner un a installéiers PaCo op hire PCen.

## Router

D'Skript gëtt d'Ports **8790** (PaCo) an **8792** (Push) per UPnP fräi. Klappt dat net:

- **FRITZ!Box**: *Heimnetz → Netzwerk → Netzwerkeinstellungen →* „Statusinformationen iwwer UPnP iwwerdroen“ aschalten,
  an ënner *Internet → Freigaben →* beim Server-PC „Selbststänneg Portfreigabe fir dëst Gerät erlaben“ setzen.
  Oder do vun Hand zwee Portfreigaben (TCP 8790 an 8792) fir dëse PC unleeën.
- **Aner Router**: am Handbuch no „UPnP“ oder „Portweiderleedung“ sichen.
- Mellt d'Skript **„kee eegen ëffentlech IPv4“** (DS-Lite/CGNAT, z. B. bei manchen Kabel- a Glasfaser-Anschlëss),
  kann de Server vun baussen net erreecht ginn. Beim Ubidder eng ëffentlech IPv4-Adress froen; dat ass dacks gratis.

## Gut ze wëssen

- **Updates**: `setup.cmd` resp. `setup.sh` nei starten. Dat neit Image gëtt geholl, Astellunge bleiwen erhalen.
- **De Server-PC sollt un bleiwen.** Ass en aus, gëllen op de Kanner-PCen déi lescht bekannt Reegelen weider.
  Ännerungen a Meldunge kommen eréischt un, wann e nees leeft. Ënner Windows am Energiesparplang de Ruhezoustand
  ausschalte. Docker Desktop start no der Windows-Umeldung vun selwer.
- **Daten** leien an Docker-Volumes (`paco-server_paco-data` usw.), net an dësem Ordner. Läschen nëmme mat `docker compose down -v`.
- **Problemer**: `docker compose logs duckdns` weist Adress a Zertifikat, `docker compose logs paco` de Server.

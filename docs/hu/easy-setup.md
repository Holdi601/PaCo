<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-szerver – egyszerű beállítás

Szülőknek technikai ismeretek nélkül: A szerver egy PC-n vagy kis otthoni szerveren fut, amely lehetőleg mindig be van kapcsolva
(Windows-PC, Linux-számítógép, Raspberry Pi 4/5, NAS Dockerrel). Egy szkript kérdez le minden szükséges információt. A címet, a tanúsítványt,
portmegnyitást és az értesítéseket maga állítja be.

## Amire szükséged van

- **Docker**: Windows alatt [Docker Desktop](https://www.docker.com/products/docker-desktop/), Linux alatt Docker Compose-szel
- **Egy ingyenes DuckDNS-fiók**: [duckdns.org](https://www.duckdns.org), regisztráció pl. Google vagy GitHub segítségével.
  Itt hozz létre egy nevet, pl. `familie-mueller-paco`, és másold ki a **Token**t.
  - **Már használod a DuckDNS-t Home Assistanttal?** Akkor használd ugyanazt a Tokent, és egyszerűen adj hozzá egy *második* nevet
    PaCo-hoz (akár 5 név is ingyenes). A Home Assistant változatlanul működik tovább.
- **Egy UPnP-támogatású router**, vagy manuálisan nyisd meg két portot (lásd lentebb).

## Beállítás

1. Helyezd el ezt a mappát egy állandó helyre, pl. `C:\PaCo-Server` vagy `~/paco-server`.
2. Indítsd el:
   - **Windows**: Kattints duplán a **`setup.cmd`** fájlra
   - **Linux**: `sh setup.sh`
3. Add meg a DuckDNS nevet, a tokent és az e-mail-címedet. 2–5 perc múlva a szkript megjeleníti a PaCo oldal címét
   és az ideiglenes jelszavadat.
4. **Fontos:** Másold be a `.env` fájl tartalmát a jelszókezelődbe. Tartalmazza a főkulcsot.

Ezután jelentkezz be a PaCo-oldalon, hozd létre a gyerekeket, és telepítsd a PaCo-t az ő számítógépeikre.

## Router

A szkript a **8790** (PaCo) és **8792** (Push) portokat UPnP-n keresztül nyitja meg. Ha ez nem működik:

- **FRITZ!Box**: *Heimnetz → Netzwerk → Netzwerkeinstellungen →* „Statusinformationen über UPnP übertragen“ aktivieren,
  és az *Internet → Freigaben →* menüpontban a szerver PC-nál engedélyezni a „Selbstständige Portfreigaben für dieses Gerät erlauben” beállítást.
  Vagy ott manuálisan két portmegosztást (TCP 8790 és 8792) létrehozni ehhez a PC-hez.
- **Egyéb routerek**: keresd az „UPnP” vagy „Portweiterleitung” kifejezéseket a kézikönyvben.
- Ha a szkript **„keine eigene öffentliche IPv4”** üzenetet ad (DS-Lite/CGNAT, pl. egyes kábel- és optikai hálózatoknál),
  akkor a szerver kívülről nem érhető el. Kérj nyilvános IPv4-címet az internetszolgáltatótól; ez gyakran ingyenes.

## Jó tudni

- **Frissítések**: Indítsd újra a `setup.cmd` vagy `setup.sh` fájlt. Az új image letöltődik, a beállítások megmaradnak.
- **A szerver PC-nek bekapcsolva kell maradnia.** Ha ki van kapcsolva, a gyerekek számítógépein az utoljára ismert szabályok érvényesek maradnak.
  A módosítások és értesítések csak akkor érkeznek meg, amikor újra működik. Windows alatt kapcsold ki a hibernálást az energiakezelési tervben.
  A Docker Desktop automatikusan elindul a Windows bejelentkezés után.
- **Az adatok** Docker-volumenekben (`paco-server_paco-data` stb.) tárolódnak, nem ebben a mappában. Törlés csak `docker compose down -v` paranccsal lehetséges.
- **Problémák**: A `docker compose logs duckdns` parancs megjeleníti a címet és a tanúsítványt, a `docker compose logs paco` pedig a szervert.

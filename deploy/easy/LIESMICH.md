# PaCo-Server – einfache Einrichtung

Für Eltern ohne Technik-Kenntnisse: Der Server läuft auf einem PC oder kleinen Heimserver, der möglichst immer an ist
(Windows-PC, Linux-Rechner, Raspberry Pi 4/5, NAS mit Docker). Ein Skript fragt alles Nötige ab. Adresse, Zertifikat,
Portfreigabe und Push-Nachrichten richtet es selbst ein.

## Was du brauchst

- **Docker**: unter Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), unter Linux Docker mit Compose
- **Ein kostenloses DuckDNS-Konto**: [duckdns.org](https://www.duckdns.org), Anmeldung z. B. mit Google oder GitHub.
  Dort legst du einen Namen an, z. B. `familie-mueller-paco`, und kopierst den **Token**.
  - **Du hast schon DuckDNS für Home Assistant?** Dann nimm denselben Token und lege einfach einen *zweiten* Namen für
    PaCo an (bis zu 5 Namen sind kostenlos). Home Assistant läuft unverändert weiter.
- **Einen Router mit UPnP**, oder du gibst zwei Ports von Hand frei (siehe unten).

## Einrichten

1. Diesen Ordner irgendwo dauerhaft ablegen, z. B. `C:\PaCo-Server` oder `~/paco-server`.
2. Starten:
   - **Windows**: Doppelklick auf **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. DuckDNS-Name, Token und deine E-Mail-Adresse eingeben. Nach 2–5 Minuten zeigt das Skript die Adresse der PaCo-Seite
   und dein vorläufiges Passwort.
4. **Wichtig:** Den Inhalt der Datei `.env` in deinen Passwort-Manager kopieren. Sie enthält den Hauptschlüssel.

Danach meldest du dich auf der PaCo-Seite an, legst die Kinder an und installierst PaCo auf ihren PCs.

## Router

Das Skript gibt die Ports **8790** (PaCo) und **8792** (Push) per UPnP frei. Klappt das nicht:

- **FRITZ!Box**: *Heimnetz → Netzwerk → Netzwerkeinstellungen →* „Statusinformationen über UPnP übertragen“ einschalten,
  und unter *Internet → Freigaben →* beim Server-PC „Selbstständige Portfreigaben für dieses Gerät erlauben“ setzen.
  Oder dort von Hand zwei Portfreigaben (TCP 8790 und 8792) für diesen PC anlegen.
- **Andere Router**: im Handbuch nach „UPnP“ oder „Portweiterleitung“ suchen.
- Meldet das Skript **„keine eigene öffentliche IPv4“** (DS-Lite/CGNAT, z. B. bei manchen Kabel- und Glasfaser-Anschlüssen),
  kann der Server von außen nicht erreicht werden. Beim Anbieter eine öffentliche IPv4-Adresse anfragen; das ist oft kostenlos.

## Gut zu wissen

- **Updates**: `setup.cmd` bzw. `setup.sh` erneut starten. Das neue Image wird geholt, Einstellungen bleiben erhalten.
- **Der Server-PC sollte an bleiben.** Ist er aus, gelten auf den Kinder-PCs die zuletzt bekannten Regeln weiter.
  Änderungen und Meldungen kommen erst an, wenn er wieder läuft. Unter Windows im Energiesparplan den Ruhezustand
  ausschalten. Docker Desktop startet nach der Windows-Anmeldung von selbst.
- **Daten** liegen in Docker-Volumes (`paco-server_paco-data` usw.), nicht in diesem Ordner. Löschen nur mit `docker compose down -v`.
- **Probleme**: `docker compose logs duckdns` zeigt Adresse und Zertifikat, `docker compose logs paco` den Server.

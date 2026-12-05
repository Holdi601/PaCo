<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – eenvoudige installatie

Voor ouders zonder technische kennis: De server draait op een pc of kleine thuisserver die bij voorkeur altijd aan staat
(Windows-pc, Linux-computer, Raspberry Pi 4/5, NAS met Docker). Een script vraagt alles nodige af. Adres, certificaat,
portforwarding en pushberichten stelt het zelf in.

## Wat je nodig hebt

- **Docker**: op Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), op Linux Docker met Compose
- **Een gratis DuckDNS-account**: [duckdns.org](https://www.duckdns.org), aanmelden bijv. met Google of GitHub.
  Daar maak je een naam aan, bijv. `familie-mueller-paco`, en kopieer je de **Token**.
  - **Heb je al DuckDNS voor Home Assistant?** Gebruik dan dezelfde token en maak gewoon een *tweede* naam aan voor
    PaCo (tot 5 namen zijn gratis). Home Assistant draait ongewijzigd door.
- **Een router met UPnP**, of je geeft twee poorten handmatig vrij (zie hieronder).

## Installeren

1. Sla deze map ergens permanent op, bijv. `C:\PaCo-Server` of `~/paco-server`.
2. Start:
   - **Windows**: dubbelklik op **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Voer de DuckDNS-naam, token en je e-mailadres in. Na 2–5 minuten toont het script het adres van de PaCo-pagina
   en je tijdelijke wachtwoord.
4. **Belangrijk:** Kopieer de inhoud van het bestand `.env` naar je wachtwoordmanager. Het bevat de hoofdsleutel.

Daarna meld je je aan op de PaCo-pagina, stel je de kinderen in en installeer je PaCo op hun pc's.

## Router

Het script geeft de poorten **8790** (PaCo) en **8792** (Push) vrij via UPnP. Als dat niet lukt:

- **FRITZ!Box**: *Thuisnetwerk → Netwerk → Netwerkinstellingen →* 'Statusinformatie over UPnP verzenden' inschakelen,
  en onder *Internet → Toegangsregels →* bij de server-pc 'Zelfstandige portforwarding voor dit apparaat toestaan' instellen.
  Of maak daar handmatig twee portforwardings (TCP 8790 en 8792) voor deze pc aan.
- **Andere routers**: zoek in de handleiding naar 'UPnP' of 'Portforwarding'.
- Meldt het script **'geen eigen openbare IPv4'** (DS-Lite/CGNAT, bijv. bij sommige kabel- en glasvezelaansluitingen),
  kan de server van buitenaf niet bereikt worden. Vraag een openbaar IPv4-adres op bij je provider; dit is vaak gratis.

## Goed om te weten

- **Updates**: start `setup.cmd` of `setup.sh` opnieuw. Het nieuwe image wordt opgehaald, instellingen blijven behouden.
- **De server-pc moet aan blijven.** Als hij uit staat, gelden op de pc's van de kinderen de laatst bekende regels nog steeds.
  Wijzigingen en meldingen komen pas binnen als hij weer draait. Schakel onder Windows in het energiebeheerplan de slaapstand
  uit. Docker Desktop start na het inloggen op Windows automatisch.
- **Gegevens** staan in Docker-volumes (`paco-server_paco-data` enz.), niet in deze map. Verwijderen alleen met `docker compose down -v`.
- **Problemen**: `docker compose logs duckdns` toont adres en certificaat, `docker compose logs paco` de server.

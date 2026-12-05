<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-server – nem opsætning

For forældre uden teknisk viden: Serveren kører på en PC eller en lille hjemme-server, der helst altid er tændt
(Windows-PC, Linux-maskine, Raspberry Pi 4/5, NAS med Docker). Et script spørger ind til alt det nødvendige. Adresse, certifikat,
portåbning og push-beskeder sætter det selv op.

## Hvad du skal bruge

- **Docker**: på Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), på Linux Docker med Compose
- **En gratis DuckDNS-konto**: [duckdns.org](https://www.duckdns.org), log ind f.eks. med Google eller GitHub.
  Der opretter du et navn, f.eks. `familie-mueller-paco`, og kopierer **Tokenet**.
  - **Har du allerede DuckDNS til Home Assistant?** Så brug det samme token og opret bare et *andet* navn til
    PaCo (op til 5 navne er gratis). Home Assistant kører uændret videre.
- **En router med UPnP**, eller så åbner du to porte manuelt (se nedenfor).

## Opsætning

1. Gem denne mappe et sted permanent, f.eks. `C:\PaCo-Server` eller `~/paco-server`.
2. Start:
   - **Windows**: Dobbeltklik på **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Indtast DuckDNS-navn, token og din e-mailadresse. Efter 2–5 minutter viser scriptet adressen til PaCo-siden
   og din midlertidige adgangskode.
4. **Vigtigt:** Kopier indholdet af filen `.env` til din passwordmanager. Den indeholder hovednøglen.

Derefter logger du dig på PaCo-siden, opretter børnene og installerer PaCo på deres PC'er.

## Router

Scriptet åbner portene **8790** (PaCo) og **8792** (Push) via UPnP. Hvis det ikke virker:

- **FRITZ!Box**: *Hjemmenetværk → Netværk → Netværksindstillinger →* slå „Send statusoplysninger om UPnP“ til,
  og sæt under *Internet → Delinger →* „Tillad selvstændig portåbning for denne enhed“ på server-PC'en.
  Eller opret to manuelle portåbninger (TCP 8790 og 8792) for denne PC der.
- **Andre routere**: Søg i manualen efter „UPnP“ eller „Portvideresendelse“.
- Hvis scriptet melder **„ingen egen offentlig IPv4“** (DS-Lite/CGNAT, f.eks. ved nogle kabel- og fiberforbindelser),
  kan serveren ikke nås udefra. Anmod om en offentlig IPv4-adresse hos udbyderen; det er ofte gratis.

## Godt at vide

- **Opdateringer**: Start `setup.cmd` eller `setup.sh` igen. Det nye image hentes, indstillingerne bevares.
- **Server-PC'en bør forblive tændt.** Hvis den er slukket, gælder de senest kendte regler på børnenes PC'er.
  Ændringer og beskeder ankommer først, når den kører igen. Under Windows skal du slå dvale fra i strømspareplanen.
  Docker Desktop starter automatisk efter log ind på Windows.
- **Data** ligger i Docker-volumes (`paco-server_paco-data` osv.), ikke i denne mappe. Slet kun med `docker compose down -v`.
- **Problemer**: `docker compose logs duckdns` viser adresse og certifikat, `docker compose logs paco` viser serveren.

<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – lihtne seadistamine

Vanematele, kellel puuduvad tehnilised teadmised: Server töötab arvutis või väikeses koduserveris, mis peaks võimalikult alati sisse lülitatud olema
(Windowsi arvuti, Linuxi arvuti, Raspberry Pi 4/5, NAS koos Dockeriga). Skript küsib kõik vajaliku. Aadressi, sertifikaadi,
porti avamise ja push-teavitused seadistab see ise.

## Mida sul on vaja

- **Docker**: Windowsis [Docker Desktop](https://www.docker.com/products/docker-desktop/), Linuxis Docker koos Compose'iga
- **Üks tasuta DuckDNS-konto**: [duckdns.org](https://www.duckdns.org), registreerumine nt Google'i või GitHubi kaudu.
  Seal lood nime, nt `familie-mueller-paco`, ja kopeerid **Tokeni**.
  - **Sul on juba DuckDNS Home Assistanti jaoks?** Siis kasuta sama Tokenit ja lisa lihtsalt *teine* nimi
    PaCo jaoks (kuni 5 nime on tasuta). Home Assistant jätkab tööd muutmata kujul.
- **UPnP-d toetav ruuter**, või vabastad kaks porti käsitsi (vaata allpool).

## Seadistamine

1. Salvesta see kaust püsivalt mõnda kohta, nt `C:\PaCo-Server` või `~/paco-server`.
2. Käivita:
   - **Windows**: topeltklõps failil **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Sisesta DuckDNS-i nimi, Token ja sinu e-posti aadress. 2–5 minuti pärast kuvab skript PaCo lehe aadressi
   ja sinu ajutise parooli.
4. **Tähtis:** Kopeeri faili `.env` sisu oma paroolihaldurisse. See sisaldab põhilähtme.

Seejärel logid end sisse PaCo lehel, lisad lapsed ja paigaldad PaCo nende arvutitesse.

## Ruuter

Skript vabastab pordid **8790** (PaCo) ja **8792** (Push) UPnP kaudu. Kui see ei õnnestu:

- **FRITZ!Box**: *Heimnetz → Netzwerk → Netzwerkeinstellungen →* lülita sisse „Statusinformationen über UPnP übertragen“,
  ning määra *Internet → Freigaben →* serveri arvuti juures „Selbstständige Portfreigaben für dieses Gerät erlauben“.
  Või loo seal käsitsi kaks pordi vabastust (TCP 8790 ja 8792) selle arvuti jaoks.
- **Muud ruuterid**: otsi kasutusjuhendist „UPnP“ või „Portweiterleitung“.
- Kui skript teatab **„keine eigene öffentliche IPv4“** (DS-Lite/CGNAT, nt mõnel kaabel- ja kiudoptilisel ühendusel),
  ei ole server väljastpoolt kättesaadav. Küsi operaatorilt avalikku IPv4-aadressi; see on sageli tasuta.

## Hea teada

- **Uuendused**: käivita uuesti `setup.cmd` või `setup.sh`. Tõmmatakse uus image, seaded jäävad alles.
- **Serveri arvuti peaks olema sisse lülitatud.** Kui see on väljas, kehtivad laste arvutites viimased teadaolevad reeglid.
  Muudatused ja teavitused jõuavad kohale alles siis, kui server töötab uuesti. Windowsis lülita energiasäästu plaanis
  uneseisund välja. Docker Desktop käivitub pärast Windowsi sisselogimist automaatselt.
- **Andmed** asuvad Dockeri voluumides (`paco-server_paco-data` jne), mitte selles kaustas. Kustuta ainult käsuga `docker compose down -v`.
- **Probleemid**: `docker compose logs duckdns` näitab aadressi ja sertifikaati, `docker compose logs paco` serverit.

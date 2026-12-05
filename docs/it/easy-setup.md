<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – configurazione semplice

Per i genitori senza competenze tecniche: il server gira su un PC o un piccolo server domestico, che dovrebbe essere sempre acceso
(PC Windows, computer Linux, Raspberry Pi 4/5, NAS con Docker). Uno script chiede tutto il necessario. Configura da solo indirizzo, certificato,
apertura delle porte e notifiche push.

## Cosa ti serve

- **Docker**: su Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), su Linux Docker con Compose
- **Un account DuckDNS gratuito**: [duckdns.org](https://www.duckdns.org), registrazione ad es. con Google o GitHub.
  Lì crei un nome, ad es. `familie-mueller-paco`, e copi il **Token**.
  - **Hai già DuckDNS per Home Assistant?** Allora usa lo stesso Token e crea semplicemente un *secondo* nome per
    PaCo (fino a 5 nomi sono gratuiti). Home Assistant continua a funzionare invariato.
- **Un router con UPnP**, oppure apri manualmente due porte (vedi sotto).

## Configurazione

1. Salva questa cartella in un punto permanente, ad es. `C:\PaCo-Server` o `~/paco-server`.
2. Avvia:
   - **Windows**: doppio clic su **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Inserisci il nome DuckDNS, il Token e il tuo indirizzo email. Dopo 2–5 minuti lo script mostra l'indirizzo della pagina PaCo
   e la tua password provvisoria.
4. **Importante:** Copia il contenuto del file `.env` nel tuo gestore di password. Contiene la chiave principale.

Dopo, accedi alla pagina PaCo, crea i profili dei bambini e installa PaCo sui loro PC.

## Router

Lo script apre le porte **8790** (PaCo) e **8792** (Push) tramite UPnP. Se non funziona:

- **FRITZ!Box**: *Rete domestica → Rete → Impostazioni di rete →* attiva „Trasferisci informazioni di stato tramite UPnP“,
  e sotto *Internet → Condivisioni →* imposta sul PC del server „Consenti aperture di porte autonome per questo dispositivo“.
  Oppure crea lì manualmente due aperture di porta (TCP 8790 e 8792) per questo PC.
- **Altri router**: cerca nel manuale „UPnP“ o „Inoltro delle porte“.
- Se lo script segnala **„nessun IPv4 pubblico proprio“** (DS-Lite/CGNAT, ad es. con alcuni collegamenti via cavo e fibra ottica),
  il server non è raggiungibile dall'esterno. Richiedi un indirizzo IPv4 pubblico al tuo provider; spesso è gratuito.

## Buono a sapersi

- **Aggiornamenti**: riavvia `setup.cmd` o `setup.sh`. Viene scaricata la nuova immagine, le impostazioni vengono mantenute.
- **Il PC del server dovrebbe restare acceso.** Se è spento, sui PC dei bambini valgono ancora le ultime regole note.
  Le modifiche e i messaggi arrivano solo quando è di nuovo in esecuzione. Su Windows, disattiva l'ibernazione nel piano energetico.
  Docker Desktop si avvia automaticamente dopo il login a Windows.
- **I dati** sono nei volumi Docker (`paco-server_paco-data` ecc.), non in questa cartella. Cancellali solo con `docker compose down -v`.
- **Problemi**: `docker compose logs duckdns` mostra indirizzo e certificato, `docker compose logs paco` il server.

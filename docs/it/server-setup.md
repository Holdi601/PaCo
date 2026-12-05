<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Configurazione del server

Il server PaCo funziona come container Docker su un server domestico/NAS con Linux. Gestisce direttamente HTTPS, non è necessario
un reverse proxy.

> **Più semplice:** Per Windows (Docker Desktop) e Linux sono disponibili un'immagine pronta e uno script di configurazione che imposta automaticamente
> l'indirizzo DuckDNS, il certificato Let's Encrypt, la regola di port forwarding UPnP, le notifiche push e il primo accesso:
> [deploy/easy](easy-setup.md) (come `PaCo-Server-Einfach.zip` in ogni release). Questa guida descrive
> la procedura manuale, ad esempio con un certificato proprio.

## Prerequisiti

- Server Linux con Docker e Docker Compose
- Un indirizzo tramite cui il server è raggiungibile da Internet, ad es. DynDNS come DuckDNS
- Un certificato TLS valido per questo indirizzo in formato PEM (catena di certificati e chiave privata), ad es. ottenuto da
  Let's Encrypt tramite `acme.sh` con DNS-Challenge
- Una porta TCP libera, inoltrata dal router al server (predefinita: `8790`)

> Un certificato è valido per il **nome**, non per la porta. Se hai già un certificato per il tuo dominio, ad es. per
> un altro servizio, PaCo può riutilizzare gli stessi file in **sola lettura**.

## 1. Scaricare il codice e configurare

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Variabile | Significato |
|---|---|
| `PACO_PUBLIC_URL` | Indirizzo tramite cui i PC dei bambini raggiungono il server, ad es. `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Porta sull'host (inoltro porta del router su questa porta) |
| `PACO_TLS_DIR` | Cartella con i file PEM (montata in sola lettura) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Nomi dei file della catena di certificati e della chiave in questa cartella |
| `PACO_DATA_DIR` | Cartella dati (database, chiavi di firma). **Effettuare il backup!** |
| `PACO_UID` / `PACO_GID` | Utente proprietario della cartella dati e che può leggere i file TLS (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Chiave master** (`openssl rand -base64 32`). Crittografa tutti i segreti salvati (2FA, codici di emergenza, chiavi familiari, chiavi di firma). Viene volutamente mantenuta **fuori** dalla cartella dati – una copia della sola cartella dati risulta così inutile. Conservala inoltre in un gestore di password. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Avvio

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

La prima compilazione richiede alcuni minuti. Compila il server **e** il programma di installazione per Windows.

Al primo avvio, il server genera la **chiave di firma** `policy-signing-key.pem` nella cartella dati. Tutti i PC dei bambini
si fidano esattamente di questa chiave. Se viene persa, tutti i dispositivi devono essere riassociati, pertanto deve essere inclusa nel
backup (vedi [Operazioni](operations.md)).

## Notifiche push (ntfy)

Lo stack Compose avvia inoltre un proprio server [ntfy](https://ntfy.sh) (container `paco-ntfy`). Una tantum:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Gli utenti anonimi possono solo **leggere**, l'invio avviene solo con il token di PaCo. Ogni famiglia riceve un argomento
segreto e casuale. I genitori configurano l'app tramite **Notifiche sul telefono** nel sito web (guida con codice QR).

## Opzionale: Sentinella nella rete domestica

Se i PC dei bambini si trovano (almeno a volte) nella **stessa rete del server**, un piccolo container aggiuntivo
(`paco-lan-watch`) può segnalare quando un PC è acceso in quella rete ma PaCo non riceve comunicazioni – ad esempio perché è stato spento
o è stato avviato un altro sistema operativo. I genitori ricevono quindi una notifica push dopo 15 minuti
(disattivabile per singolo dispositivo). Per i PC in altre reti la sentinella non serve – a questo scopo esiste l'avviso dopo
alcuni giorni senza contatto.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Come funziona: La sentinella interroga ogni minuto tramite ARP quali indirizzi hardware (MAC) rispondono nella rete – ARP
risponde da qualsiasi dispositivo acceso, anche dietro il firewall di Windows. Viene quindi eseguita nella rete host con la sola
autorizzazione `NET_RAW` e invia solo l'elenco degli indirizzi (con token) a PaCo. PaCo li confronta con gli indirizzi segnalati
dai propri PC e non memorizza nulla su altri dispositivi. Prima della sospensione, il PC si disconnette brevemente,
in modo che una scheda di rete che continua a rispondere durante il sonno non generi falsi allarmi. Con
`PaCo__LanSilentMinutes` è possibile modificare il tempo di attesa.

## 3. Router

Inoltra le porte TCP `PACO_PORT` (sito web, predefinita 8790) e `PACO_NTFY_PORT` (push, predefinita 8792) al server. Test dall'esterno, ad es. dal telefono senza Wi-Fi:
`https://<indirizzo>:8790` deve mostrare la pagina di login, con un'icona del lucchetto valida.

## 4. Creazione del Super-Admin

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

L'output contiene una **password temporanea**. Al primo login devi:

1. impostare una password personale (almeno 12 caratteri) e
2. configurare un'app di autenticazione (Google Authenticator, Microsoft Authenticator, Aegis …) e annotare i codici di emergenza.

Accesso perso? `admin-reset` reimposta la password e la 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Invito dei genitori

**Amministrazione → Invita genitori**: inserisci nome, e-mail e famiglia (nuova o esistente) e invia il link generato
ad es. tramite messaggistica. Il link è valido per 7 giorni e funziona una sola volta. In questo modo i genitori impostano la loro password
e configurano la 2FA.

## Aggiornamenti

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Le modifiche al database vengono applicate automaticamente all'avvio. Per aggiornare i PC dei bambini, avvia il nuovo
programma di installazione sul PC e seleziona **Aggiorna** (vedi [PC dei bambini](client-install.md)).

<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Esercizio, risoluzione dei problemi, backup

## Log

**Server**

```bash
docker logs --tail 200 -f paco
```

Vengono registrati gli accessi (anche quelli falliti, con IP), i blocchi degli account, gli inviti, gli accoppiamenti e gli errori.
I log ruotano automaticamente (5 × 10 MB).

**PC dei bambini**

`C:\ProgramData\PaCo\paco.log` (leggibile solo come amministratore, ruota a 2 MB). Contiene tra l'altro:

- Avvio del servizio e versione, sessioni dei bambini rilevate, avvio e connessione dell'agente
- Ogni blocco, sblocco, disconnessione e avviso con relativo motivo
- Errori di sincronizzazione (server non raggiungibile …)
- Regole accettate o rifiutate

Gli eventi importanti (bloccato, disconnesso, codice errato, orologio modificato, errore dell'agente) vengono inoltre segnalati al server.
Appaiono sul sito web nella sezione **Statistiche** del bambino e come avviso nella **Panoramica**.

**Sul sito web:**

- **Dispositivi → 📋 Registro** (genitori): tutti gli eventi del PC, filtrabili per *possibili tentativi di aggiramento*
  (orologio modificato, codice errato, avvio di un programma bloccato, modalità provvisoria, utilizzo senza Internet,
  chiusura del programma della sessione …) e per *errori tecnici*. Con **“Recupera log diagnostico”** il PC carica gli ultimi
  voci del suo `paco.log` (salvate in modo crittografato, le ultime 3 vengono conservate).
- **Amministrazione → 🩺 Stato dispositivi** (super-amministratore): versione, ultimo contatto ed errori tecnici di tutti i dispositivi, senza
  dati dei bambini.

Gli errori del client vengono segnalati automaticamente al server, al massimo 20 all'ora per dispositivo.

Stato del servizio sul PC (PowerShell come amministratore):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Problemi comuni

| Problema | Causa / Soluzione |
|---|---|
| Dispositivo “offline” sul sito web | PC spento o senza Internet. Cerca nel log “Sincronizzazione fallita”. Le regole restano comunque valide. |
| “+15 Min” non funziona | Il PC è offline. Fornisci invece al bambino un **codice di sblocco**. |
| Il bambino non viene monitorato | Sito web → Dispositivi: L'account Windows è associato al bambino? |
| Avviso “diritti amministrativi” | Converti l'account del bambino in un account standard (Impostazioni → Account → Famiglia e altri utenti). |
| Codice di accoppiamento non valido | È valido per 24 h e utilizzabile una sola volta. Scarica un nuovo programma di installazione dal sito web. |
| Avviso SmartScreen durante l'installazione | Il programma non è firmato: *Ulteriori informazioni → Esegui comunque*. |

## Aggiornamenti del client

1. **Pubblica una nuova versione** (sviluppatore): aumenta `<Version>` in `Directory.Build.props`, committa,
   crea un tag e fai il push (`git tag v1.2.0 && git push --tags`). GitHub Actions esegue i test, compila `PaCo-Setup.exe` e
   la pubblica insieme al checksum SHA-256 come release.
   Successivamente, sul PC dello sviluppatore **firma**: `dotnet run tools/release/sign.cs -- release 1.2.0`. La chiave privata
   si trova solo lì (crittografata per l'utente Windows); il server accetta solo le release firmate –
   un account GitHub compromesso da solo non può installare software sui PC dei bambini.
2. **Recupera sul server** (super-amministratore): *Amministrazione → Cerca aggiornamenti su GitHub*. Il server scarica la
   release, verifica il checksum e offre la versione da quel momento in poi, anche per nuove installazioni.
3. **Distribuisci**: *Amministrazione → Aggiorna tutti i dispositivi* o dispositivo per dispositivo tramite i genitori sotto
   *Dispositivi → Installa aggiornamento*.

Sicurezza: I PC dei bambini scaricano gli aggiornamenti **solo dal tuo server**. Ogni aggiornamento include un manifesto
(versione, SHA-256, dimensione), firmato dal server con la sua chiave di firma. Il PC verifica la firma e il checksum,
sostituisce il programma in modo atomico e riavvia il servizio. Se la nuova versione non si avvia, viene ripristinata automaticamente
quella precedente.

## Backup

`deploy/backup/backup.sh` esegue ogni notte un backup **dell'intera installazione** crittografato su una condivisione SMB
(ad es. un secondo NAS): la directory PaCo incl. `deploy/.env` (tutti i dati di accesso e la chiave master), la
cartella dei dati (database – copiato in modo coerente durante il funzionamento –, portachiavi, chiave di firma crittografata,
screenshot) e i dati ntfy.

- Crittografia: AES-256 (GPG, simmetrica) con la **chiave di backup** `~/.paco-backup-key`. Questa chiave
  non viene **mai** copiata sulla condivisione. **Conservalo nel gestore delle password** – senza di essa non è possibile ripristinare alcun backup.
  Anche una condivisione guest aperta legge solo dati illeggibili.
- Impostazioni in `~/.paco-backup.conf`, ad es. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- Il trasferimento SMB avviene tramite una piccola immagine Docker (`deploy/backup/Dockerfile`), sull'host non viene installato nulla.
- Pianificazione tramite `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Ripristino

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

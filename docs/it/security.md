<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Concetto di sicurezza

PaCo ipotizza due tipi di avversari: **attaccanti da Internet** (il server è pubblicamente raggiungibile) e
**il bambino al PC** (account Windows standard, curioso dal punto di vista tecnico, accesso fisico al PC).

## Server

| Misura | Implementazione |
|---|---|
| Trasporto | Solo HTTPS (TLS Kestrel proprio con certificato Let's Encrypt, ricarica automatica al rinnovo), HSTS |
| Autenticazione | ASP.NET Core Identity, hash delle password PBKDF2, password ≥ 12 caratteri |
| 2FA | TOTP (RFC 6238, ad es. Google Authenticator), **obbligatorio** per tutti gli account, 8 codici di emergenza |
| Brute-Force | Blocco dell'account dopo 5 tentativi falliti (15 min), limitazione della frequenza IP sulle pagine di login e sull'API dei dispositivi |
| Account | Nessuna auto-registrazione. Gli account vengono creati solo tramite CLI (super-admin) o link di invito (7 giorni, uso singolo). |
| Sessioni | Cookie `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; token anti-falsificazione per tutti i moduli; "disconnetti ovunque" |
| Separazione dei tenant | Filtro globale delle query EF Core su `FamilyId` per **ogni** tabella della famiglia (predefinito: nulla visibile), protezione aggiuntiva in scrittura in `SaveChanges`, con test |
| Protezione del browser | Content-Security-Policy rigorosa (nessuno script inline), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Dispositivi | Token casuale proprio per dispositivo (256 bit), viene salvato solo l'hash SHA-256. Codice di accoppiamento a uso singolo, valido 24 h. |
| Container | Eseguito come non-root, filesystem in sola lettura, `no-new-privileges`, tutte le capability rimosse |

## Allarmi, screenshot, push

| Argomento | Implementazione |
|---|---|
| Minimizzazione dei dati | Le parole chiave vengono controllate **sul PC**. Al server arrivano solo i risultati con un estratto di max. 300 caratteri, mai intere chat. Non esiste un keylogger. |
| Screenshot | Solo su clic esplicito dei genitori. Vengono salvati **crittografati** tramite ASP.NET Data Protection fuori da `wwwroot` e cancellati dopo 7 giorni. Il recupero avviene solo tramite una pagina autenticata con filtro famiglia: un ID estraneo o indovinato restituisce "non trovato". |
| ID | GUID casuali (122 bit). Anche un ID noto non concede l'accesso (filtro famiglia, testato). |
| Upload | I dispositivi possono caricare solo per richieste aperte della propria famiglia per un proprio figlio, solo JPEG, max. 6 MB. |
| Push | Server ntfy proprio: lettura anonima consentita, invio consentito solo con il token di PaCo. Il topic per famiglia è segreto (128 bit) e può essere ruotato. Le sveglie iPhone tramite ntfy.sh non contengono contenuto. |

## PC dei bambini

| Attacco da parte del bambino | Contromisura |
|---|---|
| Terminare il programma (Gestione attività) | Il servizio e l'agente di sessione vengono eseguiti come **SYSTEM**; un account standard non può terminarli. Il servizio si riavvia automaticamente dopo un crash. |
| Fermare / disinstallare il servizio | Richiede diritti di amministratore. In caso di disinstallazione, i genitori vengono informati. Se un PC non si connette più (ad es. PaCo spento), i genitori ricevono una notifica push dopo un numero configurabile di giorni (predefinito 7, per dispositivo) e un'altra appena il PC torna online. Se il PC è nella rete del server, la sentinella opzionale della rete domestica rileva già dopo 15 minuti che il PC è acceso ma PaCo tace. |
| Modificare il file delle regole | La cartella `C:\ProgramData\PaCo` è leggibile solo da SYSTEM/amministratori. Le regole sono inoltre **firmate dal server** (ECDSA P-256); le regole manipolate o estranee vengono rifiutate. |
| Copiare i dati del dispositivo | `device.bin` è crittografato con DPAPI e legato a questo PC. |
| Disconnettere Internet | Le regole rimangono valide **offline**. Il tempo viene contato localmente e segnalato successivamente. Offline non c'è **nessun** tempo aggiuntivo, salvo tramite un codice di sblocco dei genitori. |
| Modificare orologio / fuso orario | Gli account standard non possono impostare l'orologio. Il fuso orario viene ignorato (vale il fuso orario della famiglia). Gli orologi ritardati vengono segnalati; online si usa l'ora del server. |
| Server errato (reindirizzamento DNS/hosts, proxy proprio, "server segnaposto" con più tempo) | La connessione è TLS con normale verifica del certificato; l'indirizzo del server è protetto in `C:\ProgramData\PaCo`, il file hosts è modificabile solo dagli amministratori. Inoltre: regole, tempo aggiuntivo e aggiornamenti sono **firmati con la chiave del server** salvata durante l'accoppiamento, e anche l'**ora del server** vale solo se firmata, legata al dispositivo e a un numero casuale (nonce) della rispettiva richiesta – un server errato non può falsificare regole né tempo né ripetere risposte vecchie. L'ora non firmata viene scartata e segnalata ai genitori. |
| Indovinare il codice di sblocco | 100.000 possibilità, dopo 5 tentativi falliti blocco esponenziale fino a 60 min. I codici valgono solo per un bambino, un giorno e una sola volta. |
| Aggirare la schermata di blocco (Alt+Tab, tasto Windows, Gestione attività) | La schermata di blocco viene eseguita su un **desktop Windows dedicato**. I programmi del bambino non sono accessibili lì e una sentinella ripristina immediatamente la schermata. |
| Sabotare l'agente di sessione | Se la schermata di blocco non può essere visualizzata, il bambino viene **disconnesso** (fail closed). |
| Modalità provvisoria (ad es. Shift + Riavvia → Risoluzione dei problemi → Impostazioni di avvio, possibile senza password admin) | Il servizio è registrato per la modalità provvisoria (con e senza rete) e blocca allo stesso modo – verificato in una VM di test. Ai genitori viene segnalato che il PC è stato avviato in modalità provvisoria. |
| Strumenti di sistema (Editor del Registro di sistema, Prompt dei comandi, PowerShell, host di script, winget) | Criteri utente Windows nell'account del bambino (come nell'editor dei criteri di gruppo): `DisableRegistryTools`, `DisableCMD` (i file batch continuano a funzionare), script PowerShell disattivati, Windows Script Host disattivato, più `DisallowRun` con tutti i programmi bloccati – Windows rifiuta l'avvio con un messaggio. Ciò che comunque si avvia viene terminato da PaCo. Ogni strumento può essere bloccato e riabilitato singolarmente sul sito web; il criterio corrispondente segue automaticamente. Le chiavi sono leggibili solo dal bambino; PaCo rimuove esattamente i suoi valori quando l'account non è più un account per bambini o quando PaCo viene disinstallato. |
| Installare app autonomamente (Microsoft Store, winget) | Lo Store e winget sono bloccati per impostazione predefinita (disattivabili per bambino sul sito web). Il criterio Windows "Disattiva Store" funziona solo in Enterprise/Education, quindi PaCo blocca direttamente l'app dello Store. |
| Rinominare un programma bloccato | Viene inoltre verificato il nome file originale dalle informazioni di versione dell'Exe. |
| Altro browser / Navigazione in incognito | Criteri del browser per Edge, Chrome e Firefox (liste di blocco, SafeSearch, niente InPrivate). Altri browser possono essere bloccati. Le chiavi di registro sono leggibili solo dal bambino. |
| Più account / Cambio utente | Ogni sessione viene monitorata singolarmente. I nuovi account Windows appaiono sul sito web. |

## Verifica di sicurezza (novembre 2026)

Un test di penetrazione del server (sito web, account, separazione delle famiglie, interfaccia dispositivi) e una verifica di hardening del client Windows non hanno rilevato lacune critiche; la separazione delle famiglie, la protezione CSRF, la protezione XSS e gli header di sicurezza hanno superato tutti i test. Sono stati corretti tra l'altro:

- Le librerie native del client vengono estratte nella cartella protetta `C:\ProgramData\PaCo\bundle` invece che in `C:\Windows\Temp`, accessibile a tutti
  (in precedenza sarebbe stato possibile inserire DLL malevole in un processo SYSTEM).
- Schermata di blocco su un desktop con nome casuale, accessibile solo a SYSTEM; il servizio richiede una conferma,
  altrimenti l'utente minore viene disconnesso. Se la connessione si interrompe durante il blocco, avviene comunque la disconnessione.
- Cartella dati: viene creata ex novo alla prima installazione e ripulita ad ogni avvio (proprietari estranei, permessi
  propri, collegamenti). Aggiornamenti: nessun follow dei collegamenti simbolici, dimensione limitata, file bloccato fino all'avvio.
- I documenti firmati hanno un tipo (regole, aggiornamento, orario) e non possono essere scambiati tra loro.
- Codici di sblocco: chiave per ogni bambino invece che per famiglia; un PC riceve solo le chiavi dei propri bambini.
- Server: i modelli dei dispositivi vengono accettati solo come testi noti con semplici segnaposto (in precedenza potevano
  bloccare le pagine), limiti di quantità e tempi di conservazione per i dati dei dispositivi, codici dell'autenticatore validi una sola volta,
  sessioni gestite lato server (la disconnessione le termina realmente), nessuna deduzione sull'esistenza di account, notifica push alla famiglia
  quando l'operatore del server invita qualcuno o crea un link di accesso, autenticazione dei dispositivi prima della lettura dei dati.
- Regolarmente: analisi CodeQL e controllo di pacchetti vulnerabili (GitHub Actions, settimanalmente), Dependabot.

Implementato anche (novembre 2026):

- **Firma delle release** con una chiave offline (presente solo sul PC dello sviluppatore); il server accetta solo release firmate.
- **Segreti crittografati**: chiavi 2FA, codici di emergenza, chiavi familiari e chiavi di firma sono archiviati solo
  in forma cifrata; il portachiavi è cifrato con la chiave master da `.env` (non nella cartella dati).
  Le password sono comunque salvate solo come hash non reversibile – nemmeno l'operatore del server può leggerle.
- **Richiesta della password** prima di generare nuovi codici di emergenza o reimpostare l'app dell'autenticatore.
- Il super-admin può reimpostare **solo la password**, **solo la 2FA** o **entrambe**. Un link per la password non apre
  mai da solo l'account (la 2FA resta necessaria); la famiglia riceve una notifica push in ogni caso.
- **Backup notturno cifrato** su un secondo NAS (vedi docs/operations.md).

## Limiti noti

- **Accesso fisico con competenze di amministratore o del BIOS** (avvio da USB, avanzamento dell'orologio del BIOS) può
  aggirare qualsiasi soluzione software. Per questo sono necessari una password del BIOS e una password admin segreta.
- Il **tempo di studio** riconosce le app didattiche dal nome del programma e dalla descrizione, i siti web didattici dalla barra degli indirizzi del
  browser. Chi modifica intenzionalmente la descrizione di un gioco potrebbe mascherarlo come app didattica.
- **Modalità studio**: PaCo chiude solo i programmi con finestra appartenenti all'account del bambino, oltre a noti player musicali e
  per audiolibri nella tray area e, all'avvio, tutti i browser. Un player sconosciuto che continua a riprodurre in background
  senza finestra non verrebbe rilevato. Firefox applica la regola "solo siti didattici" solo dopo un riavvio (che PaCo
  avvia quando si attiva la modalità studio). PaCo riconosce le singole pagine dalla barra degli indirizzi; se una pagina cambia internamente
  contenuto (ad es. un altro video di YouTube), la scheda viene chiusa.
- **Più PC offline contemporaneamente**: Ogni PC conosce l'utilizzo degli altri solo fino all'ultimo contatto.
- Il **filtro web** funziona in Edge, Chrome e Firefox. Per un filtro a livello di rete (tutti i dispositivi, inclusi gli smartphone) si può
  aggiungere un filtro DNS come AdGuard Home.
- **Deliberatamente non bloccati**, per mantenere il PC utilizzabile: Task Manager, Impostazioni/Pannello di controllo, finestra Esegui e programmi nella cartella utente (AppLocker/restrizioni software bloccherebbero giochi come Roblox, Minecraft o Discord). Un bambino può usare il Task Manager solo per chiudere i propri programmi, non PaCo.
- Il programma di installazione non è firmato con codice, quindi Windows SmartScreen mostra un avviso.

## Segnalare una vulnerabilità

Non pubblicarla come issue, ma inviarla direttamente all'operatore del repository.

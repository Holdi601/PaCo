<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Configurazione del PC per bambini (guida per i genitori)

Durata: circa 5 minuti. Ti servono il PC del bambino e l'**account amministratore** su questo PC.

## Verifiche preliminari

- **Il bambino ha un proprio account Windows**, che **non è un amministratore**. Nel programma di installazione puoi convertire un
  account bambino amministratore in un account standard spuntando una casella.
- Conosci la password di un **account amministratore** sul PC (ad esempio il tuo account). Il bambino non deve conoscerla.
- Consigliato: nelle impostazioni di Windows, rimuovere le restrizioni Microsoft Family per il bambino, così che i
  due sistemi non interferiscano tra loro.

## Installazione

1. Accedi al PC del bambino con l'**account amministratore**, non con l'account del bambino.
2. Apri il sito web di PaCo → **Dispositivi** → **Scarica programma di installazione**.
   Il file contiene già l'indirizzo del server e un codice di accoppiamento monouso (valido 24 ore).
3. Avvia `PaCo-Setup.exe` e rispondi **Sì** alla domanda di Windows „Consentire modifiche?“.
   Se appare „Il computer è stato protetto da Windows“: **Ulteriori informazioni → Esegui comunque**.
4. Clicca su **Connetti**.
5. Per ogni account Windows, seleziona a quale bambino appartiene, oppure „nessun bambino“ per gli adulti.
6. **Controllo di sicurezza**: PaCo verifica se l'account del bambino è un account standard, se gli account amministratore hanno una password,
   se antivirus, firewall e SmartScreen sono attivi, ecc. Spuntando „Applica automaticamente le correzioni consigliate“,
   PaCo risolve ciò che può risolvere autonomamente. **I punti rossi senza automazione vanno risolti manualmente**, in
  particolare impostare una password per ogni account amministratore.
7. **Installa**. Fatto.

Successivamente, sul sito web sotto **Notifiche mobile**, configura l'app ntfy affinché gli avvisi arrivino immediatamente sul telefono.

Le regole si applicano immediatamente a tutti i bambini connessi e dalla prossima connessione a tutti gli altri.

## Cosa vede il bambino

- Un'icona a forma di scudo nell'area di notifica in basso a destra. Passandoci sopra col mouse mostra il tempo residuo.
- Avvisi 10, 5 e 1 minuto prima della scadenza.
- Alla scadenza del tempo, a seconda delle impostazioni:
  - **Schermata di blocco**: l'audio si disattiva e appare uno schermo nero. Si può procedere solo con un
    codice di sblocco dei genitori o con tempo aggiuntivo tramite il sito web. Il bambino può anche disconnettersi da lì.
  - **Disconnessione**: l'audio si disattiva e il bambino viene disconnesso. Se effettua nuovamente l'accesso, ha 60 secondi di tempo
    per inserire un codice di sblocco.

## Codice di sblocco

Sul sito web, nella pagina del bambino: **Codice di sblocco → Scegli durata → Genera**. Comunica il codice a 10 cifre al bambino,
 ad esempio al telefono. È valido solo per oggi, solo per questo bambino e solo una volta, e funziona **anche senza Internet** sul
PC. Dopo 5 tentativi errati, l'inserimento viene bloccato per alcuni minuti.

## Aggiornare / Rimuovere

- **Aggiornare**: avvia il nuovo programma di installazione con l'account amministratore e scegli **Aggiorna**. Tutte le
  impostazioni vengono mantenute.
- **Rimuovere**: prima seleziona sul sito web **Dispositivi → Rimuovi dispositivo**. Poi, sul PC con l'account amministratore,
  rimuovilo tramite *Impostazioni → App → PaCo Parental Control → Disinstalla*.

## Suggerimenti per una maggiore sicurezza

- Imposta una **password BIOS/UEFI** e disattiva l'avvio da USB. Altrimenti, un bambino tecnicamente esperto potrebbe
  modificare l'orologio nel BIOS o avviare un altro sistema.
- Nessun bambino deve conoscere la password dell'account amministratore.
- Sul sito web, sotto **Regole → Internet**, attiva l'opzione „Blocca altri browser“.

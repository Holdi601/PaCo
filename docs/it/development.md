<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Sviluppo

## Prerequisiti

- .NET SDK 10 (vedi `global.json`)
- Windows per il client. Il server funziona anche su Linux e macOS.

## Compilazione e test

```bash
dotnet build PaCo.slnx
dotnet test
```

I test includono:

- **Core**: Regole temporali (quota, finestre di tempo, tempo extra, codici), Codici di sblocco (manipolazione, giorno/figlio errati),
  Verifica della firma, Blocco anti-brute-force
- **Server/API**: Accoppiamento (codice monouso), Assegnazione account, Sincronizzazione con verifica della firma, Rifiuto di figli estranei e
  token errati, **Isolamento dei tenant**
- **Interfaccia web end-to-end**: Login admin con TOTP → Invito → Password + 2FA → Crea figlio → Regole →
  Tempo extra, Codice di sblocco, Blocco → tutte le pagine. Inoltre, un blocco dell'account dopo tentativi falliti.

Per il client Windows esiste inoltre un test VM (installazione, scorrimento del tempo, blocco, disconnessione), vedi
`tests/e2e-vm/` (in arrivo).

## Avvio locale del server

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

I dati vengono salvati in `src/PaCo.Server/paco-data/` (ignorato da git).

## Client

Un unico `PaCo.exe` con più ruoli:

| Comando | Ruolo |
|---|---|
| `PaCo.exe` | Assistente di installazione (doppio clic, richiede diritti di amministratore) |
| `PaCo.exe --service` | Servizio Windows (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Agente di sessione, avviato dal servizio come SYSTEM nella sessione dei bambini |
| `PaCo.exe --uninstall` | Disinstallazione |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Installazione non presidiata |

Pubblicazione come file singolo autonomo (include il runtime .NET):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

La build Docker lo fa automaticamente e inserisce il file `PaCo-Setup.exe` nell'immagine del server. Al download
il server allega l'indirizzo del server e il codice di accoppiamento al file (`SetupPayload`).

## Traduzioni

La lingua sorgente è il tedesco. Il testo tedesco è anche la chiave (come in gettext):

- Sito web: `@T("…")` / `@F("… {0}", x)` in Razor, `Ui.T` / `Ui.F` in C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Client: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Testi comuni (eventi, controllo di sicurezza, categorie di allarme, offerta di aiuto): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Parole chiave degli allarmi per lingua: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Le tabelle delle etichette si trovano tra `// i18n-keys:start <katalog>` e `// i18n-keys:end`.

Il client salva gli eventi con modello e argomenti (`LocText`), in modo che il sito web li visualizzi nella lingua del
rispettivo genitore. I messaggi push vengono inviati nella lingua scelta dalla maggior parte dei genitori della famiglia.

Dopo aver modificato o aggiunto testi:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` fallisce se una lingua non traduce un testo, i segnaposto `{0}` differiscono o gli elenchi delle chiavi
sono obsoleti. Una nuova lingua va aggiunta in `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Migrazioni del database

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Segreti e Git

Dopo il clone, attiva una volta il guardiano dei segreti:

```bash
git config core.hooksPath .githooks
```

L'hook `.githooks/pre-commit` blocca i commit con:

- Database, chiavi, certificati, file `.env`, file Exe
- Pattern tipici di segreti (chiavi private, token GitHub-/AWS, token DuckDNS, assegnazioni di password)
- I **valori** delle variabili d'ambiente i cui nomi sono in `.git/secret-envvars.txt` (ad es. password del server)
- Pattern personali da `.git/secret-patterns.txt` (dominio personale, nome, IP domestico …)

Entrambi i file `.git/…` esistono solo localmente e non vengono mai committati.

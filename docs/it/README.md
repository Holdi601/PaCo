<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Controllo parentale per Windows, self-hosted

**➡ Sito web del progetto con immagini e guida all'installazione: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo limita il **tempo di utilizzo dello schermo** dei bambini sui PC Windows, filtra **siti web e programmi** e mostra ai genitori
**in diretta** chi è al PC e per quanto tempo. Il server gira sul tuo server domestico (Docker). Non c'è cloud né
abbonamento, e i dati dei bambini non lasciano la tua rete.

> Nato come alternativa a Microsoft Family Safety, che dopo alcune settimane ha smesso di imporre i limiti di tempo.

## Funzionalità

**Für Eltern (Weboberfläche, auch am Handy)**
- Übersicht pro Kind: heute genutzt, Restzeit, *ist gerade am PC*, aktuelles Programm, Status je Gerät (online/offline)
- Ein Tipp für **+15 / +30 / +60 Minuten** oder „heute unbegrenzt“. Ist der PC online, wirkt das nach wenigen Sekunden.
- **Jetzt sperren** (einzeln oder alle Kinder)
- **Freischaltcodes** (z. B. „30 Minuten“). Sie funktionieren auch, wenn der Kinder-PC **offline** ist, und gelten nur
  für dieses Kind, nur heute und nur einmal.
- Wochenplan: Minuten pro Tag und erlaubter Zeitraum (z. B. 14:00–19:00), mit Kopieren auf andere Tage
- Mehrere PCs: Tageszeit für alle PCs zusammen oder pro PC; einzelne PCs (z. B. Schul-Laptop) ohne Zeitlimit
- **Zeitlimits für Apps, Webseiten und Kategorien** (z. B. „Spiele 60 Min“, „Videos 30 Min“) – gezählt wird nur, was im
  Vordergrund ist; danach werden Programme geschlossen und Webseiten bis Mitternacht gesperrt
- **Lernzeit**: Lern-Apps und Lern-Webseiten im Vordergrund verbrauchen keine PC-Zeit
- **Lernmodus** (optional): Ist die Zeit aufgebraucht, bleiben Lern-Apps, Lern-Webseiten und **Hilfsmittel** (z. B.
  Taschenrechner) nutzbar – auch **einzelne Seiten oder Videos** (z. B. genau ein YouTube-Video, sonst kein YouTube).
  Alles andere wird geschlossen, eingebettete fremde Seiten bleiben gesperrt, Musik im Hintergrund hört auf.
- **Übungen gegen Zusatzzeit** (Deutsch und Mathe, Grundschule nach KMK-Standards): jede Aufgabe neu erzeugt, z. B.
  Leseverständnis mit immer neuen Geschichten; Schwierigkeit 1–10 fest oder automatisch; X Minuten pro gelöster Übung;
  optional „erst üben, dann PC-Zeit“; Statistik, welche Fragearten schwerfallen
  Andere Sprachen: Lese- und Matheaufgaben werden mit einer kostenlosen KI (lokal mit Ollama oder DeepL Free)
  übersetzt und geprüft – `python tools/exercises/build_bank.py --lang fr`; Oberflächentexte genauso mit
  `python tools/i18n/ai_translate.py`; alles zusammen rund um die Uhr: `python tools/ai/run_all.py`
- Bei Zeitablauf wahlweise **Sperrbildschirm** oder **sofortiges Abmelden**, jeweils vorher Ton aus; Warnung 5 und 1 Minute vorher
- Gesperrte Programme, gesperrte Webseiten (mit Vorlagen), SafeSearch, YouTube-Jugendschutz, kein privates Surfen,
  andere Browser sperren
- Statistik: 14-Tage-Verlauf, Programme pro Tag, Ereignisse (gesperrt, abgemeldet, falscher Code …)
- Warnungen: Kinderkonto mit Admin-Rechten, Gerät lange offline, Uhr verstellt, Deinstallation
- **Alarme**: Stichwörter (Suizid, Drogen, Gewalt, sexuelle Inhalte, Mobbing, Grooming, Extremismus, eigene) in
  Suchen, Fenstertiteln und Chats werden **lokal** erkannt. Gemeldet wird nur der Treffer mit kurzem Ausschnitt,
  **sofort als Push aufs Handy** über ein selbst gehostetes [ntfy](https://ntfy.sh). Bei Suizid-Stichwörtern sieht das
  Kind ein Hilfsangebot.
- **Bildschirmfoto auf Knopfdruck**: verschlüsselt gespeichert, nur für die eigene Familie sichtbar, nach 7 Tagen gelöscht.
  Das Kind wird optional informiert.
- **Familie**: Eltern laden weitere Elternteile in ihre Familie ein.
- **Sicherheits-Check** des Kinder-PCs (beim Einrichten und täglich): Standardkonto, Admin-Passwort, UAC,
  Virenschutz, Firewall, SmartScreen, Gastkonto, Auto-Login. Wo möglich mit automatischer Korrektur.
- **Auto-Update** der PCs auf Knopfdruck. Updates kommen nur über den eigenen Server und nur signiert.
- **Standort** pro Gerät (aus / auf Anforderung / alle 15 Minuten) über den Windows-Ortungsdienst, mit Karte
  (OpenStreetMap) und IP-Verlauf. Funktioniert auch am Anmeldebildschirm, z. B. bei Diebstahl. Speicherung 30 Tage.

- **39 lingue**: tutte le lingue ufficiali dell'UE, altre lingue europee (tra cui norvegese, islandese, ucraino,
  turco, serbo) nonché cinese (semplificato e tradizionale/Taiwan), giapponese e coreano. Ogni
  genitore sceglie la propria lingua sul sito web. Per ogni bambino è possibile impostare la lingua sul PC (schermata di blocco,
  avvisi). Le parole chiave per gli allarmi sono disponibili in tutte le lingue, e l'offerta di aiuto indica i numeri di emergenza del paese.

**Per l'amministratore del server (Super-Admin)**
- Crea famiglie, invita i genitori tramite **link di invito** (valido 7 giorni, monouso). Non è disponibile la registrazione aperta.
- Blocca account, reimposta l'accesso (password dimenticata / telefono smarrito), gestisci le famiglie
- L'amministratore **non** vede i dati dei bambini. Ogni famiglia vede solo i propri figli e dispositivi.

**Sul PC dei bambini**
- Un unico programma di installazione con runtime .NET integrato. Non richiede preinstallazioni (Windows 10/11, x64).
- Scarica il programma dal sito web, avvialo dall'account amministratore e seleziona gli account dei bambini. Fatto.
- Avvisi 10 / 5 / 1 minuto prima della scadenza, tempo residuo nell'area di notifica

## Struttura

```
 Eltern (Browser) ──HTTPS + Login + 2FA──▶  PaCo-Server (ASP.NET Core, SQLite, Docker)
                                              │  signiert Regeln (ECDSA P-256)
 Kinder-PC                                    │
 ┌──────────────────────────────┐   HTTPS     │
 │ PaCo-Dienst (LocalSystem)    │◀───────────▶┘  Geräte-Token, alle 15–30 s
 │  • Zeit zählen & durchsetzen │
 │  • Regeln signiert gecacht   │  → funktioniert offline weiter
 │  • Browser-/App-Sperren      │
 ├──────────────────────────────┤
 │ Sitzungs-Agent (SYSTEM, in   │  Sperrbildschirm auf eigenem Desktop,
 │ der Kinder-Sitzung)          │  Ton aus, Warnungen, Programm-Statistik
 └──────────────────────────────┘
```

| Cartella | Contenuto |
|---|---|
| `src/PaCo.Shared` | Nucleo comune: regole, logica temporale, firme, codici di sblocco |
| `src/PaCo.Server` | Server web, interfaccia per i genitori, API dei dispositivi |
| `src/PaCo.Client` | Windows: installer, servizio, agente di sessione (un unico `PaCo.exe`) |
| `tests/PaCo.Tests` | Test unitari, API e end-to-end dell'interfaccia web |
| `deploy/` | Dockerfile, docker-compose, configurazione di esempio |
| `docs/` | Guide e concetto di sicurezza |

## Documentazione

- [Configurare il server](server-setup.md): Docker, certificato HTTPS, router, primo admin
- [Configurare il PC dei bambini](client-install.md): Guida per i genitori
- [Sicurezza](security.md): Protezione contro la manipolazione, limiti, modello di minaccia
- [Operatività](operations.md): Log, risoluzione dei problemi, backup, aggiornamenti
- [Sviluppo](development.md): Build, test, dettagli architetturali

## Avvio rapido (Server)

**Senza competenze tecniche:** estrai `PaCo-Server-Einfach.zip` dall'ultima release e avvia `setup.cmd` (Windows con
Docker Desktop) oppure `setup.sh` (Linux) – immagine pronta, DuckDNS, certificato e apertura delle porte tramite UPnP vengono
configurati automaticamente ([Guida](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Successivamente apri `https://<deine-adresse>:8790`, accedi con la password temporanea visualizzata, imposta una tua
password personale e configura l'app di autenticazione.

## Privacy

- Tutti i dati risiedono sul tuo server (file SQLite nella cartella dei dati).
- Vengono salvati i tempi di utilizzo per programma, gli eventi e le regole, **nessuno** screenshot e **nessun**
  input da tastiera.
- Il repository non contiene **nessuna** credenziale, chiave o dato utente. Un hook pre-commit lo impedisce
  (vedi [docs/development.md](development.md)).

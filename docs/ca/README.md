<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Protecció infantil per a Windows, allotjada per vosaltres mateixos

**➡ Lloc web del projecte amb imatges i guia d'instal·lació: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo limita el **temps de pantalla** dels nens als PC amb Windows, filtra **pàgines web i programes** i mostra als pares
**en directe** qui està al PC i durant quant de temps. El servidor s'executa al teu propi servidor domèstic (Docker). No hi ha cap núvol ni
cap subscripció, i les dades dels nens no surten de la teva xarxa.

> Creat com a substitut de Microsoft Family Safety, que al cap d'unes setmanes va deixar de
> aplicar els límits de temps.

## Funcions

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

- **39 idiomes**: totes les llengües oficials de la UE, altres llengües europees (entre d'altres, noruec, islandès, ucraïnès,
  turc, serbi) així com xinès (simplificat i tradicional/de Taiwan), japonès i coreà. Cada
  progenitor tria la seva llengua al lloc web. Per a cada nen es pot configurar la llengua a l'ordinador (pantalla de bloqueig,
  avisos). Les paraules clau d'alerta estan disponibles en tots els idiomes, i l'oferta d'ajuda indica els números d'emergència del país.

**Per a l'administrador del servidor (superadministrador)**
- Crea famílies i convida els pares mitjançant un **enllaç d'invitació** (vàlid durant 7 dies, d'un sol ús). No hi ha registre obert.
- Bloqueja comptes, restableix l'accés (contrasenya oblidada / telèfon mòbil perdut), gestiona famílies
- L'administrador **no veu** les dades dels infants. Cada família només veu els seus propis fills i dispositius.

**Al PC dels nens**
- Un únic programa d'instal·lació amb l'entorn d'execució .NET integrat. No cal cap instal·lació prèvia (Windows 10/11, x64).
- Descarrega el programa des del lloc web, executa'l amb un compte d'administrador i marca els comptes dels nens. Fet.
- Avisos 10 / 5 / 1 minut abans que s'esgoti el temps; el temps restant es mostra a la barra de tasques

## Estructura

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

| Carpeta | Contingut |
|---|---|
| `src/PaCo.Shared` | Nucli comú: regles, lògica temporal, signatures, codis de desbloqueig |
| `src/PaCo.Server` | Servidor web, interfície per a pares, API de dispositius |
| `src/PaCo.Client` | Windows: instal·lador, servei, agent de sessió (un únic `PaCo.exe`) |
| `tests/PaCo.Tests` | Proves unitàries, d'API i de punta a punta de la interfície web |
| `deploy/` | Dockerfile, docker-compose, configuració d'exemple |
| `docs/` | Guies i concepte de seguretat |

## Documentació

- [Configura el servidor](server-setup.md): Docker, certificat HTTPS, router, primer administrador
- [Configura l'ordinador dels nens](client-install.md): Guia per a pares
- [Seguretat](security.md): Protecció contra manipulacions, límits, model d'amenaça
- [Operació](operations.md): Registres, resolució de problemes, còpies de seguretat, actualitzacions
- [Desenvolupament](development.md): Compilació, proves, detalls d'arquitectura

## Inici ràpid (servidor)

**Sense coneixements tècnics:** Descomprimeix `PaCo-Server-Einfach.zip` de l'últim llançament i executa `setup.cmd` (Windows amb
Docker Desktop) o bé `setup.sh` (Linux) – imatge llesta, DuckDNS, certificat i obertura de ports via UPnP es configuren
automàticament ([Guia](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Després obre `https://<la-teva-adreça>:8790`, inicia sessió amb la contrasenya provisional mostrada, estableix una contrasenya
pròpia i configura l'aplicació d'autenticació.

## Privadesa

- Totes les dades es troben al teu propi servidor (fitxer SQLite a la carpeta de dades).
- Es guarden els temps d'ús per programa, esdeveniments i regles, **no** captures de pantalla ni **no**
  entrades de teclat.
- El repositori **no** conté credencials, claus ni dades d'usuari. Un hook de pre-commit ho evita
  (vegeu [docs/development.md](development.md)).

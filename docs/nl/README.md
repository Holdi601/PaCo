<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Ouderlijk toezicht voor Windows, zelf gehost

**➡ Projectwebsite met afbeeldingen en installatiehandleiding: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo beperkt de **schermtijd** van kinderen op Windows-pc's, filtert **websites en programma's** en toont ouders
**live**, wie er momenteel hoe lang aan de pc zit. De server draait op je eigen thuisserver (Docker). Er is geen cloud en
geen abonnement, en de gegevens van de kinderen verlaten je eigen netwerk niet.

> Ontstaan als vervanging voor Microsoft Family Safety, dat bij ons na enkele weken steeds vaker stopte met
> het afdwingen van tijdslimieten.

## Functies

**Voor ouders (webinterface, ook op mobiel)**
- Overzicht per kind: vandaag gebruikt, resterende tijd, *zit nu aan de pc*, huidig programma, status per apparaat (online/offline)
- Een tip voor **+15 / +30 / +60 minuten** of „vandaag onbeperkt“. Als de pc online is, werkt dit binnen enkele seconden.
- **Nu vergrendelen** (individueel of alle kinderen)
- **Ontgrendelcodes** (bijv. „30 minuten“). Ze werken ook als de kinder-pc **offline** is, en gelden alleen
  voor dit kind, alleen vandaag en slechts één keer.
- Weekplanning: minuten per dag en toegestane periode (bijv. 14:00–19:00), met kopiëren naar andere dagen
- Meerdere pc's: dagtijd voor alle pc's samen of per pc; individuele pc's (bijv. school-laptop) zonder tijdslimiet
- **Tijdslimieten voor apps, websites en categorieën** (bijv. „Games 60 min“, „Video's 30 min“) – er wordt alleen geteld wat op de
  voorgrond is; daarna worden programma's gesloten en websites tot middernacht geblokkeerd
- **Leertijd**: leer-apps en leer-websites op de voorgrond verbruiken geen pc-tijd
- **Leermodus** (optioneel): Als de tijd op is, blijven leer-apps, leer-websites en **hulpmiddelen** (bijv.
  rekenmachine) bruikbaar – ook **individuele pagina's of video's** (bijv. precies één YouTube-video, anders geen YouTube).
  Alles andere wordt gesloten, ingebedde vreemde pagina's blijven geblokkeerd, muziek op de achtergrond stopt.
- **Oefeningen voor extra tijd** (Nederlands en Wiskunde, basisschool volgens KMK-standaarden): elke opgave opnieuw gegenereerd, bijv.
  leesbegrip met steeds nieuwe verhalen; moeilijkheidsgraad 1–10 vast of automatisch; X minuten per opgeloste oefening;
  optioneel „eerst oefenen, dan pc-tijd“; statistiek over welke vraagsoorten moeilijk vallen
  Andere talen: Lees- en wiskundeopgaven worden vertaald en gecontroleerd met een gratis AI (lokaal met Ollama of DeepL Free)
  `python tools/exercises/build_bank.py --lang fr`; interface teksten net zo met
  `python tools/i18n/ai_translate.py`; alles samen dag en nacht: `python tools/ai/run_all.py`
- Bij tijdsoverschrijding keuze uit **vergrendelscherm** of **onmiddellijk afmelden**, telkens eerst geluid uit; waarschuwing 5 en 1 minuut van tevoren
- Geblokkeerde programma's, geblokkeerde websites (met sjablonen), SafeSearch, YouTube-jeugdbescherming, geen privé surfen,
  andere browsers blokkeren
- Statistiek: verloop over 14 dagen, programma's per dag, gebeurtenissen (geblokkeerd, afgemeld, verkeerde code …)
- Waarschuwingen: kinderaccount met admin-rechten, apparaat lang offline, klok versteld, deïnstallatie
- **Alarmen**: Trefwoorden (zelfmoord, drugs, geweld, seksuele inhoud, pesten, grooming, extremisme, eigen) in
  zoekopdrachten, venstertitels en chats worden **lokaal** herkend. Alleen de treffer met een kort fragment wordt gemeld,
  **onmiddellijk als push op je telefoon** via een zelf gehost [ntfy](https://ntfy.sh). Bij zelfmoord-trefwoorden ziet het
  kind een hulpaanbod.
- **Schermafbeelding op knopdruk**: versleuteld opgeslagen, alleen zichtbaar voor je eigen familie, na 7 dagen verwijderd.
  Het kind wordt optioneel geïnformeerd.
- **Familie**: Ouders nodigen andere ouders uit in hun familie.
- **Beveiligingscontrole** van de kinder-pc (bij installatie en dagelijks): standaardaccount, admin-wachtwoord, UAC,
  virusscanner, firewall, SmartScreen, gastaccount, auto-login. Waar mogelijk met automatische correctie.
- **Auto-update** van pc's op knopdruk. Updates komen alleen via je eigen server en alleen ondertekend.
- **Locatie** per apparaat (uit / op verzoek / elke 15 minuten) via de Windows-locatieservice, met kaart
  (OpenStreetMap) en IP-verloop. Werkt ook op het inlogscherm, bijv. bij diefstal. Opslag 30 dagen.

- **39 talen**: alle officiële EU-talen, andere Europese talen (o.a. Noors, IJslands, Oekraïens,
  Turks, Servisch) evenals Chinees (vereenvoudigd en traditioneel/Taiwan), Japans en Koreaans. Elke
  ouder kiest zijn taal op de website. Per kind kan de taal op de pc worden ingesteld (vergrendelscherm,
  meldingen). De alarm-trefwoorden zijn er in elke taal, en het hulpaanbod noemt de noodnummers van het land.

**Voor de serverbeheerder (Super-Admin)**
- Families aanmaken, ouders uitnodigen via **uitnodigingslink** (7 dagen geldig, eenmalig). Er is geen open registratie.
- Accounts blokkeren, toegang resetten (wachtwoord vergeten / telefoon kwijt), families beheren
- De admin ziet **geen** kindergegevens. Elke familie ziet alleen haar eigen kinderen en apparaten.

**Op de kinder-pc**
- Eén enkel installatieprogramma met ingebouwde .NET-runtime. Er is geen voorinstallatie nodig (Windows 10/11, x64).
- Het programma van de website downloaden, starten in het admin-account en de kinderaccounts aanvinken. Klaar.
- Waarschuwingen 10 / 5 / 1 minuut voor afloop, resterende tijd in het systeemvak

## Opbouw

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

| Map | Inhoud |
|---|---|
| `src/PaCo.Shared` | Gemeenschappelijke kern: regels, tijdllogica, handtekeningen, ontgrendelcodes |
| `src/PaCo.Server` | Webserver, ouderinterface, apparaten-API |
| `src/PaCo.Client` | Windows: Installer, service, sessie-agent (één enkele `PaCo.exe`) |
| `tests/PaCo.Tests` | Unit-, API- en end-to-end-tests van de webinterface |
| `deploy/` | Dockerfile, docker-compose, voorbeeldconfiguratie |
| `docs/` | Handleidingen en beveiligingsconcept |

## Documentatie

- [Server instellen](server-setup.md): Docker, HTTPS-certificaat, router, eerste admin
- [Kinder-PC instellen](client-install.md): Handleiding voor ouders
- [Beveiliging](security.md): Bescherming tegen manipulatie, grenzen, dreigingsmodel
- [Beheer](operations.md): Logs, foutopsporing, back-up, updates
- [Ontwikkeling](development.md): Build, tests, architectuurdetails

## Snelle start (Server)

**Zonder technische kennis:** Pak `PaCo-Server-Einfach.zip` uit de nieuwste release uit en start `setup.cmd` (Windows met
Docker Desktop) of `setup.sh` (Linux) – kant-en-klaar image, DuckDNS, certificaat en poortdoorvoer via UPnP worden
automatisch ingesteld ([Handleiding](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Open daarna `https://<deine-adresse>:8790`, log in met het weergegeven tijdelijke wachtwoord, stel een eigen wachtwoord
in en stel de authenticator-app in.

## Privacy

- Alle gegevens staan op je eigen server (SQLite-bestand in de gegevensmap).
- Er worden gebruikstijden per programma, gebeurtenissen en regels opgeslagen, **geen** schermafbeeldingen en **geen**
  toetsaanslagen.
- De repository bevat **geen** inloggegevens, sleutels of gebruikersgegevens. Een pre-commit-hook voorkomt dit
  (zie [docs/development.md](development.md)).

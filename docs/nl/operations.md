<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Beheer, foutopsporing, back-up

## Logbestanden

**Server**

```bash
docker logs --tail 200 -f paco
```

Aanmeldingen (ook mislukte, met IP), accountblokkades, uitnodigingen, koppelingen en fouten worden gelogd.
De logbestanden roteren automatisch (5 × 10 MB).

**Kinder-PC**

`C:\ProgramData\PaCo\paco.log` (alleen leesbaar als beheerder, roteert bij 2 MB). Hierin staat onder andere:

- Start van de dienst en versie, gedetecteerde kindsessies, start en verbinding van de agent
- elke blokkade, vrijgave, afmelding en waarschuwing met reden
- synchronisatiefouten (server niet bereikbaar …)
- overgenomen of geweigerde regels

Belangrijke gebeurtenissen (geblokkeerd, afgemeld, verkeerde code, klok versteld, agentfout) worden bovendien aan de server
gemeld. Ze verschijnen op de website onder **Statistieken** van het kind en als waarschuwing in het **Overzicht**.

**Op de website:**

- **Apparaten → 📋 Logboek** (ouders): alle gebeurtenissen van de pc, filterbaar op *mogelijke omzeilpogingen*
  (klok versteld, verkeerde code, geblokkeerd programma gestart, veilige modus, gebruik zonder internet,
  sessieprogramma beëindigd …) en *technische fouten*. Met **„Diagnose-log ophalen“** uploadt de pc de laatste
  items van zijn `paco.log` (versleuteld opgeslagen, de laatste 3 blijven behouden).
- **Beheer → 🩺 Apparaatstatus** (superbeheerder): versie, laatste contact en technische fouten van alle apparaten, zonder
  kinderdata.

Clientfouten worden automatisch aan de server gemeld, maximaal 20 per uur en apparaat.

Dienstatus op de pc (PowerShell als beheerder):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Veelvoorkomende problemen

| Probleem | Oorzaak / Oplossing |
|---|---|
| Apparaat „offline“ op de website | Pc uit of geen internet. Zoek in het logboek naar „Synchronisatie mislukt“. Regels blijven wel van kracht. |
| „+15 Min“ werkt niet | De pc is offline. Geef het kind in plaats daarvan een **vrijgavecode**. |
| Kind wordt niet bewaakt | Website → Apparaten: Is het Windows-account aan het kind gekoppeld? |
| Waarschuwing „Beheerdersrechten“ | Zet het kinderaccount om naar een standaardaccount (Instellingen → Accounts → Gezin en andere gebruikers). |
| Koppelingscode ongeldig | Deze is 24 uur geldig en slechts één keer te gebruiken. Download op de website een nieuw installatieprogramma. |
| SmartScreen-waarschuwing bij setup | Het programma is niet ondertekend: *Meer informatie → Toch uitvoeren*. |

## Client-updates

1. **Nieuwe versie publiceren** (ontwikkelaar): `<Version>` in `Directory.Build.props` verhogen, committen,
   tag zetten en pushen (`git tag v1.2.0 && git push --tags`). GitHub Actions test, bouwt `PaCo-Setup.exe` en
   legt deze samen met de SHA-256-controlesom als release aan.
   Daarna op de ontwikkelaar-pc **ondertekenen**: `dotnet run tools/release/sign.cs -- release 1.2.0`. De private
   sleutel staat alleen daar (versleuteld voor de Windows-gebruiker); de server neemt alleen ondertekende releases over –
   een gehackt GitHub-account alleen kan geen software op de kinder-pc's zetten.
2. **Op de server ophalen** (superbeheerder): *Beheer → Zoeken naar updates op GitHub*. De server downloadt de
   release, controleert de controlesom en biedt de versie vanaf nu aan, ook voor nieuwe installaties.
3. **Uitrollen**: *Beheer → Alle apparaten bijwerken* of per apparaat door de ouders via
   *Apparaten → Update installeren*.

Beveiliging: De kinder-pc's laden updates **alleen van jouw server**. Elke update komt met een manifest
(versie, SHA-256, grootte), dat de server met zijn signatuursleutel ondertekent. De pc controleert handtekening en controlesom,
vervangt het programma atomair en start de dienst opnieuw op. Start de nieuwe versie niet, wordt automatisch de
vorige hersteld.

## Back-up

`deploy/backup/backup.sh` maakt elke nacht een **volledige back-up** van de installatie versleuteld naar een SMB-share
(bijv. een tweede NAS): de PaCo-map incl. `deploy/.env` (alle inloggegevens en de mastersleutel), de
datamap (database – consistent gekopieerd tijdens bedrijf –, sleutelbos, versleutelde signatuursleutel,
schermopnames) en de ntfy-data.

- Versleuteling: AES-256 (GPG, symmetrisch) met de **back-upsleutel** `~/.paco-backup-key`. Deze sleutel
  wordt **nooit** naar de share gekopieerd. **Bewaar in je wachtwoordmanager** – zonder hem kan geen back-up
  worden hersteld. Ook een open gast-share leest er alleen onleesbare data mee.
- Instellingen in `~/.paco-backup.conf`, bijv. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- De SMB-overdracht verloopt via een kleine Docker-image (`deploy/backup/Dockerfile`), op de host wordt niets geïnstalleerd.
- Planning via `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Herstellen

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

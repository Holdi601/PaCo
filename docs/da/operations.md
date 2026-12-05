<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Drift, fejlfinding, backup

## Logfiler

**Server**

```bash
docker logs --tail 200 -f paco
```

Logfiler registrerer logins (inklusive mislykkede, med IP), kontospærringer, invitationer, tilknytninger og fejl.
Logfilerne roterer automatisk (5 × 10 MB).

**Børne-PC**

`C:\ProgramData\PaCo\paco.log` (kun læsbar som administrator, roterer ved 2 MB). Den indeholder blandt andet:

- Tjenestestart og version, registrerede børnesessioner, agentstart og -forbindelse
- hver spærring, frigivelse, logud og advarsel med årsag
- synkroniseringsfejl (server ikke tilgængelig …)
- overtagne eller afviste regler

Vigtige begivenheder (spærret, logget ud, forkert kode, ur ændret, agentfejl) rapporteres desuden til serveren.
De vises på websiden under barnets **Statistik** og som en advarsel i **Oversigten**.

**På websiden:**

- **Enhed → 📋 Log** (forældre): alle begivenheder fra PC'en, filtrerbar efter *mulige omgåelsesforsøg*
  (ur ændret, forkert kode, spærret program startet, fejlsikker tilstand, brug uden internet,
  sessionsprogram afsluttet …) og *tekniske fejl*. Med **„Hent diagnostik-log“** uploader PC'en de sidste
  poster fra sin `paco.log` (krypteret lagret, de sidste 3 beholdes).
- **Administration → 🩺 Enhedstilstand** (superadmin): version, sidste kontakt og tekniske fejl for alle enheder, uden
  børnedata.

Klientfejl rapporteres automatisk til serveren, højst 20 pr. time og enhed.

Tjenestestatus på PC'en (admin-PowerShell):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Almindelige problemer

| Problem | Årsag / løsning |
|---|---|
| Enhed „offline“ på websiden | PC'en er slukket eller har ingen internetforbindelse. Søg efter „Sync failed“ i loggen. Reglerne gælder stadig. |
| „+15 Min“ virker ikke | PC'en er offline. Giv barnet i stedet en **frigivelseskode**. |
| Barnet overvåges ikke | Webside → Enheder: Er Windows-kontoen tilknyttet barnet? |
| Advarsel „Administratorrettigheder“ | Omdan børnekontoen til en standardkonto (Indstillinger → Konti → Familie og andre brugere). |
| Tilknytningskode ugyldig | Den er gyldig i 24 timer og kan kun bruges én gang. Download et nyt installationsprogram på websiden. |
| SmartScreen-advarsel ved opsætning | Programmet er ikke signeret: *Flere oplysninger → Kør alligevel*. |

## Klientopdateringer

1. **Udgiv ny version** (udvikler): Øg `<Version>` i `Directory.Build.props`, commit, sæt tag og push (`git tag v1.2.0 && git push --tags`). GitHub Actions tester, bygger `PaCo-Setup.exe` og
   lægger den sammen med SHA-256-kontrolsummen som en release.
   Derefter **signeres** den på udvikler-PC'en: `dotnet run tools/release/sign.cs -- release 1.2.0`. Den private
   nøgle ligger kun der (krypteret for Windows-brugeren); serveren accepterer kun signerede releases –
   en kompromitteret GitHub-konto alene kan ikke bringe software til børne-PC'erne.
2. **Hent på serveren** (superadmin): *Administration → Søg efter opdateringer på GitHub*. Serveren downloader
   release'en, verificerer kontrolsummen og tilbyder versionen fra nu af, også for nye installationer.
3. **Distribuer**: *Administration → Opdater alle enheder* eller pr. enhed via forældrene under
   *Enhed → Installer opdatering*.

Sikkerhed: Børne-PC'erne downloader opdateringer **kun fra din server**. Hver opdatering kommer med et manifest
(version, SHA-256, størrelse), som serveren signerer med sin signaturnøgle. PC'en verificerer signatur og kontrolsum,
erstatter programmet atomart og genstarter tjenesten. Hvis den nye version ikke starter, gendannes den
forrige automatisk.

## Backup

`deploy/backup/backup.sh` sikkerhedskopierer hver nat **hele installationen** krypteret til en SMB-deling
(f.eks. et andet NAS): PaCo-mappen inkl. `deploy/.env` (alle loginoplysninger og master-nøglen),
datamappen (database – kopieret konsistent under drift –, nøglering, krypteret signaturnøgle,
skærmbilleder) og ntfy-data.

- Kryptering: AES-256 (GPG, symmetrisk) med **backup-nøglen** `~/.paco-backup-key`. Denne nøgle
  kopieres **aldrig** til delingen. **Opbevar den i en adgangskodehåndtering** – uden den kan ingen backup
  gendannes. Selv en åben gæstedelingsmappe læser kun ulæselige data med denne.
- Indstillinger i `~/.paco-backup.conf`, f.eks. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- SMB-overførslen kører i et lille Docker-image (`deploy/backup/Dockerfile`), på værten installeres der intet.
- Tidsplan via `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Gendan

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

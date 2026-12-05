<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Betrib, Feelerbehebung, Backup

## Logs

**Server**

```bash
docker logs --tail 200 -f paco
```

Protokolléiert ginn Umeldungen (och feelgeschloen, mat IP), Kontospärren, Invitatiounen, Koppelungen a Feeler.
D'Logs rotéieren automatesch (5 × 10 MB).

**Kanner-PC**

`C:\ProgramData\PaCo\paco.log` (nëmmen als Administrator liesbar, rotéiert bei 2 MB). Do dran steet ënnert aneren:

- Start vum Déngscht a Versioun, erkannt Kanner-Sessiounen, Start a Verbindung vum Agent
- all Spär, Freigab, Ofmeldung a Warnung mat Grond
- Sync-Feeler (Server net erreechbar …)
- iwwerholl oder ofgeleent Reegelen

Wichteg Evenementer (gespär, ofgemellt, falsche Code, Auer verstallt, Agent-Fehler) ginn zousätzlech um Server
gemellt. Si erschéngen op der Websäit ënnert **Statistik** vum Kand an als Warnung an der **Iwwersiicht**.

**Op der Websäit:**

- **Geräter → 📋 Protokoll** (Elteren): all Evenementer vum PC, filterbar no *méiglechen Ëmgangversich*
  (Auer verstallt, falsche Code, gespaart Programm gestart, Sécherheetsmodus, Benotzung ouni Internet,
  Sessiounsprogramm ofgeschloss …) an *technesche Feeler*. Mat **„Diagnose-Log ofrofen“** lued de PC déi lescht
  Einträgen vu senger `paco.log` erop (verschlësselt gespäichert, déi lescht 3 bleiwen erhale).
- **Verwaltung → 🩺 Geräter-Zoustand** (Super-Admin): Versioun, leschte Kontakt an technesch Feeler vun alle
  Geräter, ouni Kannerdaten.

Client-Feeler ginn automatesch um Server gemellt, héchstens 20 pro Stonn a pro Gerät.

Déngschtstatus um PC (Admin-PowerShell):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Heefeg Problemer

| Problem | Ursaach / Léisung |
|---|---|
| Gerät „offline“ op der Websäit | PC aus oder keen Internet. Am Log no „Sync feelgeschloen“ sichen. Reegelen gëllen trotzdeem weider. |
| „+15 Min“ wierkt net | De PC ass offline. Gëff dem Kand amplaz e **Fräischaltcode**. |
| Kand gëtt net iwwerwaacht | Websäit → Geräter: Ass d'Windows-Konto dem Kand zougeuerdnet? |
| Warnung „Administratorrechter“ | D'Kannerkonto an e Standardkonto ëmwandelen (Astellungen → Konten → Famill & aner Benotzer). |
| Koppelungscode ongëlteg | Hien ass 24 h gëlteg an nëmmen eemol benotzbar. Op der Websäit en neien Installatiounsprogramm eroflueden. |
| SmartScreen-Warnung beim Setup | D'Programm ass net signéiert: *Weider Informatiounen → Trotzdeem ausféieren*. |

## Client-Updates

1. **Nei Versioun verëffentlechen** (Entwéckler): `<Versioun>` an `Directory.Build.props` erhéijen, committen,
   Tag setzen a pushen (`git tag v1.2.0 && git push --tags`). GitHub Actions testet, baut `PaCo-Setup.exe` an
   leet se zesumme mat der SHA-256-Kontrollsum als Release un.
   Duerno um Entwéckler-PC **signéieren**: `dotnet run tools/release/sign.cs -- release 1.2.0`. De private
   Schlëssel läit nëmmen do (verschlësselt fir de Windows-Benotzer); de Server iwwerhëlt nëmme signéiert Releases –
   e gekapert GitHub-Konto eleng kann keng Software op d'Kanner-PCs bréngen.
2. **Um Server holen** (Super-Admin): *Verwaltung → Op GitHub no Updates sichen*. De Server lued de Release,
   préift d'Kontrollsum an bitt d'Versioun ab elo un, och fir nei Installatiounen.
3. **Verdeelen**: *Verwaltung → All Geräter aktualiséieren* oder pro Gerät duerch d'Elteren ënnert
   *Geräter → Update installéieren*.

Sécherheet: D'Kanner-PCs lueden Updates **nëmmen vun dengem Server**. All Update kënnt mat engem Manifest
(Versioun, SHA-256, Gréisst), dat de Server mat sengem Signaturschlëssel signéiert. De PC préift Signatur a Kontrollsum,
ersetzt d'Programm atomar a start den Déngscht nei. Start déi nei Versioun net, gëtt automatesch déi
vorig restauréiert.

## Backup

`deploy/backup/backup.sh` séchert all Nuecht déi **komplett Installatioun** verschlësselt op eng SMB-Freigab
(z. B. en zweete NAS): d'PaCo-Verzeechnes inkl. `deploy/.env` (all Zougangsdonnéeën an de Master-Schlëssel), den
Datenordner (Databank – am lafende Betrib konsistent kopéiert –, Schlësselbond, verschlësselte Signaturschlëssel,
Bildschirmafotos) an d'ntfy-Daten.

- Verschlësselung: AES-256 (GPG, symmetresch) mam **Backup-Schlëssel** `~/.paco-backup-key`. Dëse Schlëssel
  gëtt **ni** mat op d'Freigab kopéiert. **Am Passwuert-Manager opbewueren** – ouni hien kann kee Backup
  restauréiert ginn. Och eng oppen Gast-Freigab lies domat nëmmen onliesbar Daten.
- Astellungen an `~/.paco-backup.conf`, z. B. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- D'SMB-Iwwerdroung leeft an engem klengen Docker-Image (`deploy/backup/Dockerfile`), um Host gëtt näischt installéiert.
- Zäitplang per `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Restauréieren

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

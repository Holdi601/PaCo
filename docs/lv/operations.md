<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Ekspluatācija, kļūdu novēršana, dublēšana

## Žurnāli

**Serveris**

```bash
docker logs --tail 200 -f paco
```

Tiek reģistrētas pieteikšanās (arī neveiksmīgās, ar IP adresi), kontu bloķēšana, ielūgumi, saistīšana un kļūdas.
Žurnāli automātiski rotējas (5 × 10 MB).

**Bērnu dators**

`C:\ProgramData\PaCo\paco.log` (lasāms tikai administratora režīmā, rotējas pie 2 MB). Tajā ir iekļauts:

- Pakalpojuma palaišana un versija, konstatētās bērnu sesijas, aģenta palaišana un savienojums
- Katra bloķēšana, atbloķēšana, atslēgšanās un brīdinājums ar iemeslu
- Sinhronizācijas kļūdas (serveris nav sasniedzams …)
- Pārņemtie vai noraidītie noteikumi

Svarīgi notikumi (bloķēts, atslēgts, nepareizs kods, pulkstenis mainīts, aģenta kļūda) tiek papildus ziņoti serverim.
Tie parādās vietnē sadaļā **Statistika** bērnam un kā brīdinājums **Pārskatā**.

**Vietnē:**

- **Ierīces → 📋 Žurnāls** (vecākiem): visi datora notikumi, filtrējami pēc *iespējamiem apvedmēģinājumiem*
  (pulkstenis mainīts, nepareizs kods, palaista bloķēta programma, drošais režīms, lietošana bez interneta,
  sesijas programma beidza darbu …) un *tehniskām kļūdām*. Ar pogu **„Iegūt diagnostikas žurnālu“** dators augšupielādē savas
  `paco.log` pēdējos ierakstus (glabāti šifrētā veidā, saglabājas pēdējie 3).
- **Pārvaldība → 🩺 Ierīču stāvoklis** (superadministrators): versija, pēdējais kontakts un tehniskās kļūdas visām ierīcēm,
  bez bērnu datiem.

Klienta kļūdas automātiski tiek ziņotas serverim, ne vairāk kā 20 stundā vienai ierīcei.

Pakalpojuma statuss datorā (administratora PowerShell):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Bieži sastopamās problēmas

| Problēma | Iemesls / Risinājums |
|---|---|
| Ierīce vietnē ir „bezsaistē“ | Dators izslēgts vai nav interneta. Meklējiet žurnālā „Sinhronizācija neizdevās“. Noteikumi joprojām darbojas. |
| „+15 min“ nedarbojas | Dators ir bezsaistē. Tā vietā bērnam piešķiriet **atbloķēšanas kodu**. |
| Bērns netiek uzraudzīts | Vietne → Ierīces: Vai Windows konts ir piesaistīts bērnam? |
| Brīdinājums „Administratora tiesības“ | Pārveidojiet bērna kontu par standarta kontu (Iestatījumi → Konti → Ģimene un citi lietotāji). |
| Saistīšanas kods nederīgs | Tas ir derīgs 24 stundas un lietojams tikai vienu reizi. Vietnē lejupielādējiet jaunu instalācijas programmu. |
| SmartScreen brīdinājums instalēšanas laikā | Programma nav parakstīta: *Vairāk informācijas → Palaist tik un tā*. |

## Klienta atjauninājumi

1. **Publicēt jaunu versiju** (izstrādātājs): palieliniet `<Versija>` failā `Directory.Build.props`, izpildiet commit,
   izveidojiet tagu un veiciet push (`git tag v1.2.0 && git push --tags`). GitHub Actions testē, būvē `PaCo-Setup.exe` un
   pievieno to kopā ar SHA-256 kontrolsummu kā izlaidumu.
   Pēc tam izstrādātāja datorā **parakstiet**: `dotnet run tools/release/sign.cs -- release 1.2.0`. Privātais
   atslēgas fails atrodas tikai tur (šifrēts Windows lietotājam); serveris pieņem tikai parakstītus izlaidumus –
   viena vienīga nolaupīta GitHub konta nepietiek, lai ievietotu programmatūru bērnu datoros.
2. **Iegūt uz servera** (superadministrators): *Pārvaldība → Meklēt atjauninājumus GitHub*. Serveris lejupielādē
   izlaidumu, pārbauda kontrolsummu un piedāvā versiju no šī brīža, arī jaunām instalācijām.
3. **Izplatīt**: *Pārvaldība → Atjaunināt visas ierīces* vai katrai ierīcei atsevišķi vecākiem
   *Ierīces → Instalēt atjauninājumu*.

Drošība: Bērnu datori lejupielādē atjauninājumus **tikai no jūsu servera**. Katrs atjauninājums nāk ar manifestu
(versija, SHA-256, izmērs), ko serveris paraksta ar savu parakstīšanas atslēgu. Dators pārbauda parakstu un kontrolsummu,
atomāri aizvieto programmu un restartē pakalpojumu. Ja jaunā versija neieslēdzas, automātiski tiek atjaunota
iepriekšējā.

## Dublēšana

`deploy/backup/backup.sh` katru nakti šifrētā veidā dublē **pilnu instalāciju** uz SMB koplietojumu
(piemēram, otro NAS): PaCo direktoriju, ieskaitot `deploy/.env` (visus piekļuves datus un galveno atslēgu),
datu mapi (datubāze – konsistenti kopējota darbības laikā –, atslēgu saiets, šifrētā parakstīšanas atslēga,
ekrānuzņēmumi) un ntfy datus.

- Šifrēšana: AES-256 (GPG, simetriska) ar **dublējuma atslēgu** `~/.paco-backup-key`. Šī atslēga
  **nekad** netiek kopēta uz koplietojumu. **Glabājiet to paroles pārvaldītājā** – bez tās nevar atjaunot dublējumu.
  Arī atvērts viesu koplietojums ar to redz tikai nesalasāmus datus.
- Iestatījumi failā `~/.paco-backup.conf`, piemēram, `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- SMB pārsūtīšana notiek mazā Docker attēlā (`deploy/backup/Dockerfile`), uz saimniekdatora nekas netiek instalēts.
- Grafiks ar `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Atjaunošana

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

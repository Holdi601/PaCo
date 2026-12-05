<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Üzemeltetés, hibakeresés, biztonsági mentés

## Naplók

**Szerver**

```bash
docker logs --tail 200 -f paco
```

Rögzítésre kerülnek a bejelentkezések (sikertelenek is, IP-címmel), fiókkizárások, meghívások, párosítások és hibák.
A naplók automatikusan rotálódnak (5 × 10 MB).

**Gyermek PC**

`C:\ProgramData\PaCo\paco.log` (csak rendszergazdaként olvasható, 2 MB-nál rotálódik). Tartalmazza többek között:

- Szolgáltatásindítás és verzió, felismert gyermekmunkamenetek, ügynök indítása és kapcsolata
- Minden blokkolás, engedélyezés, kijelentkezés és figyelmeztetés okkal együtt
- Szinkronizálási hibák (a szerver nem érhető el …)
- Átvett vagy elutasított szabályok

A fontos eseményeket (blokkolás, kijelentkezés, helytelen kód, óra átállítása, ügynök hiba) külön jelentik a szervernek.
Megjelennek a weboldalon a gyermek **Statisztika** részében és figyelmeztetésként az **Áttekintésben**.

**A weboldalon:**

- **Eszközök → 📋 Napló** (Szülők): A PC összes eseménye, szűrhető *lehetséges megkerülési kísérletekre*
  (óra átállítása, helytelen kód, blokkolt program indítása, biztonságos mód, internet nélküli használat,
  munkamenet-program leállítása …) és *technikai hibákra*. A **„Diagnosztikai napló lekérése”** gombbal a PC feltölti
  a `paco.log` utolsó bejegyzéseit (titkosítva tárolva, az utolsó 3 megmarad).
- **Adminisztráció → 🩺 Eszközállapot** (Főadmin): Verzió, utolsó kapcsolat és technikai hibák minden eszközön,
  gyermeki adatok nélkül.

Az ügyfélhibákat automatikusan jelentjük a szervernek, óránként és eszközönként maximum 20 alkalommal.

Szolgáltatás állapota a PC-n (Admin PowerShell):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Gyakori problémák

| Probléma | Ok / Megoldás |
|---|---|
| Az eszköz „offline” a weboldalon | A PC ki van kapcsolva vagy nincs internetkapcsolat. Keress rá a naplóban a „Szinkronizálás sikertelen” szövegre. A szabályok ettől függetlenül érvényben maradnak. |
| A „+15 perc” nem működik | A PC offline állapotú. Ehelyett adj a gyermeknek egy **feloldókódot**. |
| A gyermeket nem figyeljük | Weboldal → Eszközök: Hozzá van-e rendelve a Windows-fiók a gyermekhez? |
| Figyelmeztetés „Rendszergazdai jogosultságok” | Váltsd át a gyermekfiókot standard fiókra (Beállítások → Fiókok → Család és egyéb felhasználók). |
| Érvénytelen párosítási kód | 24 óráig érvényes és csak egyszer használható. Tölts le egy új telepítőprogramot a weboldalról. |
| SmartScreen figyelmeztetés a telepítésnél | A program nincs aláírva: *További információk → Futtatás mindenképpen*. |

## Ügyfélfrissítések

1. **Új verzió közzététele** (Fejlesztő): Növeld a `<Version>` értéket a `Directory.Build.props` fájlban, commitold,
   állíts be egy tag-et és push-old (`git tag v1.2.0 && git push --tags`). A GitHub Actions tesztel, lefordítja a
   `PaCo-Setup.exe` fájlt és létrehozza a release-t az SHA-256 ellenőrző összeggel együtt.
   Ezután a fejlesztői PC-n **aláírás**: `dotnet run tools/release/sign.cs -- release 1.2.0`. A privát kulcs
   csak ott található (titkosítva a Windows-felhasználó számára); a szerver csak aláírt release-eket fogad el –
   egy feltört GitHub-fiók önmagában nem tud szoftvert juttatni a gyermek PC-kre.
2. **Beszerzés a szerveren** (Főadmin): *Adminisztráció → Frissítések keresése a GitHubon*. A szerver letölti a
   release-t, ellenőrzi az összeget és azonnal felajánlja a verziót, új telepítésekhez is.
3. **Terjesztés**: *Adminisztráció → Összes eszköz frissítése* vagy eszközönként a szülők által a
   *Eszközök → Frissítés telepítése* menüpont alatt.

Biztonság: A gyermek PC-k frissítéseket **csak a te szerveredről** töltenek le. Minden frissítéshez tartozik egy manifest
(verzió, SHA-256, méret), amelyet a szerver az aláírási kulcsával ír alá. A PC ellenőrzi az aláírást és az összeget,
atomikusan helyettesíti a programot és újraindítja a szolgáltatást. Ha az új verzió nem indul el, automatikusan
visszaállítja az előzőt.

## Biztonsági mentés

A `deploy/backup/backup.sh` minden éjjel titkosítva biztonsági másolatot készít a **teljes telepítésről** egy SMB-megosztásra
(pl. egy második NAS-ra): a PaCo könyvtárat beleértve a `deploy/.env` fájlt (minden belépési adat és a főkulcs), az
adatkönyvtárat (adatbázis – futás közben konzisztensen másolva –, kulcstartó, titkosított aláírási kulcs,
képernyőképek) és az ntfy-adatokat.

- Titkosítás: AES-256 (GPG, szimmetrikus) a **biztonsági mentés kulcsával** `~/.paco-backup-key`. Ezt a kulcsot
  **soha** nem másoljuk át a megosztásra. **Tárold a jelszókezelőben** – nélküle semmilyen biztonsági mentés nem
  állítható vissza. Egy nyitott vendégmegosztás is csak olvashatatlan adatokat lát így.
- Beállítások a `~/.paco-backup.conf` fájlban, pl. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- Az SMB-átvitel egy kis Docker-image-ben fut (`deploy/backup/Dockerfile`), a hosztra semmi nem kerül telepítésre.
- Ütemezés a `crontab -e` paranccsal: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Visszaállítás

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

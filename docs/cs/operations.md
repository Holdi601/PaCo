<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Provoz, řešení problémů, zálohování

## Protokoly

**Server**

```bash
docker logs --tail 200 -f paco
```

Protokolují se přihlášení (i neúspěšná, s IP adresou), blokování účtů, pozvánky, párování a chyby.
Protokoly se automaticky rotují (5 × 10 MB).

**Dětský PC**

`C:\ProgramData\PaCo\paco.log` (čitelné pouze jako správce, rotuje při 2 MB). Obsahuje mimo jiné:

- Spuštění služby a verze, detekované dětské relace, spuštění agenta a připojení
- Každé blokování, odblokování, odhlášení a varování s důvodem
- Chyby synchronizace (server nedostupný …)
- Převzatá nebo zamítnutá pravidla

Důležité události (blokováno, odhlášeno, špatný kód, změna času, chyba agenta) jsou navíc hlášeny na server.
Zobrazují se na webu v sekci **Statistika** dítěte a jako varování v **Přehledu**.

**Na webu:**

- **Zařízení → 📋 Protokol** (rodiče): všechny události PC, filtrovatelné podle *možných pokusů o obejití*
  (změna času, špatný kód, spuštění blokovaného programu, nouzový režim, používání bez internetu,
  ukončení programu relace …) a *technických chyb*. Pomocí **„Získat diagnostický protokol“** nahraje PC poslední
  záznamy svého `paco.log` (uloženo šifrovaně, posledních 3 se zachovávají).
- **Správa → 🩺 Stav zařízení** (super-admin): verze, poslední kontakt a technické chyby všech zařízení, bez
  dat dětí.

Chyby klienta jsou automaticky hlášeny na server, maximálně 20 za hodinu a zařízení.

Stav služby na PC (PowerShell jako správce):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Časté problémy

| Problém | Příčina / Řešení |
|---|---|
| Zařízení „offline“ na webu | PC je vypnutý nebo nemá internet. V protokolu hledejte „Synchronizace selhala“. Pravidla stále platí. |
| „+15 min“ nefunguje | PC je offline. Místo toho zadejte dítěti **kód pro odblokování**. |
| Dítě není monitorováno | Web → Zařízení: Je účet Windows přiřazen k danému dítěti? |
| Varování „Práva správce“ | Převeďte dětský účet na standardní účet (Nastavení → Účty → Rodina a ostatní uživatelé). |
| Neplatný kód pro párování | Platí 24 h a lze použít pouze jednou. Stáhněte si nový instalační program z webu. |
| Varování SmartScreen při instalaci | Program není podepsaný: *Další informace → Přesto spustit*. |

## Aktualizace klienta

1. **Publikovat novou verzi** (vývojář): Zvyšte `<Version>` v `Directory.Build.props`, commitněte,
   vytvořte tag a pushněte (`git tag v1.2.0 && git push --tags`). GitHub Actions testuje, sestaví `PaCo-Setup.exe` a
   uloží ji spolu s kontrolním součtem SHA-256 jako release.
   Poté na PC vývojáře **podepište**: `dotnet run tools/release/sign.cs -- release 1.2.0`. Soukromý klíč je pouze tam
   (šifrován pro uživatele Windows); server přebírá pouze podepsané releasy –
   samotný kompromitovaný účet GitHub nemůže na dětské PC dodat software.
2. **Získat na serveru** (super-admin): *Správa → Vyhledat aktualizace na GitHubu*. Server stáhne release,
   zkontroluje kontrolní součet a nabídne verzi od té chvíle, i pro nové instalace.
3. **Distribuce**: *Správa → Aktualizovat všechna zařízení* nebo jednotlivě rodiči přes
   *Zařízení → Nainstalovat aktualizaci*.

Bezpečnost: Dětské PC stahují aktualizace **pouze z vašeho serveru**. Každá aktualizace přichází s manifestem
(verze, SHA-256, velikost), který server podepisuje svým podpisovým klíčem. PC ověří podpis a kontrolní součet,
atomicky nahradí program a restartuje službu. Pokud se nová verze nespustí, automaticky se obnoví
předchozí.

## Zálohování

`deploy/backup/backup.sh` každou noc šifrovaně zálohuje **kompletní instalaci** na sdílené místo SMB
(např. druhé NAS): adresář PaCo včetně `deploy/.env` (všechny přihlašovací údaje a hlavní klíč),
adresář s daty (databáze – konzistentně kopírována za běhu –, svazek klíčů, šifrovaný podpisový klíč,
screenshoty) a data ntfy.

- Šifrování: AES-256 (GPG, symetrické) pomocí **klíče pro zálohování** `~/.paco-backup-key`. Tento klíč
  se **nikdy** nekopíruje na sdílené místo. **Uchovávejte v správci hesel** – bez něj nelze obnovit žádnou zálohu.
  I otevřené hostitelské sdílení tím čte pouze nečitelná data.
- Nastavení v `~/.paco-backup.conf`, např. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- Přenos SMB probíhá v malém Docker image (`deploy/backup/Dockerfile`), na hostiteli se nic neinstaluje.
- Plánování přes `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Obnovení

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

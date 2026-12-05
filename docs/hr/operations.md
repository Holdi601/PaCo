<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Rad, rješavanje problema i sigurnosne kopije

## Zapisi

**Poslužitelj**

```bash
docker logs --tail 200 -f paco
```

Bilježe se prijave (uključujući neuspješne, s IP adresom), blokade računa, pozivnice, uparivanja i greške.
Zapisi se automatski rotiraju (5 × 10 MB).

**Dječje računalo**

`C:\ProgramData\PaCo\paco.log` (čitljivo samo kao administrator, rotira se pri 2 MB). Sadrži između ostalog:

- Pokretanje usluge i verzija, prepoznate dječje sesije, pokretanje agenta i povezivanje
- svako zaključavanje, otključavanje, odjavu i upozorenje s razlogom
- greške pri sinkronizaciji (poslužitelj nedostupan …)
- preuzeta ili odbijena pravila

Važni događaji (zaključano, odjavljeno, pogrešan kod, promijenjen sat, greška agenta) dodatno se šalju poslužitelju.
Prikazuju se na web stranici pod **Statistika** djeteta i kao upozorenje u **Pregledu**.

**Na web stranici:**

- **Uređaji → 📋 Dnevnik** (roditelji): svi događaji računala, filtrirani po *mogućim pokušajima zaobilaženja*
  (promijenjen sat, pogrešan kod, pokrenut blokiran program, sigurnosni način, korištenje bez interneta,
  prekinuta sesija programa …) i *tehničkim greškama*. Uz **„Preuzmi dijagnostički dnevnik“** računalo šalje zadnje
  zapise svog `paco.log` (pohranjeno enkriptirano, zadnja 3 se zadržavaju).
- **Upravljanje → 🩺 Stanje uređaja** (super-admin): verzija, zadnji kontakt i tehničke greške svih uređaja, bez
  dječjih podataka.

Greške klijenta automatski se šalju poslužitelju, najviše 20 po satu i uređaju.

Status usluge na računalu (PowerShell kao administrator):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Česti problemi

| Problem | Uzrok / Rješenje |
|---|---|
| Uređaj je „offline“ na web stranici | Računalo je isključeno ili nema interneta. Potraži „Sync failed“ u dnevniku. Pravila i dalje vrijede. |
| „+15 Min“ ne djeluje | Računalo je offline. Umjesto toga, djetetu daj **kod za otključavanje**. |
| Dijete nije nadzirano | Web stranica → Uređaji: Je li Windows račun povezan s djetetom? |
| Upozorenje „Administrator rights“ | Pretvori dječji račun u standardni račun (Postavke → Računi → Obitelj i drugi korisnici). |
| Kod za uparivanje nije valjan | Valjan je 24 h i može se koristiti samo jednom. Preuzmi novi instalacijski program na web stranici. |
| SmartScreen upozorenje pri postavljanju | Program nije potpisan: *Više informacija → Ipak pokreni*. |

## Ažuriranja klijenta

1. **Objavi novu verziju** (razvojni tim): povečaj `<Version>` u `Directory.Build.props`, commitaj,
   postavi tag i pushaj (`git tag v1.2.0 && git push --tags`). GitHub Actions testira, gradi `PaCo-Setup.exe` i
   sprema ga zajedno sa SHA-256 provjerom kao release.
   Zatim na razvojnom računalu **potpiši**: `dotnet run tools/release/sign.cs -- release 1.2.0`. Privatni
   ključ nalazi se samo tamo (enkriptiran za Windows korisnika); poslužitelj preuzima samo potpisane releaseove –
   sam hakirani GitHub račun ne može instalirati softver na dječja računala.
2. **Preuzmi na poslužitelju** (super-admin): *Upravljanje → Traži ažuriranja na GitHubu*. Poslužitelj preuzima
   release, provjerava checksum i nudi verziju odmah, također za nove instalacije.
3. **Distribuiraj**: *Upravljanje → Ažuriraj sve uređaje* ili po uređaju putem roditelja pod
   *Uređaji → Instaliraj ažuriranje*.

Sigurnost: Dječja računala preuzimaju ažuriranja **samo s tvog poslužitelja**. Svako ažuriranje dolazi s manifestom
(verzija, SHA-256, veličina) koji poslužitelj potpisuje svojim ključem za potpisivanje. Računalo provjerava potpis i checksum,
atomski zamjenjuje program i ponovno pokreće uslugu. Ako se nova verzija ne pokrene, automatski se
vraća prethodna.

## Sigurnosna kopija

`deploy/backup/backup.sh` svake noći enkriptirano sprema **kompletnu instalaciju** na SMB dijeljenje
(npr. drugi NAS): PaCo direktorij uključujući `deploy/.env` (sve pristupne podatke i glavni ključ),
direktorij s podacima (baza podataka – konzistentno kopirana tijekom rada –, prstenasti ključevi, enkriptirani ključ za potpisivanje,
snimek ekrana) i ntfy podatke.

- Enkripcija: AES-256 (GPG, simetrično) s **ključem za sigurnosnu kopiju** `~/.paco-backup-key`. Ovaj ključ
  se **nikada** ne kopira na dijeljenje. **Čuvaj ga u upravitelju lozinkama** – bez njega se ne može obnoviti
  sigurnosna kopija. Čak i otvoreno gostujuće dijeljenje s njim čita samo nepročitljive podatke.
- Postavke u `~/.paco-backup.conf`, npr. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- SMB prijenos se odvija unutar male Docker slike (`deploy/backup/Dockerfile`), na hostu se ništa ne instalira.
- Raspored putem `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Obnova

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

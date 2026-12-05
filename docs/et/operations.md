<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Käitamine, veaotsing, varundamine

## Logid

**Server**

```bash
docker logs --tail 200 -f paco
```

Logitakse sisselogimised (ka ebaõnnestunud koos IP-ga), konto blokeerimised, kutsumised, sidumised ja vead.
Logid pöörlevad automaatselt (5 × 10 MB).

**Lapse arvuti**

`C:\ProgramData\PaCo\paco.log` (loetav ainult administraatorina, pöörleb 2 MB juures). Seal on muu hulgas:

- Teenuse käivitamine ja versioon, tuvastatud lapse sessioonid, agendi käivitamine ja ühendus
- Iga blokeering, vabastamine, väljalogimine ja hoiatus põhjusega
- Sünkroonimisvead (server pole kättesaadav …)
- Ülevõetud või keelatud reeglid

Olulised sündmused (blokeeritud, väljalogitud, vale kood, kell nihutatud, agendi viga) saadetakse lisaks serverile.
Need kuvatakse veebisaidil lapse **Statistika** all ja hoiatusena **Ülevaates**.

**Veebisaidil:**

- **Seadmed → 📋 Logi** (vanemad): kõik arvuti sündmused, filtreeritavad *võimalike ümberpääsemisürituste*
  (kell nihutatud, vale kood, blokeeritud programm käivitatud, turvarežiim, kasutus ilma internetita,
  sessiooniprogramm lõpetatud …) ja *tehniliste vigade* järgi. **„Diagnostikalogi laadimine“** laeb arvuti
  oma `paco.log`i viimased kirjed üles (krüpteeritult salvestatud, säilitatakse viimased 3).
- **Haldus → 🩺 Seadmete olek** (superadmin): versioon, viimane kontakt ja tehnilised vead kõigi seadmete kohta,
  ilma lapseandmeteta.

Kliendi vead saadetakse automaatselt serverile, maksimaalselt 20 tunnis ja seadme kohta.

Teenuse olek arvutis (administraatori PowerShell):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Tavalised probleemid

| Probleem | Põhjus / lahendus |
|---|---|
| Seade on veebisaidil „võrguühenduseta“ | Arvuti on välja lülitatud või puudub internet. Otsi logist „Sünkroonimine ebaõnnestus“. Reeglid kehtivad siiski edasi. |
| „+15 min“ ei mõju | Arvuti on võrguühenduseta. Anna lapsele selle asemel **avakood**. |
| Last ei jälgita | Veebisait → Seadmed: Kas Windowsi konto on lapsega seotud? |
| Hoiatus „administraatori õigused“ | Muuda lapsekonto standardkontoks (Seaded → Kontod → Perekond ja teised kasutajad). |
| Sidumiskood on kehtetu | See kehtib 24 tundi ja on kasutatav ainult korra. Laadi veebisaidilt uus installiprogramm. |
| SmartScreeni hoiatus seadistamisel | Programm pole allkirjastatud: *Lisateave → Käivita siiski*. |

## Kliendi uuendused

1. **Uue versiooni avaldamine** (arendaja): tõsta `Directory.Build.props` failis `<Versioon>`, tee commit,
   määra silt ja pushi (`git tag v1.2.0 && git push --tags`). GitHub Actions testib, ehitab `PaCo-Setup.exe` ja
   lisab selle koos SHA-256 kontrollsummaga release'ina.
   Seejärel **allkirjasta** arendaja arvutis: `dotnet run tools/release/sign.cs -- release 1.2.0`. Privaatvõti
   asub ainult seal (krüpteeritud Windowsi kasutaja jaoks); server võtab vastu ainult allkirjastatud release'id –
   rikutud GitHubi konto üksi ei saa tarkvara laste arvutitesse tuua.
2. **Serverilt hankimine** (superadmin): *Haldus → Otsi uuendusi GitHubist*. Server laeb release'i, kontrollib
   kontrollsummat ja pakub versiooni alates sellest hetkest, ka uutele installatsioonidele.
3. **Jagamine**: *Haldus → Uuenda kõiki seadmeid* või vanemate poolt seadme kaupa
   *Seadmed → Installi uuendus*.

Turvalisus: Lapse arvutid laadivad uuendusi **ainult sinu serverist**. Iga uuendus tuleb koos manifestiga
(versioon, SHA-256, suurus), mille server allkirjastab oma allkirjavõtme abil. Arvuti kontrollib allkirja ja kontrollsummat,
asendab programmi aatomiliselt ja käivitab teenuse uuesti. Kui uus versioon ei käivitu, taastatakse automaatselt
eelmine versioon.

## Varundamine

`deploy/backup/backup.sh` varundab iga öö **kogu installatsiooni** krüpteeritult SMB-jagatud kaustale
(nt teine NAS): PaCo kataloogi koos `deploy/.env` failiga (kõud ligipääsuandmed ja peaklahv),
datakausta (andmebaas – järjepidevalt kopeeritud töö ajal, võtmering, krüpteeritud allkirjavõti,
ekraanipildid) ja ntfy andmed.

- Krüpteerimine: AES-256 (GPG, sümmeetriline) **varundusvõtme** `~/.paco-backup-key` abil. Seda võtit
  **ei kopeerita kunagi** jagatud kaustale. **Hoia paroolihalduris** – ilma selleta ei saa varukoopiaid taastada.
  Isegi avatud külalisjagamine loeb sellega ainult loetamatuid andmeid.
- Seaded failis `~/.paco-backup.conf`, nt `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- SMB edastus toimub väikese Dockeri pildiga (`deploy/backup/Dockerfile`), hostile midagi ei installita.
- Ajakava `crontab -e` abil: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Taastamine

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

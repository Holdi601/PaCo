<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Rekstur, villuleit og öryggisafrit

## Atburðaskrár

**Netþjónn**

```bash
docker logs --tail 200 -f paco
```

Innskráningar eru skráðar (einnig misheppnaðar, með IP-tölu), reikningslæsingar, boðanir, tengingar og villur.
Atburðaskrárnar snúast sjálfkrafa (5 × 10 MB).

**Tölva barns**

`C:\ProgramData\PaCo\paco.log` (aðeins lesanlegt sem stjórnandi, snýst við 2 MB). Þar á meðal er:

- Upphaf þjónustu og útgáfa, greindar setur barna, upphaf og tenging umboðsforrits
- hver læsing, leyfi, útskráning og viðvörun með ástæðu
- samstillingarvillur (netþjónn ekki aðgengilegur …)
- yfirteknar eða hafnaðar reglur

Mikilvæg atvik (læst, útskráð, rangur kóði, klukka breytt, umboðsforritsvilla) eru einnig tilkynnt til netþjóns.
Þau birtast á vefsíðunni undir **Tölfræði** barnsins og sem viðvörun í **Yfirliti**.

**Á vefsíðunni:**

- **Tæki → 📋 Atburðaskrá** (foreldrar): öll atvik tölvunnar, hægt að sía eftir *mögulegum umgangi*
  (klukka breytt, rangur kóði, læst forrit keyrt, öruggur hamur, notkun án internets,
  setuforrit lokað …) og *tæknivillum*. Með **„Sækja greiningarskrá“** hleður tölvun síðustu
  færslurnar úr `paco.log` sinni upp (dulkóðað geymt, síðustu 3 eru varðveittar).
- **Stjórnun → 🩺 Ástand tækja** (yfir-stjórnandi): útgáfa, síðasti samskipti og tæknivillur allra tækja, án
  barnagagna.

Villur í viðskiptavinum eru tilkynntar sjálfkrafa til netþjónsins, hámark 20 á klukkustund og tæki.

Staða þjónustu á tölvu (Admin PowerShell):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Algeng vandamál

| Vandamál | Ástæða / Lausn |
|---|---|
| Tæki „offline“ á vefsíðunni | Tölva slökkt eða enginn internet-tenging. Leitaðu í skránni eftir „Samstilling mistókst“. Reglur gilda samt áfram. |
| „+15 mín“ virkar ekki | Tölvan er offline. Gefðu barninu **Aflæsingarkóða** í staðinn. |
| Barn er ekki undir eftirliti | Vefsíða → Tæki: Er Windows-reikningurinn tengdur við barnið? |
| Viðvörun „Stjórnunarheimildir“ | Breyttu barnareikningnum í venjulegan reikning (Stillingar → Reikningar → Fjölskylda og aðrir notendur). |
| Tengikóði ógildur | Hann er gildur í 24 klst. og má nota aðeins einu sinni. Sæktu nýtt uppsetningarforrit á vefsíðunni. |
| SmartScreen viðvörun við uppsetningu | Forritið er ekki undirritað: *Frekari upplýsingar → Keyta samt*. |

## Uppfærslur viðskiptavinar

1. **Gefa út nýja útgáfu** (þróunaraðili): Hækkaðu `<Version>` í `Directory.Build.props`, commitaðu,
   settu tag og ýttu (`git tag v1.2.0 && git push --tags`). GitHub Actions prófar, byggir `PaCo-Setup.exe` og
   setur hana saman með SHA-256 staðfestingartölu sem útgáfu.
   Síðan á þróunartölvunni **undirrita**: `dotnet run tools/release/sign.cs -- release 1.2.0`. Einkalykillinn
   er aðeins þar (dulkóðað fyrir Windows-notandann); netþjónninn tekur við aðeins undirrituðum útgáfum –
   eitt stolið GitHub-reikningur getur ekki komið hugbúnaði á tölvur barna.
2. **Sækja á netþjón** (yfir-stjórnandi): *Stjórnun → Leita að uppfærslum á GitHub*. Netþjóninn hleður
   útgáfuna, staðfestir checksum og býður upp á útgáfuna strax, einnig fyrir nýjar uppsetningar.
3. **Dreifing**: *Stjórnun → Uppfæra öll tæki* eða per tæki af foreldrum undir
   *Tæki → Setja inn uppfærslu*.

Öryggi: Tölvur barna sækja uppfærslur **aðeins frá netþjóninum þínum**. Hver uppfærsla kemur með lýsigögn
(útgáfa, SHA-256, stærð) sem netþjónninn undirritar með sínum undirritunarlykli. Tölvan staðfestir undirskrift og checksum,
skiptir um forritið atómt og endurræsir þjónustuna. Ef nýja útgáfan ræst ekki, er fyrri útgáfan
endurheimt sjálfkrafa.

## Öryggisafrit

`deploy/backup/backup.sh` tekur öryggisafrit af **allri uppsetningunni** dulkóðaðu á SMB-deilingu
(t.d. annað NAS) í hverri nótt: PaCo-möppuna að meðtöldu `deploy/.env` (öll aðgangsupplýsingar og aðallykillinn),
gagnamöppuna (gagnagrunnur – afrituð samræmdur í gangi –, lyklakippa, dulkóðaður undirritunarlykill,
skjáskot) og ntfy-gögnin.

- Dulkóðun: AES-256 (GPG, samhverft) með **Öryggisafritslyklinum** `~/.paco-backup-key`. Þessi lykill
  er **aldrei** afritaður á deilinguna. **Geyma í lykilorðastjórnanda** – án hans er ekki hægt að endurheimta öryggisafrit.
  Jafnvel opin gestadeiling les með því aðeins ólæsileg gögn.
- Stillingar í `~/.paco-backup.conf`, t.d. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- SMB-flutningurinn keyrir í lítil Docker-mynd (`deploy/backup/Dockerfile`), ekkert er sett upp á hýsingunni.
- Tímaáætlun með `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Endurheimta

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Eksploatavimas, trikčių šalinimas, atsarginės kopijos

## Žurnalai

**Serveris**

```bash
docker logs --tail 200 -f paco
```

Registruojami prisijungimai (taip pat nesėkmingi, su IP), paskyrų blokavimai, kvietimai, susiejimai ir klaidos.
Žurnalai automatiškai sukasi (5 × 10 MB).

**Vaiko kompiuteris**

`C:\ProgramData\PaCo\paco.log` (skaitomas tik administratoriaus teisėmis, sukasi pasiekus 2 MB). Jame yra:

- Tarnybos paleidimas ir versija, aptiktos vaiko sesijos, agento paleidimas ir prisijungimas
- Kiekvienas blokavimas, atleidimas, atsijungimas ir įspėjimas su priežastimi
- Sinchronizavimo klaidos (serveris nepasiekiamas …)
- Perimtos arba atmestos taisyklės

Svarbūs įvykiai (užblokuota, atsijungta, neteisingas kodas, laikrodis pakeistas, agento klaida) taip pat pranešami serveriui.
Jie rodomi svetainėje vaiko **Statistika** skiltyje ir kaip įspėjimas **Apžvalgoje**.

**Svetainėje:**

- **Įrenginiai → 📋 Žurnalas** (tėvams): visi kompiuterio įvykiai, filtruojami pagal *galimus apėjimo bandymus*
  (laikrodis pakeistas, neteisingas kodas, paleista užblokuota programa, saugusis režimas, naudojimas be interneto,
  sesijos programa uždaryta …) ir *technines klaidas*. Su **„Gauti diagnostikos žurnalą“** kompiuteris įkelia paskutinius
  savo `paco.log` įrašus (saugomi šifruoti, išlieka tik paskutiniai 3).
- **Administravimas → 🩺 Įrenginių būklė** (super administratoriui): versija, paskutinis ryšys ir techninės klaidų visų įrenginių duomenys, be vaikų duomenų.

Kliento klaidos automatiškai pranešamos serveriui, ne daugiau kaip 20 per valandą vienam įrenginiui.

Tarnybos būsena kompiuteryje (administratoriaus PowerShell):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Dažnos problemos

| Problema | Priežastis / Sprendimas |
|---|---|
| Įrenginys svetainėje „neprisijungęs“ | Kompiuteris išjungtas arba nėra interneto. Žurnale ieškokite „Sinchronizavimas nepavyko“. Taisyklės vis tiek galioja. |
| „+15 Min“ neveikia | Kompiuteris neprisijungęs. Vietoj to suteikite vaikui **atblokavimo kodą**. |
| Vaikas nėra stebimas | Svetainė → Įrenginiai: Ar Windows paskyra priskirta vaikui? |
| Įspėjimas „Administratoriaus teisės“ | Paverskite vaiko paskyrą į standartinę paskyrą (Nustatymai → Paskyros → Šeima ir kiti vartotojai). |
| Susiejimo kodas negalioja | Jis galioja 24 val. ir gali būti naudojamas tik vieną kartą. Svetainėje atsisiųskite naują diegimo programą. |
| SmartScreen įspėjimas diegiant | Programa nepasirašyta: *Daugiau informacijos → Vykdyti vis tiek*. |

## Kliento atnaujinimai

1. **Paskelbkite naują versiją** (kūrėjas): padidinkite `<Version>` `Directory.Build.props` faile, įkelkite pakeitimus,
   sukurkite žymą ir išsiųskite (`git tag v1.2.0 && git push --tags`). GitHub Actions testuoja, kuria `PaCo-Setup.exe` ir
   talpina ją kartu su SHA-256 kontroline suma kaip leidimą.
   Tada kūrėjo kompiuteryje **pasirašykite**: `dotnet run tools/release/sign.cs -- release 1.2.0`. Privatus raktas yra tik ten
   (šifruotas Windows vartotojui); serveris perima tik pasirašytus leidimus –
   vien pavogta GitHub paskyra negali įdiegti programinės įrangos vaikų kompiuteriuose.
2. **Gaukite serveryje** (super administratorius): *Administravimas → Ieškoti atnaujinimų GitHub*. Serveris atsisiunčia
   leidimą, patikrina kontrolinę sumą ir nuo šiol siūlo versiją, taip pat naujiems diegimams.
3. **Išplatinkite**: *Administravimas → Atnaujinti visus įrenginius* arba kiekvienam įrenginiui tėvai gali tai padaryti
   *Įrenginiai → Įdiegti atnaujinimą*.

Saugumas: Vaiko kompiuteriai atnaujinimus atsisiunčia **tik iš jūsų serverio**. Kiekvienas atnaujinimas turi manifestą
(versija, SHA-256, dydis), kurį serveris pasirašo savo parašo raktu. Kompiuteris patikrina parašą ir kontrolinę sumą,
programą pakeičia atominiu būdu ir paleidžia tarnybą iš naujo. Jei nauja versija nepaleidžiama, automatiškai
grąžinama ankstesnė.

## Atsarginės kopijos

`deploy/backup/backup.sh` kiekvieną naktį šifruotai daro **visos diegimo** atsarginę kopiją į SMB bendrinamą aplanką
(pvz., antrą NAS): PaCo katalogą, įskaitant `deploy/.env` (visi prisijungimo duomenys ir pagrindinis raktas),
duomenų katalogą (duomenų bazė – nuosekliai kopijuojama veikiant tarnybai –, raktinė, šifruotas parašo raktas,
ekrano nuotraukos) ir ntfy duomenis.

- Šifravimas: AES-256 (GPG, simetriškai) naudojant **atsarginės kopijos raktą** `~/.paco-backup-key`. Šis raktas
  **niekada** nekopijuojamas į bendrinamą aplanką. **Laikykite slaptažodžių tvarkyklėje** – be jo atsarginės kopijos
  atkurti neįmanoma. Net ir viešai prieinamas svečių bendrinamas aplankas šiuo atveju rodo tik nesuprantamus duomenis.
- Nustatymai faile `~/.paco-backup.conf`, pvz., `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- SMB perdavimas vyksta mažame Docker atvaizdyje (`deploy/backup/Dockerfile`), pagrindiniame kompiuteryje niekas neįdiegiama.
- Tvarkaraštis nustatomas per `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Atkūrimas

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

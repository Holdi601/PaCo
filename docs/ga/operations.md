<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Oibriú, Fadhbanna a Réiteach, Cúltaca

## Logaí

**Freastalaí**

```bash
docker logs --tail 200 -f paco
```

Déantar logáil ar logálacha isteach (fiú iad siúd a theip orthu, le IP), glasanna cuntais, cuireadh, péireálacha agus earráidí.
Rothlaíonn na logaí go huathoibríoch (5 × 10 MB).

**Ríomhaire na bpáistí**

`C:\ProgramData\PaCo\paco.log` (léite ag riarthóirí amháin, rothlaíonn sé ag 2 MB). Tá na rudaí seo a leanas ann, i measc rudaí eile:

- Tús na seirbhíse agus leagan, seisiúin páistí braite, tús an aighne agus an nasc
- gach srian, scaoileadh, logáil amach agus rabhadh leis an gcúis
- earráidí sioncronaithe (freastalaí neamhshroichte …)
- rialacha glactha nó diúltaithe

Tá tarbhóirí tábhachtacha (bloctha, logáilte amach, cód mícheart, clog athshocraithe, earráid aonair) curtha in iúl don freastalaí
freisin. Feictear iad ar an láithreán gréasáin faoi **Staitisticí** an linbh agus mar rabhadh sa **Forbhreathnú**.

**Ar an suíomh gréasáin:**

- **Gléasanna → 📋 Logchomhad** (Tuismitheoirí): gach teagmhas ar an ríomhaire, in scagtha de réir *iarrachtaí seachaint fhéideartha*
  (clog athshocraithe, cód mícheart, clár bloctha tosaithe, mód sábháilte, úsáid gan Internet,
  clár seisiúin críochnaithe …) agus *earráidí teicniúla*. Le **„Faigh log diagnóise“** uaslódálann an ríomhaire na
  iontrálacha deireanacha dá `paco.log` (stóráilte criptithe, fanann na 3 dheireanacha).
- **Riarachán → 🩺 Stádas Gléas** (Sár-Riarthóir): leagan, teagmháil dheireanach agus earráidí teicniúla gach gléis, gan
  sonraí páistí.

Aistríonn earráidí cliant go huathoibríoch chuig an freastalaí, suas le 20 san uair agus in aghaidh an ghléis.

Stádas na seirbhíse ar an ríomhaire (Admin-PowerShell):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Fadanna Coitianta

| Fadhb | Cúis / Réiteach |
|---|---|
| Gléas “as líne” ar an suíomh Gréasáin | Tá an PC múchta nó gan Internet. Cuardaigh sa log le haghaidh “Sync theipithe”. Baineann rialacha fós i bhfeidhm. |
| Ní oibríonn “+15 Nóim” | Tá an PC as líne. Tug **Cód Oscailte** don pháiste ina ionad sin. |
| Ní mhaoilítear an páiste | Suíomh Gréasáin → Gléasanna: An bhfuil an cuntas Windows sannta don pháiste? |
| Rabhadh “Cearta Riaracháin” | Athraigh cuntas an pháiste go cuntas caighdeánach (Socruithe → Cuntais → Teaghlach & Úsáideoirí Eile). |
| Tá cód péireála neamhbhailí | Tá sé bailí ar feadh 24 uair agus in úsáid ach uair amháin. Íoslódáil clár suiteála nua ón suíomh Gréasáin. |
| Rabhadh SmartScreen le linn socrúcháin | Níl an clár sínte: *Tuilleadh Eolais → Rith Fós*. |

## Nuashonruithe Cliant

1. **Foilsigh leagan nua** (forbróir): Méadaigh `<Version>` i `Directory.Build.props`, déan commit,
   socraigh lipéad agus brúigh é (`git tag v1.2.0 && git push --tags`). Déanann GitHub Actions tástáil, tógann sé
   `PaCo-Setup.exe` agus cuireann sé leis an seiceáil SHA-256 mar eisiúint.
   Ansin ar ríomhaire an fhorbróra **síneáil**: `dotnet run tools/release/sign.cs -- release 1.2.0`. Tá an
   eochair phríobháideach ann amháin (criptithe don úsáideoir Windows); ní ghlacann an freastalaí ach le heisiúintí
   sínte – ní féidir le cuntas GitHub atá briste amháin bogearraí a chur ar ríomhairí na bpáistí.
2. **Faigh é ar an bhfreastalaí** (sár-rialtóir): *Riarachán → Cuardaigh nuashonruithe ar GitHub*. Íoslódálann an
   freastalaí an eisiúint, seiceálann sé an tsuim sheiceála agus cuireann sé an leagan ar fáil láithreach bonn,
   fiú do shuiteálacha nua.
3. **Dáileadh**: *Riarachán → Nuashonraigh gach gléas* nó in aghaidh an ghléis ag na tuismitheoirí faoi
   *Gléasanna → Suiteáil nuashonrú*.

Slándáil: Íoslódálann ríomhairí do pháistí nuashonruithe **ó do fhreastalaí amháin**. Tagann gach nuashonrú le mainifest
(leagan, SHA-256, méid), a shíníonn an freastalaí lena eochair sínithe. Seiceálann an ríomhaire an síniú agus an tsuim seiceála,
athsholáthraíonn sé an clár go hadamhach agus atosaíonn sé an tseirbhís. Mura dtosaíonn an leagan nua, athchóiriítear
an ceann roimhe sin go huathoibríoch.

## Cúltaca

`deploy/backup/backup.sh` déanann sé **an tionscail iomlán** a chriptiú agus a chúltacaíocht gach oíche ar roinnt SMB
(m.sh. NAS eile): eolaire PaCo lena n-áirítear `deploy/.env` (gach sonraí logála isteach agus an príomheochair), an t-eolaire sonraí
(bunachar sonraí – cóipeáil chomhsheasmhach le linn feidhmiú –, fáinne eochracha, eochair shínithe criptithe,
grianghraif scáileáin) agus na sonraí ntfy.

- Criptiú: AES-256 (GPG, siméadrach) leis an **eochair cúltaca** `~/.paco-backup-key`. Ní chóipeáiltear an eochair seo **riamh** chuig an sciar.
  **Stóráil sa bhainisteoir pasfhocal** – gan í, ní féidir aon chúltaca a athbhunú. Fiú má tá sciar aíochta oscailte ann,
  ní léann sé ach sonraí neamhléite.
- Socruithe i `~/.paco-backup.conf`, m.sh. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- Rith an t-aistriú SMB i íomhá bheag Docker (`deploy/backup/Dockerfile`), agus ní suiteáiltear aon rud ar an óstach.
- Sceideal trí `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Athchóiriú

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

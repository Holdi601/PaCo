<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Þróun

## Kröfur

- .NET SDK 10 (sjá `global.json`)
- Windows fyrir viðbiðinn. Netþjónninn keyrir einnig á Linux og macOS.

## Byggja og prófa

```bash
dotnet build PaCo.slnx
dotnet test
```

Prófanirnar innihalda:

- **Kjarna**: Tímareglur (kvóta, tímabil, aukatími, kóðar), opnunarkóðar (svik, rangur dagur/barn),
  undirskriftarskoðun, brute-force-lás
- **Netþjónn/API**: Tenging (einskiptakóði), reikningsúthlutun, samstilling með undirskriftarskoðun, höfnun á erlendum börnum og
  röngum táknum, **aðskilnaður leigutaka**
- **Enda-í-enda vefviðmót**: Innskráning stjórnanda með TOTP → boð → lykilorð + 2FA → stofnun barns → reglur →
  aukatími, opnunarkóði, lás → allar síður. Einnig reikningslás eftir mistök.

Fyrir Windows-viðbiðinn er einnig VM-próf (uppsetning, tímamæling, lás, afskráning), sjá
`tests/e2e-vm/` (kemur síðar).

## Ræsa netþjón stafrænt

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Gögnin eru geymd í `src/PaCo.Server/paco-data/` (git-hunsað).

## Viðbiði

Ein `PaCo.exe` með mörgum hlutverkum:

| Keyrsla | Hlutverk |
|---|---|
| `PaCo.exe` | Uppsetningarstoð (tvísmelltu, krefst kerfisréttinda) |
| `PaCo.exe --service` | Windows-þjónusta (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Setningsfulltrúi, keyrður af þjónustunni sem SYSTEM í barnasetningu |
| `PaCo.exe --uninstall` | Afskráning |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Óvöktuð uppsetning |

Útgefa sem sjálfstæða einnar skráar útgáfu (inniheldur .NET keyrsluumhverfi):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Docker-byggingin gerir þetta sjálfkrafa og setur skrána sem `PaCo-Setup.exe` í netþjónsmyndina. Við niðurhal
bætir netþjónninn netþjónsnetfangi og tengikóða við skrána (`SetupPayload`).

## Þýðingar

Upprunalega tungumálið er þýska. Þýski textinn er jafnframt lykillinn (eins og í gettext):

- Vefur: `@T("…")` / `@F("… {0}", x)` í Razor, `Ui.T` / `Ui.F` í C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Viðbiði: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Sameiginlegur texti (viðburðir, öryggisprófun, viðvörunarflokkar, aðstoðartilboð): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Viðvörunarorð fyrir hvert tungumál: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Taflir með merkingum eru á milli `// i18n-keys:start <katalog>` og `// i18n-keys:end`.

Viðbiðinn geymir viðburði með sniði og breytum (`LocText`) svo að vefurinn birti þá á tungumáli
viðkomandi foreldris. Push-tilkynningar fara á því tungumáli sem flestir foreldrar fjölskyldunnar hafa valið.

Eftir breytingar eða viðbætur í texta:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` mistekst ef tungumál hefur ekki þýtt texta, fráták `{0}` víkja af eða
lyklalistar eru úreltar. Nýtt tungumál kemur inn í `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Gagnagrunnsflutningar

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Leyndarmál og Git

Eftir afritun, virkja leyndarvörðinn einu sinni:

```bash
git config core.hooksPath .githooks
```

Hook-ið `.githooks/pre-commit` kemur í veg fyrir commit með:

- Gagnagrunnum, lyklum, vottorðum, `.env`-skrár, Exe-skrár
- dæmigerðum leyndarmálsmynstrum (einkalyklar, GitHub-/AWS-tákn, DuckDNS-tákn, lykilorðsskipti)
- **gildum** umhverfisbreyta sem eru nafngreindar í `.git/secret-envvars.txt` (t.d. netþjónslykilorð)
- persónulegum mynstrum úr `.git/secret-patterns.txt` (eigin lén, nafn, heimilisnetfang …)

Báðar `.git/…`-skrárnar eru aðeins stafrænar og verða aldrei committaðar.

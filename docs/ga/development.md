<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Forbairt

## Réamhriachtanais

- .NET SDK 10 (féach `global.json`)
- Windows don chliant. Oibríonn an freastalaí faoi Linux agus macOS freisin.

## Tógáil agus tástáil

```bash
dotnet build PaCo.slnx
dotnet test
```

Cuimsíonn na tástálacha:

- **Croílár**: Rialacha ama (cuóta, fuinneoga ama, am breise, cóid), Cóid dhíghlasála (lúthchleas, lá/leanbh mícheart),
  Seiceáil síniúcháin, Glas brú-fhórsa
- **Freastalaí/API**: Cúpláil (cóid aonuaire), mapáil cuntais, sioncronú le seiceáil síniúcháin, diúltú do leanaí coimhthíocha agus
  comharthaí míchearta, **scaradh teanantach**
- **Comhéadan Gréasáin Deireadh-go-Deireadh**: Logáil isteach riarthóra le TOTP → cuireadh → pasfhocal + 2FA → cruthaigh leanbh → rialacha →
  am breise, cóid dhíghlasála, glas → gach leathanach. Chomh maith leis sin, glas cuntais tar éis iarrachtaí teipthe.

I gcás an chliaint Windows, tá tástáil VM ann freisin (suiteáil, imeacht ama, glas, dílogáil), féach
`tests/e2e-vm/` (le teacht).

## Tosaigh an freastalaí go háitiúil

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Titeann na sonraí isteach i `src/PaCo.Server/paco-data/` (git-ignóráilte).

## Cliant

Aon `PaCo.exe` amháin le roinnt ról:

| Glao | Ról |
|---|---|
| `PaCo.exe` | Aistritheoir suiteála (cliceáil dúbailte, iarrann sé cearta riarthóra) |
| `PaCo.exe --service` | Seirbhís Windows (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Aighne seisiúin, tosaithe ag an tseirbhís mar SYSTEM i seisiún an linbh |
| `PaCo.exe --uninstall` | Díshuiteáil |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Suiteáil neamh-mhaoinithe |

Foilsigh mar chomhad aonair féinchuimsitheach (cuimsíonn sé am rith .NET):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Déanann an tógáil Docker é seo go huathoibríoch agus cuirimid an comhad mar `PaCo-Setup.exe` isteach san íomhá freastalaí. Ag an
íoslódáil, ceanglaíonn an freastalaí seoladh an fhreastalaí agus an cód cúplála leis an gcomhad (`SetupPayload`).

## Aistriúcháin

Is é Gearmáinis an teanga fhoinse. Is é an téacs Gearmáinis an eochair freisin (mar le gettext):

- Láithreán gréasáin: `@T("…")` / `@F("… {0}", x)` i Razor, `Ui.T` / `Ui.F` i C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Cliant: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Téacsanna coitianta (imeachtaí, seiceáil slándála, catagóirí aláraim, tairiscint cabhrach): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Eochairfhocail aláraim de réir teanga: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Tá táblaí lipéad suite idir `// i18n-keys:start <katalog>` agus `// i18n-keys:end`.

Stórálaíonn an cliant imeachtaí le teimpléad agus argóintí (`LocText`) ionas go dtaispeánann an láithreán gréasáin iad sa teanga
atá roghnaithe ag an tuisce atá i gceist. Téann teachtaireachtaí brú chun cinn sa teanga a roghnaigh formhór na dteaghlach.

Tar éis téacsanna a athrú nó a chur leis:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

Teipfidh ar `I18nTests` mura bhfuil teanga ag aistriú téacs, má tá athróga `{0}` difriúil, nó má tá liostaí eochracha
seanda. Cuirtear teanga nua i `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Imirceachtaí bunachair sonraí

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Rúin agus Git

Tar éis clónáil, cumasaigh an garda rúin uair amháin:

```bash
git config core.hooksPath .githooks
```

Blocálann an hook `.githooks/pre-commit` commits le:

- Bunachair sonraí, eochracha, deimhnithe, comhaid `.env`, comhaid Exe
- Patrúin rúin tipiciúla (Eochracha Príobháideacha, Comharthaí GitHub-/AWS, Cóid DuckDNS, Sannadh pasfhocal)
- **Luachanna** athróga timpeallachta a bhfuil a n-ainmneacha i `.git/secret-envvars.txt` (m.sh. pasfhocail freastalaí)
- Patrúin phearsanta ó `.git/secret-patterns.txt` (do fhearann féin, ainm, IP baile …)

Tá an dá chomhad `.git/…` suite go háitiúil amháin agus ní dhéantar iad a commit riamh.

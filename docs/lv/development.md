<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Izstrāde

## Priekšnosacījumi

- .NET SDK 10 (skatiet `global.json`)
- Windows klientam. Serveris darbojas arī Linux un macOS.

## Būvēšana un testēšana

```bash
dotnet build PaCo.slnx
dotnet test
```

Testi ietver:

- **Kodols**: laika noteikumi (kvotas, laika logi, papildu laiks, kodi), atslēdzēji (manipulācija, nepareiza diena/bērns),
  paraksta pārbaude, brute-force bloķēšana
- **Serveris/API**: saistīšana (vienreizējais kods), konta piešķiršana, sinhronizācija ar paraksta pārbaudi, svešu bērnu un
  nepareizu token noraidīšana, **multitenanta izolācija**
- **End-to-end tīmekļa saskarne**: administratora pieteikšanās ar TOTP → uzaicinājums → parole + 2FA → bērna izveide → noteikumi →
  papildu laiks, atslēdzējs, bloķēšana → visas lapas. Papildus konta bloķēšana pēc neveiksmīgiem mēģinājumiem.

Windows klientam ir pieejams arī VM tests (instalācija, laika norise, bloķēšana, atvienošanās), skatiet
`tests/e2e-vm/` (drīzumā).

Servera lokālā palaišana

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Dati tiek glabāti `src/PaCo.Server/paco-data/` (ignorēti git).

## Klients

Viena vienīga `PaCo.exe` ar vairākām lomām:

| Izpildes komanda | Loma |
|---|---|
| `PaCo.exe` | Instalācijas vednis (divkāršs klikšķis, pieprasa administratora tiesības) |
| `PaCo.exe --service` | Windows pakalpojums (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Sesijas aģents, ko pakalpojums palaiž kā SYSTEM bērna sesijā |
| `PaCo.exe --uninstall` | Atinstalēšana |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Neuzraudzīta instalācija |

Publikošana kā patstāvīga vienfaila lietotne (iekļauj .NET izpildlaiku):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Docker būvējums to veic automātiski un ievieto failu kā `PaCo-Setup.exe` servera attēlā. Lejupielādējot
serveris pievieno failam servera adresi un saistīšanas kodu (`SetupPayload`).

## Tulkojumi

Avota valoda ir vācu. Vācu teksts vienlaikus ir atslēga (kā gettext):

- Tīmekļa vietne: `@T("…")` / `@F("… {0}", x)` Razor, `Ui.T` / `Ui.F` C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Klients: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Kopīgi teksti (notikumi, drošības pārbaude, brīdinājumu kategorijas, palīdzības piedāvājums): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Brīdinājumu atslēgvārdi katrā valodā: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Etiķešu tabulas atrodas starp `// i18n-keys:start <katalog>` un `// i18n-keys:end`.

Klients saglabā notikumus ar šablonu un argumentiem (`LocText`), lai tīmekļa vietne tos rādītu attiecīgā vecāka valodā.
Push paziņojumi tiek sūtīti valodā, ko ir izvēlējušies lielākais daļas ģimenes vecāku.

Pēc tekstu maiņas vai pievienošanas:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` neizdodas, ja kāda valoda nav iztulkojusi tekstu, `{0}` aizstājēji neatbilst vai
atslēgu saraksti ir novecojuši. Jauna valoda jāpievieno `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Datubāzes migrācijas

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Noslēpumi un Git

Pēc klonēšanas vienu reizi aktivizējiet noslēpumu sargu:

```bash
git config core.hooksPath .githooks
```

Hook `.githooks/pre-commit` bloķē komitus ar:

- datubāzēm, atslēgām, sertifikātiem, `.env` failiem, Exe failiem
- tipiskiem noslēpumu paraugiem (privātās atslēgas, GitHub-/AWS tokeni, DuckDNS tokens, paroles piešķirumi)
- mainīgo **vērtībām**, kuru nosaukumi ir norādīti `.git/secret-envvars.txt` (piem., servera paroles)
- personīgiem paraugiem no `.git/secret-patterns.txt` (paša domēna, vārds, mājas IP …)

Abi `.git/…` faili atrodas tikai lokāli un nekad netiek komitēti.

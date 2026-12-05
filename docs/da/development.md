<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Udvikling

## Forudsætninger

- .NET SDK 10 (se `global.json`)
- Windows til klienten. Serveren kører også på Linux og macOS.

## Bygning og test

```bash
dotnet build PaCo.slnx
dotnet test
```

Testene omfatter:

- **Kerne**: Tidsregler (kvoter, tidsvinduer, ekstra tid, koder), aktiveringskoder (manipulation, forkert dag/barn),
  signaturkontrol, brute-force-blokering
- **Server/API**: Parring (engangskode), kontotildeling, synkronisering med signaturkontrol, afvisning af fremmede børn og
  forkerte tokens, **lejerisolering**
- **Slut-til-slut webgrænseflade**: Admin-login med TOTP → invitation → adgangskode + 2FA → opret barn → regler →
  ekstra tid, aktiveringskode, blokering → alle sider. Derudover en kontoblokering efter mislykkede forsøg.

For Windows-klienten findes der desuden en VM-test (installation, tidsforløb, blokering, afmelding), se
`tests/e2e-vm/` (følger).

## Start server lokalt

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Dataene gemmes i `src/PaCo.Server/paco-data/` (git-ignoreret).

## Klient

En enkelt `PaCo.exe` med flere roller:

| Kald | Rolle |
|---|---|
| `PaCo.exe` | Installationsassistent (dobbeltklik, anmoder om adminrettigheder) |
| `PaCo.exe --service` | Windows-tjeneste (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Sessions-agent, startet af tjenesten som SYSTEM i børnesessionen |
| `PaCo.exe --uninstall` | Afinstallation |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | uovervåget installation |

Udgiv som selvstændig enkeltfil (indeholder .NET-luftfart):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Docker-bygningen gør dette automatisk og placerer filen som `PaCo-Setup.exe` i serverbilledet. Ved download
tilføjer serveren serveradresse og parringskode til filen (`SetupPayload`).

## Oversættelser

Kildesproget er tysk. Den tyske tekst er samtidig nøglen (som ved gettext):

- Website: `@T("…")` / `@F("… {0}", x)` i Razor, `Ui.T` / `Ui.F` i C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Klient: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Fælles tekster (hændelser, sikkerhedstjek, alarmkategorier, hjælpeudbud): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Alarmnøgleord pr. sprog: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Tabeller med etiketter står mellem `// i18n-keys:start <katalog>` og `// i18n-keys:end`.

Klienten gemmer hændelser med skabelon og argumenter (`LocText`), så websiteet kan vise dem på det respektive
forældres sprog. Push-beskeder sendes på det sprog, som de fleste forældre i familien har valgt.

Efter ændring eller tilføjelse af tekster:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` fejler, hvis et sprog ikke oversætter en tekst, pladsholderne `{0}` afviger, eller
nøglelisterne er forældede. Et nyt sprog tilføjes i `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Database-migrationer

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Hemmeligheder og Git

Aktivér Secret-wachen én gang efter kloning:

```bash
git config core.hooksPath .githooks
```

Hook'en `.githooks/pre-commit` blokerer commits med:

- Databaser, nøgler, certifikater, `.env`-filer, exe-filer
- typiske hemmelighedsmønstre (private nøgler, GitHub-/AWS-tokens, DuckDNS-token, adgangskodetildelinger)
- **værdierne** af miljøvariabler, hvis navne står i `.git/secret-envvars.txt` (f.eks. serveradgangskoder)
- personlige mønstre fra `.git/secret-patterns.txt` (eget domæne, navn, privat IP …)

Begge `.git/…`-filer findes kun lokalt og committes aldrig.

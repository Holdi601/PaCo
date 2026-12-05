<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Ontwikkeling

## Vereisten

- .NET SDK 10 (zie `global.json`)
- Windows voor de client. De server draait ook op Linux en macOS.

## Bouwen en testen

```bash
dotnet build PaCo.slnx
dotnet test
```

De tests omvatten:

- **Kern**: Tijdregels (quota, tijdvensters, extra tijd, codes), ontgrendelcodes (manipulatie, verkeerde dag/child),
  signatuurcontrole, brute-force-blokkade
- **Server/API**: Koppeling (eenmalige code), accounttoewijzing, synchronisatie met signatuurcontrole, afwijzing van vreemde kinderen en
  onjuiste tokens, **tenantisolatie**
- **End-to-end webinterface**: Admin-login met TOTP → uitnodiging → wachtwoord + 2FA → kind aanmaken → regels →
  extra tijd, ontgrendelcode, blokkade → alle pagina's. Daarnaast een accountblokkade na mislukte pogingen.

Voor de Windows-client is er bovendien een VM-test (installatie, tijdsverloop, blokkade, afmelding), zie
`tests/e2e-vm/` (volgt).

## Server lokaal starten

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

De gegevens worden opgeslagen in `src/PaCo.Server/paco-data/` (git-ignored).

## Client

Eén enkele `PaCo.exe` met meerdere rollen:

| Aanroep | Rol |
|---|---|
| `PaCo.exe` | Installatiewizard (dubbelklik, vraagt om beheerdersrechten) |
| `PaCo.exe --service` | Windows-service (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Sessie-agent, gestart door de service als SYSTEM in de kindsessie |
| `PaCo.exe --uninstall` | Deïnstallatie |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Onbeheerde installatie |

Publiceren als zelfstandig enkelvoudig bestand (bevat de .NET-runtime):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

De Docker-build doet dit automatisch en plaatst het bestand als `PaCo-Setup.exe` in de server-image. Bij download
voegt de server het serveradres en de koppelingscode toe aan het bestand (`SetupPayload`).

## Vertalingen

De brontaal is Duits. De Duitse tekst is tegelijkertijd de sleutel (zoals bij gettext):

- Website: `@T("…")` / `@F("… {0}", x)` in Razor, `Ui.T` / `Ui.F` in C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Client: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Gemeenschappelijke teksten (gebeurtenissen, veiligheidscontrole, alarmcategorieën, hulpaanbod): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Alarmtrefwoorden per taal: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Tabellen met labels staan tussen `// i18n-keys:start <katalog>` en `// i18n-keys:end`.

De client slaat gebeurtenissen op met sjabloon en argumenten (`LocText`), zodat de website deze in de taal van de
betreffende ouder weergeeft. Pushberichten worden verzonden in de taal die de meeste ouders van het gezin hebben gekozen.

Na het wijzigen of toevoegen van teksten:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` faalt als een taal een tekst niet vertaalt, placeholders `{0}` afwijken of de
sleutellijsten verouderd zijn. Een nieuwe taal komt in `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Databasemigraties

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Geheime gegevens en Git

Na het klonen eenmalig de secret-watcher activeren:

```bash
git config core.hooksPath .githooks
```

De hook `.githooks/pre-commit` blokkeert commits met:

- Databases, sleutels, certificaten, `.env`-bestanden, exe-bestanden
- Typische patronen voor geheime gegevens (privésleutels, GitHub-/AWS-tokens, DuckDNS-token, wachtwoordtoewijzingen)
- De **waarden** van omgevingsvariabelen waarvan de namen in `.git/secret-envvars.txt` staan (bijv. serverwachtwoorden)
- Persoonlijke patronen uit `.git/secret-patterns.txt` (eigen domein, naam, thuis-IP …)

Beide `.git/…`-bestanden liggen alleen lokaal en worden nooit ge-committed.

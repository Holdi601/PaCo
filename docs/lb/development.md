<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Entwécklung

## Viraussetzungen

- .NET SDK 10 (kuckt `global.json`)
- Windows fir de Client. De Server leeft och ënner Linux a macOS.

## Bauen an testen

```bash
dotnet build PaCo.slnx
dotnet test
```

D'Tester enthalen:

- **Kär**: Zäitreegelen (Kontingent, Zäitfenster, Zousätzlech Zäit, Codes), Fräischaltcodes (Manipulatioun, falschen Dag/Kind),
  Signaturprüfung, Brute-Force-Spär
- **Server/API**: Koppelung (Eenmol-Code), Kontenzouuerdnung, Sync mat Signaturprüfung, Oflehnung vu friemden Kanner a
  falschen Tokens, **Mandantentrennung**
- **Ende-zu-Ende Weboberfläch**: Admin-Login mat TOTP → Invitatioun → Passwuert + 2FA → Kind unleeën → Reegelen →
  Zousätzlech Zäit, Fräischaltcode, Spär → all Säiten. Donieft eng Kontospär no Feeler-Versich.

Fir de Windows-Client gëtt et zousätzlech e VM-Test (Installatioun, Zäitoflaf, Spär, Ofmeldung), kuckt
`tests/e2e-vm/` (follegt).

## Server lokal starten

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

D'Daten landen an `src/PaCo.Server/paco-data/` (git-ignoriert).

## Client

Eng eenzeg `PaCo.exe` mat méi Rollen:

| Opgeruff | Roll |
|---|---|
| `PaCo.exe` | Installatiouns-Assistent (Duebelklick, freet Admin-Rechter un) |
| `PaCo.exe --service` | Windows-Dienst (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Sessioun-Agent, vum Dienst als SYSTEM an der Kanner-Sessioun gestart |
| `PaCo.exe --uninstall` | Deinstallatioun |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | onopgesinn Installatioun |

Verëffentlechen als eigenstänneg Eenzeldatei (enthält d'.NET-Lafzäit):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Den Docker-Build mécht dat automatesch a leet d'Datei als `PaCo-Setup.exe` an d'Server-Image. Beim Download
hängt de Server Serveradresse a Koppelungscode un d'Datei un (`SetupPayload`).

## Iwwersetzungen

D'Quellsprooch ass Däitsch. Den däitschen Text ass gläichzäiteg de Schlëssel (wéi bei gettext):

- Websäit: `@T("…")` / `@F("… {0}", x)` an Razor, `Ui.T` / `Ui.F` an C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Client: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Gemengsen Texter (Ereegnesser, Sécherheets-Check, Alarm-Kategorien, Hëllef-Angebued): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Alarm-Stéchwierder pro Sprooch: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Tabellë vu Beschrëftunge stinn tëscht `// i18n-keys:start <katalog>` an `// i18n-keys:end`.

De Client späichert Ereegnesser mat Virlag an Argumenter (`LocText`), domat d'Websäit se an der Sprooch vum
jeweilgen Elterendeel uweist. Push-Nofréchte ginn an der Sprooch, déi déi meescht Elteren vun der Famill gewielt hunn.

No dem Änneren oder Dobäisetze vu Texter:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` schléit feel, wann eng Sprooch e Text net iwwersetzt, Plazhalter `{0}` ofwäichen oder d'
Schlëssel-Lëschte veralt sinn. Eng nei Sprooch kënnt an `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Datebank-Migratiounen

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Geheimnesser a Git

No dem Klonen eemol de Secret-Wächter aktivéieren:

```bash
git config core.hooksPath .githooks
```

Den Hook `.githooks/pre-commit` blockéiert Commits mat:

- Datebanken, Schlësselen, Zertifikater, `.env`-Dateien, Exe-Dateien
- typesche Geheimness-Muster (Private Keys, GitHub-/AWS-Tokens, DuckDNS-Token, Passwuert-Zouuerdnungen)
- de **Wäerter** vu Ëmgéigendvariabelen, där hir Nimm an `.git/secret-envvars.txt` stinn (z. B. Server-Passwieder)
- perséinleche Muster aus `.git/secret-patterns.txt` (eegen Domain, Numm, Heem-IP …)

Déi béid `.git/…`-Dateien leien nëmmen lokal a ginn ni committet.

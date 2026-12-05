<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Vývoj

## Předpoklady

- .NET SDK 10 (viz `global.json`)
- Windows pro klienta. Server běží také pod Linuxem a macOS.

## Sestavení a testování

```bash
dotnet build PaCo.slnx
dotnet test
```

Testy zahrnují:

- **Jádro**: Časová pravidla (kvóta, časové okno, dodatečný čas, kódy), odemykací kódy (manipulace, špatný den/dítě),
  ověření podpisu, blokování proti brute-force
- **Server/API**: Párování (jednorázový kód), přiřazení účtu, synchronizace s ověřením podpisu, zamítnutí cizích dětí a
  neplatných tokenů, **oddělení tenantů**
- **End-to-end webové rozhraní**: Přihlášení administrátora pomocí TOTP → pozvánka → heslo + 2FA → vytvoření dítěte → pravidla →
  dodatečný čas, odemykací kód, blokování → všechny stránky. K tomu zablokování účtu po neúspěšných pokusech.

Pro Windows klienta existuje navíc test ve virtuálním stroji (instalace, uplynutí času, blokování, odhlášení), viz
`tests/e2e-vm/` (následně).

## Lokální spuštění serveru

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Data se ukládají do `src/PaCo.Server/paco-data/` (ignorováno git).

## Klient

Jediný soubor `PaCo.exe` s více rolemi:

| Spuštění | Role |
|---|---|
| `PaCo.exe` | Průvodce instalací (dvojité kliknutí, vyžaduje administrátorská práva) |
| `PaCo.exe --service` | Služba Windows (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Agent relace, spouštěný službou jako SYSTEM v relaci dítěte |
| `PaCo.exe --uninstall` | Odinstalace |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Neobsluhovaná instalace |

Publikování jako samostatný jednosouborový spustitelný soubor (obsahuje běhové prostředí .NET):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Docker build toto provádí automaticky a umisťuje soubor jako `PaCo-Setup.exe` do obrazu serveru. Při stahování
server připojí adresu serveru a párovací kód k souboru (`SetupPayload`).

## Překlady

Zdrojový jazyk je němčina. Německý text slouží zároveň jako klíč (podobně jako u gettext):

- Webová stránka: `@T("…")` / `@F("… {0}", x)` v Razor, `Ui.T` / `Ui.F` v C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Klient: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Společné texty (události, kontrola zabezpečení, kategorie alarmů, nabídka pomoci): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Klíčová slova alarmů pro každý jazyk: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Tabulky popisků se nacházejí mezi `// i18n-keys:start <katalog>` a `// i18n-keys:end`.

Klient ukládá události s šablonou a argumenty (`LocText`), aby je webová stránka mohla zobrazit v jazyce
příslušného rodiče. Push zprávy se odesílají v jazyce, který zvolila většina rodičů dané rodiny.

Po změně nebo přidání textů:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` selžou, pokud nějaký jazyk nemá přeložený text, liší se zástupné symboly `{0}` nebo jsou
seznamy klíčů zastaralé. Nový jazyk se přidá do `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Migrace databáze

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Tajemství a Git

Po klonování jednou aktivujte strážce tajemství:

```bash
git config core.hooksPath .githooks
```

Hook `.githooks/pre-commit` blokuje commity obsahující:

- Databáze, klíče, certifikáty, soubory `.env`, spustitelné soubory Exe
- Typické vzory tajemství (privátní klíče, tokeny GitHub/AWS, token DuckDNS, přiřazení hesel)
- **Hodnoty** proměnných prostředí, jejichž názvy jsou uvedeny v `.git/secret-envvars.txt` (např. hesla serveru)
- Osobní vzory z `.git/secret-patterns.txt` (vlastní doména, jméno, IP adresa domova …)

Oba soubory `.git/…` se nacházejí pouze lokálně a nikdy se neodešlou do commitu.

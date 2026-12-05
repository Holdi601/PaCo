<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Fejlesztés

## Előfeltételek

- .NET SDK 10 (lásd `global.json`)
- Windows a klienshez. A szerver Linuxon és macOS-en is fut.

## Fordítás és tesztelés

```bash
dotnet build PaCo.slnx
dotnet test
```

A tesztek tartalmazzák:

- **Mag**: Időszabályok (kvóta, időablak, extra idő, kódok), feloldó kódok (manipuláció, rossz nap/gyermek),
  aláírásellenőrzés, brute-force blokkolás
- **Szerver/API**: Párosítás (egyszeri kód), fiókhozzárendelés, szinkronizálás aláírásellenőrzéssel, idegen gyerekek és
  hibás tokenek elutasítása, **bérlői elkülönítés**
- **Végponttól végpontig webes felület**: Admin bejelentkezés TOTP-val → meghívó → jelszó + 2FA → gyermek létrehozása → szabályok →
  extra idő, feloldó kód, blokkolás → minden oldal. Ehhez hozzá tartozik a fiók zárolása sikertelen próbálkozások után.

A Windows klienshez további VM teszt érhető el (telepítés, időeltelt, blokkolás, kijelentkezés), lásd
`tests/e2e-vm/` (közelgőben).

## Szerver helyi indítása

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Az adatok a `src/PaCo.Server/paco-data/` mappába kerülnek (git által ignorált).

## Kliens

Egyetlen `PaCo.exe` több szerepkörrel:

| Hívás | Szerep |
|---|---|
| `PaCo.exe` | Telepítő varázsló (dupla kattintás, admin jogosultságot kér) |
| `PaCo.exe --service` | Windows szolgáltatás (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Munkamenet-ügynök, a szolgáltatás által SYSTEM-ként indítva a gyermek munkamenetében |
| `PaCo.exe --uninstall` | Eltávolítás |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Felügyelet nélküli telepítés |

Közzététel önálló, egyfájlos alkalmazásként (tartalmazza a .NET futtatókörnyezetet):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

A Docker build ezt automatikusan elvégzi, és a fájlt `PaCo-Setup.exe` néven helyezi el a szerver image-ben. Letöltéskor
a szerver hozzákapcsolja a szervercímet és a párosítási kódot a fájlhoz (`SetupPayload`).

## Fordítások

Az forrásnyelv a német. A német szöveg egyben a kulcs is (mint gettext esetén):

- Weboldal: `@T("…")` / `@F("… {0}", x)` Razor-ban, `Ui.T` / `Ui.F` C#-ban → `src/PaCo.Server/I18n/server.{lang}.json`
- Kliens: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Közös szövegek (események, biztonsági ellenőrzés, riasztási kategóriák, segítségnyújtás): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Riasztási kulcsszavak nyelvenként: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Címkék táblázatai a `// i18n-keys:start <katalog>` és `// i18n-keys:end` között találhatók.

A kliens az eseményeket sablonnal és argumentumokkal tárolja (`LocText`), hogy a weboldal az adott szülő nyelvén jelenítse meg őket. A push üzenetek abba a nyelvbe mennek, amelyet a család legtöbb szülője választott.

Szövegek módosítása vagy hozzáadása után:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` hibát jelez, ha egy nyelv nem fordít le egy szöveget, a helyettesítők `{0}` eltérnek, vagy a kulcslisták elavultak. Egy új nyelvet a `Languages.All`-ban (`src/PaCo.Shared/I18n/Languages.cs`) kell regisztrálni.

## Adatbázis migrációk

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Titkok és Git

A klónozás után egyszer aktiváld a titokőröt:

```bash
git config core.hooksPath .githooks
```

A `.githooks/pre-commit` hook blokkolja a commitokat, amelyek tartalmazzák:

- Adatbázisokat, kulcsokat, tanúsítványokat, `.env` fájlokat, Exe fájlokat
- Tipikus titkok mintáit (privát kulcsok, GitHub-/AWS tokenek, DuckDNS token, jelszó hozzárendelések)
- Azon környezeti változók **értékeit**, amelyek nevei a `.git/secret-envvars.txt`-ben szerepelnek (pl. szerver jelszavak)
- Személyes mintákat a `.git/secret-patterns.txt`-ből (saját domain, név, otthoni IP …)

Mindkét `.git/…` fájl csak lokálisan létezik, és soha nem kerül commitra.

<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Arendus

## Eeltingimused

- .NET SDK 10 (vaata `global.json`)
- Windows kliendi jaoks. Server töötab ka Linuxis ja macOS-is.

## Ehitamine ja testimine

```bash
dotnet build PaCo.slnx
dotnet test
```

Testid hõlmavad:

- **Tuum**: ajareeglid (kvoot, ajavahemik, lisaaeg, koodid), vabastuskoodid (manipuleerimine, vale päev/laps),
  allkirja kontroll, brutforce'i blokeering
- **Server/API**: sidumine (ühekordne kood), kontode määramine, sünkroonimine allkirjakontrolliga, võõraste laste ja
  vigade tokenite keelamine, **tenantide eraldatus**
- **Otsast lõpuni veebiliides**: admini sisselogimine TOTP-ga → kutse → parool + 2FA → lapse loomine → reeglid →
  lisaaeg, vabastuskood, blokeering → kõik lehed. Lisaks konto blokeering pärast ebaõnnestunud katseid.

Windowsi kliendi jaoks on lisaks VM-test (paigaldamine, aja möödumine, blokeering, lahkumine), vaata
`tests/e2e-vm/` (tulekul).

## Serveri käivitamine kohalikult

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Andmed salvestatakse kausta `src/PaCo.Server/paco-data/` (git ignore'itud).

## Klient

Üksainus `PaCo.exe` mitme rolliga:

| Käivitus | Roll |
|---|---|
| `PaCo.exe` | Paigaldusassistent (topeltklõps, küsib admini õigusi) |
| `PaCo.exe --service` | Windowsi teenus (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Seansi agent, käivitatud teenuse poolt SYSTEM-ina lapse seanssis |
| `PaCo.exe --uninstall` | Desinstallimine |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Jälgimata paigaldamine |

Avaldamine iseseisva ühe failina (sisaldab .NET-i käitusaja):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Dockeri ehitus teeb seda automaatselt ja paneb faili nimega `PaCo-Setup.exe` serveri pildisse. Allalaadimisel
lisab server failile serveri aadressi ja sidumiskoodi (`SetupPayload`).

## Tõlked

Allikakeel on saksa keel. Saksa tekst on korraga ka võti (nagu gettext'i puhul):

- Veebileht: `@T("…")` / `@F("… {0}", x)` Razoris, `Ui.T` / `Ui.F` C#-s → `src/PaCo.Server/I18n/server.{lang}.json`
- Klient: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Ühised tekstid (sündmused, turvakontroll, häirekategooriad, abipakkumine): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Häiresõnad keele kaupa: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Siltide tabelid asuvad vahemikus `// i18n-keys:start <katalog>` ja `// i18n-keys:end`.

Klient salvestab sündmused malli ja argumentidega (`LocText`), et veebileht saaks neid kuvada vastava lapsevanema
keeles. Push-teated saadetakse keeles, mille on valinud enamik perekonna vanemaid.

Pärast tekstide muutmist või lisamist:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` ebaõnnestub, kui mõni keel ei tõlgi teksti, kohatäitjad `{0}` erinevad või
võtmete loendid on aegunud. Uus keel lisatakse `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Andmebaasi migratsioonid

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Salad ja Git

Pärast kloonimist aktiveeri korra saladuste valve:

```bash
git config core.hooksPath .githooks
```

Hook `.githooks/pre-commit` blokeerib commit'id, mis sisaldavad:

- andmebaase, võtmeid, sertifikaate, `.env`-faile, Exe-faile
- tüüpilisi saladusmustreid (privaatsed võtmed, GitHub-/AWS-tokenid, DuckDNS-token, parooli määramised)
- keskkonnamuutujate **väärtusi**, mille nimed on `.git/secret-envvars.txt` failis (nt serveri paroolid)
- isiklikke mustreid `.git/secret-patterns.txt` failist (oma domeen, nimi, kodune IP …)

Mõlemad `.git/…`-failid asuvad ainult kohalikult ja neid ei committita kunagi.

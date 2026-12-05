<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Razvoj

## Preduvjeti

- .NET SDK 10 (pogledaj `global.json`)
- Windows za klijent. Server radi i na Linuxu i macOS-u.

## Izgradnja i testiranje

```bash
dotnet build PaCo.slnx
dotnet test
```

Testovi obuhvaćaju:

- **Jezgra**: vremenska pravila (kvota, vremenski prozori, dodatno vrijeme, kodovi), kodovi za otključavanje (manipulacija, pogrešan dan/dijete),
  provjera potpisa, blokada zbog brute-force napada
- **Server/API**: uparivanje (jednokratni kod), mapiranje računa, sinkronizacija s provjerom potpisa, odbijanje tuđe djece i
  pogrešnih tokena, **odvajanje klijenata**
- **Krajnji do krajnji test web sučelja**: prijava administratora s TOTP → pozivnica → lozinka + 2FA → dodavanje djeteta → pravila →
  dodatno vrijeme, kod za otključavanje, blokada → sve stranice. Uz to i blokada računa nakon neuspjelih pokušaja.

Za Windows klijent postoji dodatni VM test (instalacija, istek vremena, blokada, odjava), pogledaj
`tests/e2e-vm/` (uslijedi).

## Pokretanje servera lokalno

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Podaci se spremaju u `src/PaCo.Server/paco-data/` (ignorira git).

## Klijent

Jedina `PaCo.exe` s više uloga:

| Poziv | Uloga |
|---|---|
| `PaCo.exe` | Čarobnjak za instalaciju (dvoklik, traži administratorska prava) |
| `PaCo.exe --service` | Windows usluga (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Agent sesije, pokreće ga usluga kao SYSTEM u dječjoj sesiji |
| `PaCo.exe --uninstall` | Deinstalacija |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Nepraćena instalacija |

Objavljivanje kao samostalna pojedinačna datoteka (sadrži .NET runtime):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Docker build to radi automatski i stavlja datoteku kao `PaCo-Setup.exe` u server sliku. Prilikom preuzimanja
server dodaje adresu servera i kod za uparivanje na datoteku (`SetupPayload`).

## Prijevodi

Izvorni jezik je njemački. Njemački tekst je ujedno i ključ (kao kod gettext-a):

- Web stranica: `@T("…")` / `@F("… {0}", x)` u Razoru, `Ui.T` / `Ui.F` u C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Klijent: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Zajednički tekstovi (događaji, sigurnosna provjera, kategorije alarma, ponuda pomoći): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Ključne riječi alarma po jeziku: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Tablice oznaka nalaze se između `// i18n-keys:start <katalog>` i `// i18n-keys:end`.

Klijent sprema događaje s predloškom i argumentima (`LocText`) kako bi web stranica prikazala iste na jeziku
odgovarajućeg roditelja. Push poruke šalju se na jeziku koji je odabrala većina roditelja u obitelji.

Nakon izmjene ili dodavanja tekstova:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` ne prolazi ako neki jezik nema preveden tekst, placeholderi `{0}` se razlikuju ili su
popisi ključeva zastarjeli. Novi jezik se dodaje u `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Migracije baze podataka

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Tajne i Git

Nakon kloniranja jednom aktiviraj čuvara tajni:

```bash
git config core.hooksPath .githooks
```

Hook `.githooks/pre-commit` blokira commite s:

- Bazama podataka, ključevima, certifikatima, `.env` datotekama, Exe datotekama
- tipičnim obrascima tajni (privatni ključevi, GitHub-/AWS tokeni, DuckDNS token, dodjele lozinki)
- **vrijednostima** varijabli okruženja čija su imena navedena u `.git/secret-envvars.txt` (npr. lozinke servera)
- osobnim obrascima iz `.git/secret-patterns.txt` (vlastita domena, ime, kućni IP …)

Obje `.git/…` datoteke nalaze se samo lokalno i nikada se ne committaju.

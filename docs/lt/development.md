<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Plėtojimas

## Reikalavimai

- .NET SDK 10 (žr. `global.json`)
- Windows klientui. Serveris taip pat veikia Linux ir macOS sistemose.

## Kūrimas ir testavimas

```bash
dotnet build PaCo.slnx
dotnet test
```

Testai apima:

- **Branduolys**: Laiko taisyklės (limitas, laiko langas, papildomas laikas, kodai), atrakinimo kodai (manipuliacija, neteisinga diena/vaikas),
  parašo tikrinimas, brutforce užraktas
- **Serveris/API**: Susiejimas (vienkartinis kodas), paskyros priskyrimas, sinchronizavimas su parašo tikrinimu, svetimų vaikų ir
  neteisingų žetonų atmetimas, **tinklų atskyrimas**
- **Galinio taško sąsaja**: Administratoriausius prisijungimas naudojant TOTP → pakvietimas → slaptažodis + 2FA → vaiko sukūrimas → taisyklės →
  papildomas laikas, atrakinimo kodas, užraktas → visi puslapiai. Taip pat paskyros užraktas po nesėkmingų bandymų.

Windows klientui taip pat yra VM testas (diegimas, laiko eiga, užraktas, atsijungimas), žr.
`tests/e2e-vm/` (bus pridėta).

## Serverio paleidimas lokaliai

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Duomenys saugomi kataloge `src/PaCo.Server/paco-data/` (ignoruojama git sistemoje).

## Klientas

Vienintelis `PaCo.exe` su keliomis rolėmis:

| Vykdoma komanda | Rolė |
|---|---|
| `PaCo.exe` | Diegimo vedlys (dvigubas spustelėjimas, reikalauja administratoriaus teisių) |
| `PaCo.exe --service` | Windows tarnyba (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Sesijos agentas, kurį tarnyba paleidžia kaip SYSTEM vaiko sesijoje |
| `PaCo.exe --uninstall` | Pašalinimas |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Neautomatinis diegimas |

Publikavimas kaip savarankiškas vienas failas (įtraukia .NET vykdymo aplinką):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Docker kūrimo procesas tai atlieka automatiškai ir įterpia failą į serverio vaizdą pavadinimu `PaCo-Setup.exe`. Atsisiunčiant
serveris prideda serverio adresą ir susiejimo kodą prie failo (`SetupPayload`).

## Vertimai

Šaltinio kalba yra vokiečių. Vokiškas tekstas taip pat yra raktas (kaip gettext sistemoje):

- Svetainė: `@T("…")` / `@F("… {0}", x)` Razor šablonuose, `Ui.T` / `Ui.F` C# kode → `src/PaCo.Server/I18n/server.{lang}.json`
- Klientas: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Bendri tekstai (įvykiai, saugumo patikra, pavojaus kategorijos, pagalbos pasiūlymas): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Pavojaus raktiniai žodžiai kiekvienai kalbai: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Etikečių lentelės yra tarp `// i18n-keys:start <katalog>` ir `// i18n-keys:end`.

Klientas saugo įvykius su šablonu ir argumentais (`LocText`), kad svetainė juos rodytų atitinkamo tėvo kalba.
Push pranešimai siunčiami ta kalba, kurią pasirinko dauguma šeimos narių.

Po tekstų keitimo arba pridėjimo:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` nepavyksta, jei kurioje nors kalboje tekstas neišverstas, skirtukai `{0}` nesutampa arba
raktų sąrašai yra pasenę. Nauja kalba įtraukiama į `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Duomenų bazės migracijos

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Paslaptys ir Git

Po klonavimo vieną kartak aktyvuokite slaptažodžių sargybą:

```bash
git config core.hooksPath .githooks
```

Kabliukas `.githooks/pre-commit` blokuoja įsipareigojimus, kuriuose yra:

- Duomenų bazės, raktai, sertifikatai, `.env` failai, Exe failai
- Tipiniai paslapčių šablonai (privatūs raktai, GitHub-/AWS žetonai, DuckDNS žetonas, slaptažodžių priskyrimai)
- Aplinkos kintamųjų **reikšmės**, kurių pavadinimai yra `.git/secret-envvars.txt` faile (pvz., serverio slaptažodžiai)
- Asmeniniai šablonai iš `.git/secret-patterns.txt` (jūsų domenas, vardas, namų IP adresas …)

Abu `.git/…` failai yra tik lokaliai ir niekada neįsipareigojami.

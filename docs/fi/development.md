<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Kehitys

## Vaatimukset

- .NET SDK 10 (katso `global.json`)
- Windows asiakasohjelmalle. Palvelin toimii myös Linuxissa ja macOS:ssa.

## Kääntäminen ja testaus

```bash
dotnet build PaCo.slnx
dotnet test
```

Testit kattavat:

- **Ydin**: Aikasäännöt (kiintiö, aikavälit, lisäaika, koodit), vapautuskoodit (manipulaatio, väärä päivä/lapsi),
  allekirjoituksen tarkistus, bruteforce-esto
- **Palvelin/API**: Kytkeminen (kertakoodi), tilien yhdistäminen, synkronointi allekirjoituksen tarkistuksella, vieraiden lasten ja
  virheellisten tokenien hylkäys, **asiakasrajat**
- **Päästä päähän web-käyttöliittymä**: Ylläpitäjän kirjautuminen TOTP:lla → kutsu → salasana + 2FA → lapsen luominen → säännöt →
  lisäaika, vapautuskoodi, esto → kaikki sivut. Lisäksi tilin lukitus epäonnistuneiden yritysten jälkeen.

Windows-asiakasohjelmalle on lisäksi VM-testi (asennus, ajan kuluminen, esto, uloskirjautuminen), katso
`tests/e2e-vm/` (tulossa).

## Palvelimen käynnistäminen paikallisesti

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Tiedot tallentuvat hakemistoon `src/PaCo.Server/paco-data/` (ohitettu gitissä).

## Asiakasohjelma

Yksi ainoa `PaCo.exe`, jolla on useita rooleja:

| Suoritus | Rooli |
|---|---|
| `PaCo.exe` | Asennusavustaja (kaksoisklikkaus, pyytää järjestelmänvalvojan oikeuksia) |
| `PaCo.exe --service` | Windows-palvelu (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Istuntoagentti, jonka palvelu käynnistää SYSTEM-oikeuksin lapsen istunnossa |
| `PaCo.exe --uninstall` | Poisto |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Automaattinen asennus |

Julkaise itsenäisenä yksittäistiedostona (sisältää .NET-aikajärjestelmän):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Docker-käännös tekee tämän automaattisesti ja sijoittaa tiedoston nimellä `PaCo-Setup.exe` palvelinkuvaan. Latauksen
yhteydessä palvelin liittää palvelinosoitteen ja kytkemiskoodin tiedostoon (`SetupPayload`).

## Käännökset

Lähdekielenä on saksa. Saksalainen teksti on samalla avain (kuten gettextissä):

- Verkkosivusto: `@T("…")` / `@F("… {0}", x)` Razor-tiedostoissa, `Ui.T` / `Ui.F` C#:ssä → `src/PaCo.Server/I18n/server.{lang}.json`
- Asiakasohjelma: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Yhteiset tekstit (tapahtumat, turvallisuustarkistus, hälytyskategoriat, apuehdotus): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Hälytysten hakusanat kullekin kielelle: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Selitteiden taulukot sijaitsevat merkkien `// i18n-keys:start <katalog>` ja `// i18n-keys:end` välissä.

Asiakasohjelma tallentaa tapahtumat mallin ja argumenttien kanssa (`LocText`), jotta verkkosivusto voi näyttää ne
kunkin vanhemman kielellä. Push-ilmoitukset lähetetään kielellä, jonka suurin osa perheen vanhemmista on valinnut.

Tekstien muuttamisen tai lisäämisen jälkeen:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` epäonnistuu, jos kieli ei käänna tekstiä, paikkamerkit `{0}` poikkeavat toisistaan tai
avainluettelot ovat vanhentuneita. Uusi kieli lisätään kohtaan `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Tietokantamuutokset

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Salaisuudet ja Git

Kloonauksen jälkeen aktivoi salaisuuksien vartija kerran:

```bash
git config core.hooksPath .githooks
```

Hook `.githooks/pre-commit` estää commitit, jotka sisältävät:

- Tietokantoja, avaimia, varmenteita, `.env`-tiedostoja, Exe-tiedostoja
- Tyypillisiä salaisuuksien kuvioita (yksityiset avaimet, GitHub-/AWS-tokenit, DuckDNS-token, salasana-määritykset)
- Ympäristömuuttujien **arvot**, joiden nimet ovat tiedostossa `.git/secret-envvars.txt` (esim. palvelinsalasanat)
- Henkilökohtaiset kuviot tiedostosta `.git/secret-patterns.txt` (oma verkkotunnus, nimi, kotiverkon IP …)

Molemmat `.git/…`-tiedostot ovat vain paikallisesti eikä niitä koskaan commitoida.

<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Rozwój

## Wymagania wstępne

- .NET SDK 10 (zobacz `global.json`)
- Windows dla klienta. Serwer działa również na Linuxie i macOS.

## Budowanie i testowanie

```bash
dotnet build PaCo.slnx
dotnet test
```

Testy obejmują:

- **Rdzeń**: reguły czasowe (limit, okno czasowe, dodatkowy czas, kody), kody odblokowujące (manipulacja, zły dzień/dziecko),
  weryfikacja podpisu, blokada przed atakami brute-force
- **Serwer/API**: parowanie (kod jednorazowy), przypisanie konta, synchronizacja z weryfikacją podpisu, odrzucanie obcych dzieci i
  nieprawidłowych tokenów, **izolacja najemców**
- **Interfejs internetowy end-to-end**: logowanie administratora przez TOTP → zaproszenie → hasło + 2FA → dodanie dziecka → reguły →
  dodatkowy czas, kod odblokowujący, blokada → wszystkie strony. Dodatkowo blokada konta po nieudanych próbach.

Dla klienta Windows istnieje dodatkowo test VM (instalacja, upływ czasu, blokada, wylogowanie), zobacz
`tests/e2e-vm/` (wkrótce).

## Uruchomienie serwera lokalnie

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Dane są przechowywane w `src/PaCo.Server/paco-data/` (ignorowane przez git).

## Klient

Jedyny plik `PaCo.exe` z wieloma rolami:

| Wywołanie | Rola |
|---|---|
| `PaCo.exe` | Kreator instalacji (kliknięcie dwukrotne, żąda uprawnień administratora) |
| `PaCo.exe --service` | Usługa Windows (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Agent sesji, uruchamiany przez usługę jako SYSTEM w sesji dziecka |
| `PaCo.exe --uninstall` | Odinstalowanie |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Instalacja nieinteraktywna |

Publikowanie jako samodzielny pojedynczy plik (zawiera środowisko uruchomieniowe .NET):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Kompilacja Dockerowa robi to automatycznie i umieszcza plik jako `PaCo-Setup.exe` w obrazie serwera. Przy pobieraniu
serwer dołącza adres serwera i kod parowania do pliku (`SetupPayload`).

## Tłumaczenia

Językiem źródłowym jest niemiecki. Tekst niemiecki jest jednocześnie kluczem (jak w gettext):

- Strona internetowa: `@T("…")` / `@F("… {0}", x)` w Razor, `Ui.T` / `Ui.F` w C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Klient: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Wspólne teksty (wydarzenia, kontrola bezpieczeństwa, kategorie alarmów, pomoc): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Słowa kluczowe alarmów dla każdego języka: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Tabele etykiet znajdują się między `// i18n-keys:start <katalog>` a `// i18n-keys:end`.

Klient zapisuje wydarzenia z szablonem i argumentami (`LocText`), aby strona internetowa wyświetlała je w języku
odpowiedniego rodzica. Powiadomienia push są wysyłane w języku, który wybrało większość rodziców danej rodziny.

Po zmianie lub dodaniu tekstów:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` nie powiedzie się, jeśli jakiś język nie przetłumaczy tekstu, placeholdery `{0}` będą się różnić lub listy
kluczy będą nieaktualne. Nowy język należy dodać do `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Migracje bazy danych

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Tajemnice i Git

Po sklonowaniu repozytorium raz aktywuj strażnika sekretów:

```bash
git config core.hooksPath .githooks
```

Hook `.githooks/pre-commit` blokuje commity zawierające:

- Bazy danych, klucze, certyfikaty, pliki `.env`, pliki Exe
- Typowe wzorce sekretów (klucze prywatne, tokeny GitHub/AWS, token DuckDNS, przypisania haseł)
- **Wartości** zmiennych środowiskowych, których nazwy znajdują się w `.git/secret-envvars.txt` (np. hasła serwera)
- Osobiste wzorce z `.git/secret-patterns.txt` (własna domena, imię, adres IP domu …)

Oba pliki `.git/…` są przechowywane tylko lokalnie i nigdy nie są commitowane.

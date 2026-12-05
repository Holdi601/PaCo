<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Ochrona dzieci dla Windows, self-hosted

**➡ Strona projektu ze zdjęciami i instrukcją konfiguracji: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo ogranicza **czas przed ekranem** dzieci na komputerach z Windows, filtruje **strony internetowe i programy** oraz pokazuje rodzicom
**na żywo**, kto właśnie i jak długo korzysta z komputera. Serwer działa na własnym serwerze domowym (Docker). Nie ma chmury ani
subskrypcji, a dane dzieci nie opuszczają lokalnej sieci.

> Powstało jako zamiennik Microsoft Family Safety, który u nas po kilku tygodniach przestawał wymuszać limity czasowe.

## Funkcje

**Dla rodziców (interfejs webowy, również na telefonie)**
- Przegląd dla każdego dziecka: wykorzystany czas dzisiaj, pozostały czas, *czy właśnie korzysta z PC*, aktualny program, status każdego urządzenia (online/offline)
- Szybki wybór **+15 / +30 / +60 minut** lub „bez limitu na dziś”. Jeśli komputer jest online, zmiana działa po kilku sekundach.
- **Zablokuj teraz** (pojedynczo lub wszystkie dzieci)
- **Kody odblokowujące** (np. „30 minut”). Działają również, gdy komputer dziecka jest **offline**, i obowiązują tylko
  dla tego dziecka, tylko dzisiaj i tylko raz.
- Plan tygodniowy: minuty na każdy dzień i dozwolony przedział czasowy (np. 14:00–19:00), z możliwością skopiowania ustawień na inne dni
- Wiele komputerów: dzienny limit czasu dla wszystkich komputerów łącznie lub osobno; pojedyncze komputery (np. laptop szkolny) bez limitu czasu
- **Limity czasowe dla aplikacji, stron internetowych i kategorii** (np. „Gry 60 min”, „Filmy 30 min”) – liczy się tylko to, co jest na pierwszym planie; po przekroczeniu limitu programy są zamykane, a strony internetowe blokowane do północy
- **Czas nauki**: aplikacje edukacyjne i strony edukacyjne na pierwszym planie nie zużywają czasu przed ekranem
- **Tryb nauki** (opcjonalny): Gdy czas się wyczerpie, aplikacje edukacyjne, strony edukacyjne i **narzędzia pomocnicze** (np.
  kalkulator) pozostają dostępne – również **pojedyncze strony lub filmy** (np. dokładnie jeden film na YouTube, reszta YouTube zablokowana).
  Wszystko inne jest zamykane, osadzone obce strony pozostają zablokowane, muzyka w tle przestaje grać.
- **Ćwiczenia za dodatkowy czas** (język polski i matematyka, szkoła podstawowa zgodnie ze standardami KMK): każde zadanie generowane od nowa, np.
  czytanie ze zrozumieniem z ciągle nowymi opowiadaniami; poziom trudności 1–10 stały lub automatyczny; X minut za rozwiązane ćwiczenie;
  opcjonalnie „najpierw ćwicz, potem czas przed ekranem”; statystyki pokazujące, które typy pytań sprawiają trudność
  Inne języki: zadania z czytania i matematyki są tłumaczone i sprawdzane przez darmową AI (lokalnie z Ollama lub DeepL Free)
  `python tools/exercises/build_bank.py --lang fr`; teksty interfejsu analogicznie za pomocą
  `python tools/i18n/ai_translate.py`; wszystko razem, działające całą dobę: `python tools/ai/run_all.py`
- Po upływie czasu opcjonalnie **ekran blokady** lub **natychmiastowe wylogowanie**, w obu przypadkach wcześniej wyłączany dźwięk; ostrzeżenie 5 i 1 minutę wcześniej
- Zablokowane programy, zablokowane strony internetowe (z szablonami), SafeSearch, ochrona nieletnich na YouTube, brak przeglądania prywatnego,
  blokada innych przeglądarek
- Statystyki: historia z ostatnich 14 dni, programy na każdy dzień, zdarzenia (blokada, wylogowanie, błędny kod …)
- Ostrzeżenia: konto dziecka z uprawnieniami administratora, urządzenie długo offline, zmieniony zegar systemowy, odinstalowanie
- **Alerty**: słowa kluczowe (samobójstwo, narkotyki, przemoc, treści seksualne, mobbing, grooming, ekstremizm, własne) w
  wyszukiwaniach, tytułach okien i czatach są rozpoznawane **lokalnie**. Zgłaszane jest tylko trafienie z krótkim fragmentem,
  **natychmiast jako powiadomienie push na telefon** przez self-hosted [ntfy](https://ntfy.sh). Przy słowach kluczowych dotyczących samobójstwa
  dziecko widzi propozycję pomocy.
- **Zrzut ekranu na żądanie**: zapisany zaszyfrowany, widoczny tylko dla własnej rodziny, usuwany po 7 dniach.
  Dziecko jest opcjonalnie informowane.
- **Rodzina**: rodzice zapraszają innych rodziców do swojej rodziny.
- **Kontrola bezpieczeństwa** komputera dziecka (przy konfiguracji i codziennie): standardowe konto, hasło administratora, UAC,
  ochrona antywirusowa, firewall, SmartScreen, konto gościa, automatyczne logowanie. Tam gdzie możliwe z automatyczną korektą.
- **Automatyczna aktualizacja** komputerów na żądanie. Aktualizacje pochodzą tylko przez własny serwer i są podpisane.
- **Lokalizacja** dla każdego urządzenia (wyłączona / na żądanie / co 15 minut) za pośrednictwem usługi lokalizacji Windows, z mapą
  (OpenStreetMap) i historią IP. Działa również na ekranie logowania, np. w przypadku kradzieży. Przechowywanie danych przez 30 dni.

- **39 języków**: wszystkie urzędowe języki UE, inne języki europejskie (m.in. norweski, islandzki, ukraiński,
  turecki, serbski) oraz chiński (uproszczony i tradycyjny/tajwański), japoński i koreański. Każdy
  rodzic wybiera swój język na stronie internetowej. Dla każdego dziecka można ustawić język na komputerze (ekran blokady,
  komunikaty). Słowa kluczowe alertów są dostępne w każdym języku, a propozycja pomocy podaje numery alarmowe danego kraju.

**Dla administratora serwera (Super-Admin)**
- Tworzenie rodzin, zapraszanie rodziców przez **link zaproszeniowy** (ważny 7 dni, jednorazowy). Nie ma otwartej rejestracji.
- Blokowanie kont, resetowanie dostępu (zapomniane hasło / zgubiony telefon), zarządzanie rodzinami
- Administrator **nie widzi** danych dzieci. Każda rodzina widzi tylko swoje własne dzieci i urządzenia.

**Na komputerze dziecka**
- Jeden jedyny program instalacyjny z wbudowanym środowiskiem uruchomieniowym .NET. Nie wymaga wcześniejszej instalacji (Windows 10/11, x64).
- Pobierz program ze strony internetowej, uruchom w koncie administratora i zaznacz konta dzieci. Gotowe.
- Ostrzeżenia 10 / 5 / 1 minutę przed upływem czasu, pozostały czas w zasobniku systemowym

## Struktura

```
 Eltern (Browser) ──HTTPS + Login + 2FA──▶  PaCo-Server (ASP.NET Core, SQLite, Docker)
                                              │  signiert Regeln (ECDSA P-256)
 Kinder-PC                                    │
 ┌──────────────────────────────┐   HTTPS     │
 │ PaCo-Dienst (LocalSystem)    │◀───────────▶┘  Geräte-Token, alle 15–30 s
 │  • Zeit zählen & durchsetzen │
 │  • Regeln signiert gecacht   │  → funktioniert offline weiter
 │  • Browser-/App-Sperren      │
 ├──────────────────────────────┤
 │ Sitzungs-Agent (SYSTEM, in   │  Sperrbildschirm auf eigenem Desktop,
 │ der Kinder-Sitzung)          │  Ton aus, Warnungen, Programm-Statistik
 └──────────────────────────────┘
```

| Katalog | Zawartość |
|---|---|
| `src/PaCo.Shared` | Wspólny rdzeń: reguły, logika czasu, podpisy, kody odblokowujące |
| `src/PaCo.Server` | Serwer webowy, interfejs dla rodziców, API urządzeń |
| `src/PaCo.Client` | Windows: instalator, usługa, agent sesji (jeden jedyny `PaCo.exe`) |
| `tests/PaCo.Tests` | Testy jednostkowe, API i end-to-end interfejsu webowego |
| `deploy/` | Dockerfile, docker-compose, przykładowa konfiguracja |
| `docs/` | Instrukcje i koncepcja bezpieczeństwa |

## Dokumentacja

- [Konfiguruj serwer](server-setup.md): Docker, certyfikat HTTPS, router, pierwszy administrator
- [Konfiguruj komputer dziecka](client-install.md): Instrukcja dla rodziców
- [Bezpieczeństwo](security.md): Ochrona przed manipulacją, ograniczenia, model zagrożeń
- [Eksploatacja](operations.md): Logi, rozwiązywanie problemów, kopie zapasowe, aktualizacje
- [Rozwój](development.md): Budowanie, testy, szczegóły architektury

## Szybki start (serwer)

**Bez wiedzy technicznej:** Rozpakuj `PaCo-Server-Einfach.zip` z najnowszego wydania i uruchom `setup.cmd` (Windows z
Docker Desktop) lub `setup.sh` (Linux) – gotowy obraz, DuckDNS, certyfikat oraz udostępnianie portów przez UPnP są
konfigurowane automatycznie ([Instrukcja](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Następnie otwórz `https://<deine-adresse>:8790`, zaloguj się za pomocą wyświetlanego tymczasowego hasła, ustaw własne hasło
i skonfiguruj aplikację uwierzytelniającą.

## Prywatność

- Wszystkie dane znajdują się na Twoim własnym serwerze (plik SQLite w folderze danych).
- Zapisywane są czasy korzystania z programów, zdarzenia i reguły, **brak** zrzutów ekranu oraz **brak**
  wprowadzanych klawiaturą danych.
- Repozytorium nie zawiera **żadnych** danych logowania, kluczy ani danych użytkownika. Hook pre-commit zapobiega temu
  (patrz [docs/development.md](development.md)).

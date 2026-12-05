<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Koncepcja bezpieczeństwa

PaCo zakłada istnienie dwóch przeciwników: **atakujących z Internetu** (serwer jest publicznie dostępny) oraz
**dziecka przy komputerze** (standardowe konto Windows, ciekawe technicznie, mające fizyczny dostęp do komputera).

## Serwer

| Środek | Implementacja |
|---|---|
| Transport | Tylko HTTPS (własny TLS Kestrel z certyfikatem Let's Encrypt, automatyczne ponowne ładowanie przy odnowieniu), HSTS |
| Logowanie | ASP.NET Core Identity, hashe haseł PBKDF2, hasło ≥ 12 znaków |
| 2FA | TOTP (RFC 6238, np. Google Authenticator), **obowiązkowe** dla wszystkich kont, 8 kodów awaryjnych |
| Brute-force | Blokada konta po 5 nieudanych próbach (15 min), limit żądań IP na stronach logowania i API urządzeń |
| Konta | Brak samodzielnej rejestracji. Konta tworzone są tylko przez CLI (super-admin) lub link zaproszeniowy (7 dni, jednorazowy). |
| Sesje | Ciasteczka `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; token anty-CSRF dla wszystkich formularzy; „wyloguj się wszędzie” |
| Izolacja najemców | Globalny filtr zapytań EF-Core na `FamilyId` dla **każdej** tabeli rodzinnej (domyślnie: nic nie jest widoczne), dodatkowo ochrona przed zapisem w `SaveChanges`, przetestowane |
| Ochrona przeglądarki | Ścisła polityka Content-Security-Policy (brak skryptów inline), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Urządzenia | Własny losowy token dla każdego urządzenia (256 bitów), przechowywany jest tylko hash SHA-256. Kod parowania jednorazowy, ważny 24 h. |
| Kontener | Działa jako użytkownik inny niż root, system plików tylko do odczytu, `no-new-privileges`, wszystkie uprawnienia (capabilities) usunięte |

## Alerty, zrzuty ekranu, powiadomienia push

| Temat | Implementacja |
|---|---|
| Ochrona danych | Słowa kluczowe są sprawdzane **na komputerze**. Na serwer trafiają tylko trafienia z fragmentem maks. 300 znaków, nigdy całe czaty. Nie ma keyloggera. |
| Zrzuty ekranu | Tylko na wyraźne polecenie rodziców. Są szyfrowane za pomocą ASP.NET Data Protection i przechowywane **poza** katalogiem `wwwroot`, a następnie usuwane po 7 dniach. Pobieranie odbywa się tylko przez zalogowaną stronę z filtrem rodziny: obcy lub odgadnięty identyfikator zwraca „nie znaleziono”. |
| ID | Losowe GUID (122 bity). Nawet znany identyfikator nie daje dostępu (filtr rodziny, przetestowane). |
| Przesyłanie | Urządzenia mogą przesyłać dane tylko do otwartych zapytań własnej rodziny dla własnego dziecka, tylko JPEG, maks. 6 MB. |
| Push | Własny serwer ntfy: anonimowo tylko odczyt, wysyłanie tylko z tokenem PaCo. Temat dla każdej rodziny jest tajny (128 bitów) i może być rotowany. Powiadomienia na iPhone przez ntfy.sh nie zawierają treści. |

## Komputer dziecka

| Atak dziecka | Środek zaradczy |
|---|---|
| Zakończenie programu (Menedżer zadań) | Usługa i agent sesji działają jako **SYSTEM**; standardowe konto nie może ich zakończyć. Po awarii usługa automatycznie restartuje się. |
| Zatrzymanie / odinstalowanie usługi | Wymaga uprawnień administratora. Przy odinstalowaniu rodzice są informowani. Jeśli komputer w ogóle nie zgłasza się (np. PaCo zostało wyłączone), rodzice otrzymują powiadomienie push po ustawionej liczbie dni (domyślnie 7, na urządzenie) oraz kolejne, gdy komputer znów będzie dostępny. Jeśli komputer znajduje się w sieci serwera, opcjonalny strażnik w sieci domowej wykrywa już po 15 minutach, że komputer jest włączony, ale PaCo milczy. |
| Edycja pliku reguł | Folder `C:\ProgramData\PaCo` jest dostępny do odczytu tylko dla SYSTEM/administratorów. Reguły są dodatkowo **podpisane przez serwer** (ECDSA P-256); zmodyfikowane lub obce reguły są odrzucane. |
| Kopiowanie danych urządzenia | `device.bin` jest zaszyfrowany z użyciem DPAPI i powiązany z tym komputerem. |
| Odłączenie internetu | Reguły obowiązują nadal **offline**. Czas jest liczony lokalnie i raportowany później. Offline nie ma **dodatkowego** czasu, chyba że rodzice użyją kodu odblokowującego. |
| Zmiana zegara / strefy czasowej | Standardowe konta nie mogą ustawiać zegara. Strefa czasowa jest ignorowana (obowiązuje strefa czasowa rodziny). Cofnięte zegary są raportowane; online używany jest czas serwera. |
| Fałszywy serwer (przekierowanie DNS/hosts, własny proxy, „serwer zastępczy” z dodatkowym czasem) | Połączenie wykorzystuje TLS ze standardową weryfikacją certyfikatów; adres serwera jest chroniony w `C:\ProgramData\PaCo`, a plik hosts można modyfikować tylko jako administrator. Dodatkowo: reguły, dodatkowy czas i aktualizacje są **podpisane kluczem serwera** zapisanym podczas parowania, a także **czas serwera** jest ważny tylko jeśli podpisany, powiązany z urządzeniem i jednorazowym numerem (nonce) danego żądania – fałszywy serwer nie może sfałszować reguł ani czasu, ani powtórzyć starych odpowiedzi. Niepodpisany czas jest odrzucany i raportowany rodzicom. |
| Zgadywanie kodu odblokowującego | 100.000 możliwości, po 5 błędnych próbach blokada wykładnicza do 60 min. Kody działają tylko dla jednego dziecka, na jeden dzień i jednorazowo. |
| Ominięcie ekranu blokady (Alt+Tab, klawisz Win, Menedżer zadań) | Ekran blokady działa na **własnym pulpicie Windows**. Programy dziecka są tam niedostępne, a strażnik natychmiast przywraca ekran blokady. |
| Sabotaż agenta sesji | Jeśli nie można wyświetlić ekranu blokady, dziecko zostaje **wylogowane** (fail closed). |
| Tryb awaryjny (np. Shift + Uruchom ponownie → Rozwiązywanie problemów → Ustawienia uruchamiania, działa bez hasła administratora) | Usługa jest zarejestrowana dla trybu awaryjnego (z siecią i bez sieci) i blokuje tak samo – przetestowano na maszynie wirtualnej. Rodzice są informowani, że komputer został uruchomiony w trybie awaryjnym. |
| Narzędzia systemowe (Edytor rejestru, Wiersz polecenia, PowerShell, hosty skryptów, winget) | Polityki użytkownika Windows na koncie dziecka (jak w Edytorze Zasad Grupy): `DisableRegistryTools`, `DisableCMD` (pliki wsadowe działają nadal), skrypty PowerShell wyłączone, Windows Script Host wyłączony, dodatkowo `DisallowRun` ze wszystkimi zablokowanymi programami – Windows odmawia uruchomienia z komunikatem. To, co mimo to się uruchomi, PaCo kończy. Każde narzędzie można indywidualnie blokować i odblokowywać na stronie internetowej; odpowiednia polityka jest stosowana automatycznie. Klucze są dla dziecka tylko do odczytu; PaCo usuwa dokładnie swoje wartości, gdy konto przestaje być kontem dziecka lub gdy PaCo zostaje odinstalowane. |
| Samodzielna instalacja aplikacji (Microsoft Store, winget) | Sklep i winget są domyślnie zablokowane (można wyłączyć na stronie internetowej dla każdego dziecka). Polityka Windows „Wyłącz sklep” działa tylko w wersjach Enterprise/Education, dlatego PaCo blokuje samą aplikację Sklep. |
| Zmiana nazwy zablokowanego programu | Dodatkowo sprawdzana jest oryginalna nazwa pliku z informacji o wersji pliku Exe. |
| Inna przeglądarka / tryb incognito | Polityki przeglądarek dla Edge, Chrome i Firefox (listy blokad, SafeSearch, brak InPrivate). Można blokować inne przeglądarki. Klucze rejestru są dla dziecka tylko do odczytu. |
| Wiele kont / zmiana użytkownika | Każda sesja jest monitorowana osobno. Nowe konta Windows pojawiają się na stronie internetowej. |

## Test bezpieczeństwa (listopad 2026)

Test penetracyjny serwera (strona internetowa, konta, separacja rodzin, interfejs urządzeń) oraz audyt zabezpieczeń klienta
Windows nie wykryły krytycznych luk; separacja rodzin, ochrona CSRF, ochrona XSS i nagłówki bezpieczeństwa
przeszły wszystkie testy. Naprawiono m.in.:

- Biblioteki natywne klienta są rozpakowywane w chronionym katalogu `C:\ProgramData\PaCo\bundle` zamiast w ogólnodostępnym
  `C:\Windows\Temp` (wcześniej możliwe było podstawienie DLL do procesu SYSTEM).
- Ekran blokady na pulpicie o losowej nazwie, dostępny tylko dla konta SYSTEM; usługa wymaga potwierdzenia,
  w przeciwnym razie dziecko zostaje wylogowane. Jeśli połączenie zostanie przerwane podczas blokady, również następuje wylogowanie.
- Katalog danych: jest tworzony przy pierwszej instalacji i czyszczony przy każdym uruchomieniu (obcy właściciele, własne
  uprawnienia, skróty). Aktualizacje: brak podążania za skrótami, ograniczony rozmiar, plik zablokowany do czasu startu.
- Podpisane dokumenty mają typ (reguły, aktualizacja, czas) i nie mogą być wymienne między sobą.
- Kody odblokowujące: klucz dla każdego dziecka zamiast dla całej rodziny; jeden komputer otrzymuje tylko klucze swoich dzieci.
- Serwer: szablony urządzeń są akceptowane tylko jako znane teksty ze zwykłymi symbolami zastępczymi (wcześniej mogły
  paraliżować strony), ograniczenia liczby i okresy przechowywania danych urządzeń, kody uwierzytelniające ważne tylko raz,
  sesje po stronie serwera (wylogowanie naprawdę je kończy), brak możliwości wnioskowania o istniejących kontach, powiadomienia push
  do rodziny, gdy administrator serwera zaprasza użytkownika lub tworzy link dostępowy, uwierzytelnianie urządzenia przed odczytem danych.
- Regularnie: analiza CodeQL i sprawdzanie podatnych pakietów (GitHub Actions, co tydzień), Dependabot.

Również wdrożone (listopad 2026):

- **Podpis wydania** za pomocą klucza offline (dostępnego tylko na komputerze programisty); serwer akceptuje wyłącznie podpisane wydania.
- **Zaszyfrowane sekrety**: klucze 2FA, kody awaryjne, klucze rodzinne i klucze podpisu są przechowywane wyłącznie
  w formie zaszyfrowanej; magazyn kluczy jest szyfrowany kluczem głównym z pliku `.env` (nie znajduje się w katalogu danych).
  Hasła są i tak przechowywane tylko jako nieodwracalny hash – nawet administrator serwera nie może ich odczytać.
- **Ponowne pytanie o hasło** przed generowaniem nowych kodów awaryjnych lub ponowną konfiguracją aplikacji uwierzytelniającej.
- Super-administrator może zresetować **tylko hasło**, **tylko 2FA** lub **oba elementy**. Link do zmiany hasła nigdy
  nie odblokowuje konta samodzielnie (2FA pozostaje wymagane); rodzina otrzymuje powiadomienie push w każdym przypadku.
- **Zaszyfrowana nocna kopia zapasowa** na drugi NAS (patrz docs/operations.md).

## Znane ograniczenia

- **Fizyczny dostęp z uprawnieniami administratora lub znajomością BIOS-u** (uruchamianie z USB, przestawienie zegara BIOS) może
  obejść każde rozwiązanie programowe. Dlatego zalecane jest ustawienie hasła do BIOS-u i tajnego hasła administratora.
- **Czas nauki** rozpoznaje aplikacje edukacyjne po nazwie programu i opisie programu, a strony edukacyjne po pasku adresu
  przeglądarki. Kto celowo zmieni opis gry, może ją przebrać za aplikację edukacyjną.
- **Tryb nauki**: PaCo zamyka tylko programy z oknem należące do konta dziecka, znane odtwarzacze muzyki i audiobooków
  w zasobniku systemowym oraz przy starcie wszystkie przeglądarki. Nieznany odtwarzacz działający w tle bez okna
  nie zostanie rozpoznany. Firefox przejmuje tryb „tylko strony edukacyjne” dopiero po ponownym uruchomieniu (które PaCo
  wymusza przy starcie trybu nauki). Pojedyncze strony są rozpoznawane przez PaCo na podstawie paska adresu; jeśli strona
  wewnętrznie przejdzie do innych treści (np. inny film na YouTube), karta zostanie zamknięta.
- **Wiele komputerów offline jednocześnie**: Każdy komputer zna aktywność pozostałych tylko do czasu ostatniego połączenia.
- **Filtry internetowe** działają w Edge, Chrome i Firefox. Aby uzyskać filtr sieciowy (dla wszystkich urządzeń, również telefonów),
  można dodatkowo uruchomić filtr DNS, taki jak AdGuard Home.
- **Celowo niezablokowane**, aby komputer pozostał użyteczny: Menedżer zadań, Ustawienia/Panel sterowania, okno Uruchom i programy
  w katalogu użytkownika (AppLocker/Ograniczenia oprogramowania blokowałyby gry takie jak Roblox, Minecraft czy Discord). Dziecko może
  za pomocą Menedżera zadań zamknąć tylko własne programy, nie PaCo.
- Instalator nie jest podpisany kodem, dlatego Windows SmartScreen wyświetla ostrzeżenie.

## Zgłaszanie luk bezpieczeństwa

Prosimy nie zgłaszać publicznie jako Issue, lecz bezpośrednio do administratora repozytorium.

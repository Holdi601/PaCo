<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# Serwer PaCo – prosta konfiguracja

Dla rodziców bez wiedzy technicznej: Serwer działa na komputerze PC lub małym domowym serwerze, który najlepiej jest zawsze włączony
(komputer z Windows, komputer z Linuxem, Raspberry Pi 4/5, NAS z Dockerem). Skrypt pyta o wszystkie potrzebne informacje. Adresę, certyfikat,
przekierowanie portów i powiadomienia push konfiguruje samodzielnie.

## Czego potrzebujesz

- **Docker**: na Windowsie [Docker Desktop](https://www.docker.com/products/docker-desktop/), na Linuksie Docker z Compose
- **Bezpłatne konto DuckDNS**: [duckdns.org](https://www.duckdns.org), rejestracja np. przez Google lub GitHub.
  Tam tworzysz nazwę, np. `familie-mueller-paco`, i kopiujesz **Token**.
  - **Masz już DuckDNS dla Home Assistant?** Wtedy użyj tego samego tokenu i po prostu dodaj *drugą* nazwę dla
    PaCo (do 5 nazw jest bezpłatnych). Home Assistant działa bez zmian.
- **Router z UPnP**, albo ręcznie udostępnij dwa porty (patrz niżej).

## Konfiguracja

1. Umieść ten folder w trwałym miejscu, np. `C:\PaCo-Server` lub `~/paco-server`.
2. Uruchom:
   - **Windows**: dwuklik na **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Wpisz nazwę DuckDNS, token i swój adres e-mail. Po 2–5 minutach skrypt wyświetli adres strony PaCo
   i Twoje tymczasowe hasło.
4. **Ważne:** Skopiuj zawartość pliku `.env` do menedżera haseł. Zawiera on klucz główny.

Następnie zaloguj się na stronie PaCo, dodaj dzieci i zainstaluj PaCo na ich komputerach.

## Router

Skrypt udostępnia porty **8790** (PaCo) i **8792** (Push) przez UPnP. Jeśli to nie zadziała:

- **FRITZ!Box**: *Sieć domowa → Sieć → Ustawienia sieci →* włącz „Przesyłaj informacje o statusie przez UPnP“,
  a w sekcji *Internet → Udostępnianie →* dla komputera serwera ustaw „Zezwalaj na samodzielne udostępnianie portów dla tego urządzenia“.
  Lub ręcznie dodaj tam dwa przekierowania portów (TCP 8790 i 8792) dla tego komputera.
- **Inne routery**: poszukaj w instrukcji obsługi fraz „UPnP“ lub „przekierowanie portów“.
- Jeśli skrypt zgłasza **„brak własnego publicznego IPv4“** (DS-Lite/CGNAT, np. przy niektórych łączach kablowych i światłowodowych),
  serwer nie będzie dostępny z zewnątrz. Poproś dostawcę o publiczny adres IPv4; często jest to bezpłatne.

## Warto wiedzieć

- **Aktualizacje**: uruchom ponownie `setup.cmd` lub `setup.sh`. Pobierany jest nowy obraz, ustawienia pozostają zachowane.
- **Komputer serwera powinien pozostać włączony.** Jeśli jest wyłączony, na komputerach dzieci obowiązują ostatnio znane reguły.
  Zmiany i powiadomienia dotrą dopiero wtedy, gdy serwer znowu działa. W planie zasilania Windows wyłącz stan hibernacji.
  Docker Desktop uruchamia się automatycznie po zalogowaniu do Windows.
- **Dane** znajdują się w wolumenach Dockera (`paco-server_paco-data` itp.), nie w tym folderze. Usuwaj tylko za pomocą `docker compose down -v`.
- **Problemy**: `docker compose logs duckdns` wyświetla adres i certyfikat, `docker compose logs paco` logi serwera.

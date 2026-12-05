<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Konfiguracja komputera dla dziecka (przewodnik dla rodziców)

Czas trwania: ok. 5 minut. Potrzebujesz komputera dziecka i **konta administratora** na tym komputerze.

## Sprawdź wcześniej

- **Dziecko ma własne konto Windows**, które **nie jest kontem administratora**. W programie instalacyjnym możesz zmienić
  konto dziecka typu Admin na standardowe, zaznaczając odpowiedni checkbox.
- Znasz hasło do **konta administratora** na komputerze (np. swojego konta). Dziecko nie może go znać.
- Zalecane: w ustawieniach Windows usuń ograniczenia Microsoft Family dla dziecka, aby oba systemy
  nie kolidowały ze sobą.

## Instalacja

1. Zaloguj się na komputerze dziecka przy użyciu **konta administratora**, a nie konta dziecka.
2. Otwórz stronę internetową PaCo → **Urządzenia** → **Pobierz instalator**.
   Plik zawiera już adres serwera i jednorazowy kod parowania (ważny przez 24 godziny).
3. Uruchom `PaCo-Setup.exe` i odpowiedz **Tak** na pytanie systemu Windows „Zezwolić na zmiany?”.
   Jeśli pojawi się komunikat „Ten komputer jest chroniony przez system Windows”: **Więcej informacji → Uruchom mimo to**.
4. Kliknij **Połącz**.
5. Dla każdego konta w systemie Windows wybierz, do którego dziecka należy, lub wybierz „żadne dziecko” dla dorosłych.
6. **Kontrola bezpieczeństwa**: PaCo sprawdza, czy konto dziecka jest kontem standardowym, czy konta administratorów mają hasło,
   czy działa ochrona antywirusowa, zapora i SmartScreen itp. Zaznaczając opcję „Automatycznie stosuj zalecane poprawki”,
   PaCo naprawia to, co potrafi samo naprawić. **Czerwone punkty bez automatycznej naprawy musisz obsłużyć samodzielnie**,
   przede wszystkim ustaw hasło dla każdego konta administratora.
7. **Zainstaluj**. Gotowe.

Następnie na stronie skonfiguruj aplikację ntfy w sekcji **Powiadomienia na telefon**, aby alerty natychmiast trafiały na Twój telefon.

Zasady obowiązują natychmiast dla wszystkich zalogowanych dzieci, a przy następnym logowaniu również dla pozostałych.

## Co widzi dziecko

- Ikona tarczy w zasobniku systemowym w prawym dolnym rogu. Najechanie myszką wyświetla pozostały czas.
- Powiadomienia na 10, 5 i 1 minutę przed upływem czasu.
- Po upływie czasu, w zależności od ustawień:
  - **Ekran blokady**: Dźwięk zostaje wyłączony, a na ekranie pojawia się czarny obraz. Kontynuacja jest możliwa tylko po wprowadzeniu kodu odblokowującego przez rodziców lub przyznaniu dodatkowego czasu za pośrednictwem strony internetowej. Dziecko może się tam również wylogować.
  - **Wylogowanie**: Dźwięk zostaje wyłączony, a dziecko zostaje wylogowane. Jeśli zaloguje się ponownie, ma 60 sekund na wprowadzenie kodu odblokowującego.

## Kod odblokowujący

Na stronie internetowej dla dziecka: **Kod odblokowania → Wybierz czas trwania → Wygeneruj**. 10-cyfrowy kod podajesz dziecku,
np. przez telefon. Jest ważny tylko dzisiaj, tylko dla tego dziecka i tylko raz, a działa **również bez internetu** na
komputerze. Po 5 błędnych próbach wprowadzania kodu wejście jest blokowane na kilka minut.

## Aktualizacja / usuwanie

- **Aktualizuj**: Uruchom nowy instalator na koncie administratora i wybierz **Aktualizuj**. Wszystkie
  ustawienia zostaną zachowane.
- **Usuń**: Najpierw na stronie internetowej wybierz **Urządzenia → Usuń urządzenie**. Następnie na komputerze, na koncie administratora, w sekcji
  *Ustawienia → Aplikacje → PaCo Kontrola rodzicielska → Odinstaluj* usuń aplikację.

## Wskazówki dotyczące zwiększenia bezpieczeństwa

- Ustaw **hasło BIOS/UEFI** i wyłącz bootowanie z USB. W przeciwnym razie technicznie obeznane dziecko może
  zmienić czas w BIOS-ie lub uruchomić inny system.
- Żadne dziecko nie zna hasła do konta administratora.
- Na stronie internetowej w sekcji **Reguły → Internet** włącz opcję „Blokuj inne przeglądarki”.

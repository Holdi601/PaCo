<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Eksploatacja, rozwiązywanie problemów, kopia zapasowa

## Logi

**Serwer**

```bash
docker logs --tail 200 -f paco
```

Logowane są logowania (także nieudane, z adresem IP), blokady kont, zaproszenia, powiązania i błędy.
Logi rotują się automatycznie (5 × 10 MB).

**Komputer dziecka**

`C:\ProgramData\PaCo\paco.log` (odczytywalny tylko jako administrator, rotacja przy 2 MB). Zawiera m.in.:

- Uruchomienie usługi i wersja, wykryte sesje dzieci, uruchomienie agenta i połączenie
- Każde zablokowanie, odblokowanie, wylogowanie i ostrzeżenie wraz z przyczyną
- Błędy synchronizacji (serwer niedostępny …)
- Przejęte lub odrzucone reguły

Ważne zdarzenia (zablokowanie, wylogowanie, błędny kod, zmiana zegara, błąd agenta) są dodatkowo raportowane do serwera.
Pojawiają się na stronie w sekcji **Statystyki** dziecka oraz jako ostrzeżenie w **Przeglądzie**.

**Na stronie:**

- **Urządzenia → 📋 Dziennik** (rodzice): wszystkie zdarzenia z komputera, filtrowalne pod kątem *możliwych prób obejścia*
  (zmiana zegara, błędny kod, uruchomienie zablokowanego programu, tryb awaryjny, korzystanie bez internetu,
  zamknięcie programu sesji …) oraz *błędów technicznych*. Opcja **„Pobierz log diagnostyczny”** powoduje przesłanie ostatnich
  wpisów z pliku `paco.log` (zapisane zaszyfrowane, zachowywanych jest ostatnich 3).
- **Administracja → 🩺 Stan urządzeń** (super-admin): wersja, ostatni kontakt i błędy techniczne wszystkich urządzeń, bez
  danych dzieci.

Błędy klienta są automatycznie raportowane do serwera, maksymalnie 20 na godzinę i urządzenie.

Status usługi na komputerze (PowerShell jako administrator):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Częste problemy

| Problem | Przyczyna / Rozwiązanie |
|---|---|
| Urządzenie „offline” na stronie | Komputer wyłączony lub brak internetu. Sprawdź w logu komunikat „Sync failed”. Reguły nadal obowiązują. |
| „+15 min” nie działa | Komputer jest offline. Zamiast tego podaj dziecku **kod odblokowujący**. |
| Dziecko nie jest monitorowane | Strona → Urządzenia: Czy konto Windows jest przypisane do dziecka? |
| Ostrzeżenie „uprawnienia administratora” | Przekształć konto dziecka na standardowe (Ustawienia → Konta → Rodzina i inni użytkownicy). |
| Kod powiązania nieprawidłowy | Jest ważny 24 h i może być użyty tylko raz. Pobierz nowy instalator ze strony. |
| Ostrzeżenie SmartScreen podczas instalacji | Program nie jest podpisany: *Więcej informacji → Uruchom mimo to*. |

## Aktualizacje klienta

1. **Opublikuj nową wersję** (deweloper): Zwiększ `<Version>` w `Directory.Build.props`, zatwierdź zmiany,
   ustaw tag i wypchnij (`git tag v1.2.0 && git push --tags`). GitHub Actions testuje, buduje `PaCo-Setup.exe` i
   umieszcza go wraz z sumą kontrolną SHA-256 jako wydanie.
   Następnie na komputerze dewelopera **podpisz**: `dotnet run tools/release/sign.cs -- release 1.2.0`. Klucz prywatny
   znajduje się tylko tam (zaszyfrowany dla użytkownika Windows); serwer akceptuje wyłącznie podpisane wydania –
   samo przejęte konto GitHub nie może dostarczyć oprogramowania na komputery dzieci.
2. **Pobierz na serwerze** (super-admin): *Administracja → Sprawdź aktualizacje na GitHub*. Serwer pobiera
   wydanie, weryfikuje sumę kontrolną i udostępnia wersję od tej chwili, również dla nowych instalacji.
3. **Rozpowszechnij**: *Administracja → Zaktualizuj wszystkie urządzenia* lub pojedynczo przez rodziców w sekcji
   *Urządzenia → Zainstaluj aktualizację*.

Bezpieczeństwo: Komputery dzieci pobierają aktualizacje **tylko z twojego serwera**. Każda aktualizacja zawiera manifest
(wersja, SHA-256, rozmiar), który serwer podpisuje swoim kluczem sygnatury. Komputer weryfikuje sygnaturę i sumę kontrolną,
zastępuje program atomowo i restartuje usługę. Jeśli nowa wersja nie uruchomi się, automatycznie przywracana jest
poprzednia.

## Kopia zapasowa

`deploy/backup/backup.sh` co noc tworzy zaszyfrowaną kopię **całej instalacji** na udziale SMB
(np. drugie NAS): katalog PaCo z `deploy/.env` (wszystkie dane logowania i klucz główny),
katalog danych (baza danych – spójna kopia w trakcie działania, keyring, zaszyfrowany klucz sygnatury,
zrzuty ekranu) oraz dane ntfy.

- Szyfrowanie: AES-256 (GPG, symetryczne) z użyciem **klucza kopii zapasowej** `~/.paco-backup-key`. Ten klucz
  **nigdy** nie jest kopiowany na udział. **Przechowuj go w menedżerze haseł** – bez niego nie da się przywrócić kopii
  zapasowej. Nawet otwarty udział dla gości odczyta tylko nieczytelne dane.
- Ustawienia w `~/.paco-backup.conf`, np. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- Transfer SMB odbywa się w małym obrazie Docker (`deploy/backup/Dockerfile`), na hoście nic nie jest instalowane.
- Harmonogram przez `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Przywracanie

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

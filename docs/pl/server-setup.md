<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Konfiguracja serwera

Serwer PaCo działa jako kontener Docker na domowym serwerze/NAS z systemem Linux. Sam obsługuje HTTPS, więc
reverse proxy nie jest potrzebny.

> **Łatwiej:** Dla Windows (Docker Desktop) i Linux istnieje gotowy obraz oraz skrypt instalacyjny, który
> automatycznie konfiguruje adres DuckDNS, certyfikat Let's Encrypt, przekierowanie portów UPnP, powiadomienia push i pierwsze logowanie:
> [deploy/easy](easy-setup.md) (jako `PaCo-Server-Einfach.zip` przy każdym wydaniu). Niniejsza instrukcja opisuje
> ręczną metodę, np. z własnym certyfikatem.

## Wymagania wstępne

- Serwer Linux z Docker i Docker Compose
- Adres, pod którym serwer jest dostępny z Internetu, np. DynDNS jak DuckDNS
- Ważny certyfikat TLS dla tego adresu jako pliki PEM (łańcuch certyfikatów i klucz prywatny), np. od
  Let's Encrypt przez `acme.sh` z wyzwaniem DNS
- Wolny port TCP przekierowany w routerze na serwer (domyślnie: `8790`)

> Certyfikat dotyczy **nazwy**, a nie portu. Jeśli masz już certyfikat dla swojej domeny, np. dla
> innej usługi, PaCo może korzystać z tych samych plików **tylko do odczytu**.

## 1. Pobierz kod i skonfiguruj

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Zmienna | Znaczenie |
|---|---|
| `PACO_PUBLIC_URL` | Adres, pod którym komputery dzieci łączą się z serwerem, np. `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Port na hoście (przekierowanie portów routera na ten port) |
| `PACO_TLS_DIR` | Folder z plikami PEM (montowany tylko do odczytu) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Nazwy plików łańcucha certyfikatów i klucza w tym folderze |
| `PACO_DATA_DIR` | Folder danych (baza danych, klucze podpisu). **Zrób kopię zapasową!** |
| `PACO_UID` / `PACO_GID` | Użytkownik, do którego należy folder danych i który może odczytywać pliki TLS (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Klucz główny** (`openssl rand -base64 32`). Szyfruje wszystkie zapisane sekrety (2FA, kody awaryjne, klucze rodzinne, klucze podpisu). Celowo **nie** znajduje się w folderze danych – sama kopia folderu danych jest przez to bezwartościowa. Przechowuj go dodatkowo w menedżerze haseł. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Uruchomienie

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

Pierwsze kompilowanie trwa kilka minut. Buduje serwer **oraz** instalator dla Windows.

Przy pierwszym uruchomieniu serwer generuje **klucz podpisu** `policy-signing-key.pem` w folderze danych. Wszystkie komputery dzieci
ufają dokładnie temu kluczowi. Jeśli zostanie utracony, wszystkie urządzenia trzeba będzie sparować ponownie, dlatego należy go
umieścić w kopii zapasowej (zobacz [Eksploatacja](operations.md)).

## Powiadomienia push (ntfy)

Stack Compose uruchamia dodatkowo własny serwer [ntfy](https://ntfy.sh) (kontener `paco-ntfy`). Jednorazowo:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Anonimowi użytkownicy mogą tylko **czytać**, a wiadomości są wysyłane wyłącznie za pomocą tokena PaCo. Każda rodzina otrzymuje tajny, losowy
temat. Rodzice konfigurują aplikację przez **powiadomienia na telefonie** na stronie internetowej (instrukcja z kodem QR).

## Opcjonalnie: Strażnik w domowej sieci

Jeśli komputery dziecięce (przynajmniej czasami) znajdują się w **tej samej sieci co serwer**, mały dodatkowy kontener
(`paco-lan-watch`) może zgłaszać, gdy komputer jest tam włączony, ale PaCo milczy na jego temat – np. ponieważ został wyłączony
lub uruchomiono inny system operacyjny. Rodzice otrzymają wtedy po 15 minutach powiadomienie push
(można wyłączyć dla każdego urządzenia). Dla komputerów w innych sieciach strażnik nie jest przydatny – w takim przypadku służy ostrzeżenie wysyłane
po kilku dniach bez kontaktu.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Jak to działa: Strażnik co minutę za pomocą ARP sprawdza, które adresy sprzętowe (MAC) odpowiadają w sieci – na ARP
odpowiada każde włączone urządzenie, nawet za zaporą Windows. Dlatego działa on w sieci hosta z jedynym uprawnieniem `NET_RAW`
i wysyła do PaCo wyłącznie listę adresów (z tokenem). PaCo porównuje je z adresami zgłaszanymi przez własne komputery
i nie zapisuje żadnych danych dotyczących innych urządzeń. Przed przejściem w stan uśpienia komputer krótko się wylogowuje,
aby karta sieciowa, która nadal odpowiada podczas snu, nie wywoływała fałszywego alarmu. Czas oczekiwania można zmienić
za pomocą `PaCo__LanSilentMinutes`.

## 3. Router

Przekieruj porty TCP `PACO_PORT` (strona internetowa, domyślnie 8790) i `PACO_NTFY_PORT` (push, domyślnie 8792) na serwer. Przetestuj z zewnątrz, np. z telefonu bez Wi-Fi:
`https://<adresse>:8790` powinien wyświetlać stronę logowania ze skutecznym symbolem kłódki.

## 4. Tworzenie superadministratora

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Wynik zawiera **tymczasowe hasło**. Przy pierwszym logowaniu musisz:

1. ustaw własne hasło (minimum 12 znaków) oraz
2. skonfiguruj aplikację uwierzytelniającą (Google Authenticator, Microsoft Authenticator, Aegis …) i zapisz kody awaryjne.

Utracono dostęp? `admin-reset` resetuje hasło i 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Zapraszanie rodziców

**Verwaltung → Eltern einladen**: Name, E-Mail und Familie (neu oder bestehend) eintragen und den erzeugten Link
z. B. per Messenger schicken. Der Link ist 7 Tage gültig und funktioniert nur einmal. Damit legen die Eltern ihr Passwort
fest und richten 2FA ein.

## Aktualizacje

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Zmiany w bazie danych są automatycznie stosowane przy uruchomieniu. Komputery dzieci aktualizujesz, uruchamiając nowy
program instalacyjny na komputerze i wybierając **Aktualizuj** (zobacz [Komputer dziecka](client-install.md)).

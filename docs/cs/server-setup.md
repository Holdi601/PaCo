<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Nastavení serveru

Server PaCo běží jako Docker kontejner na domácím serveru/NAS s Linuxem. Komunikuje přímo přes HTTPS, reverzní proxy není potřeba.

> **Jednodušší cesta:** Pro Windows (Docker Desktop) a Linux existuje hotový obraz a instalační skript, který automaticky nastaví adresu DuckDNS, certifikát Let's Encrypt, povolení portu UPnP, push oznámení a první přístup:
> [deploy/easy](easy-setup.md) (jako `PaCo-Server-Einfach.zip` v každém vydání). Návod zde popisuje ruční postup, např. s vlastním certifikátem.

## Předpoklady

- Linuxový server s Dockerem a Docker Compose
- Adresa, pod kterou je server dostupný z internetu, např. DynDNS jako DuckDNS
- Platný TLS certifikát pro tuto adresu ve formátu PEM (řetězec certifikátů a soukromý klíč), např. od Let's Encrypt pomocí `acme.sh` s DNS výzvou
- Volný TCP port, přesměrovaný v routeru na server (výchozí: `8790`)

> Certifikát platí pro **název**, ne pro port. Pokud už máš certifikát pro svou doménu, např. pro jinou službu, může PaCo používat stejné soubory **jen pro čtení**.

## 1. Získání kódu a konfigurace

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Proměnná | Význam |
|---|---|
| `PACO_PUBLIC_URL` | Adresa, pod kterou se dětské PC připojí k serveru, např. `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Port na hostiteli (přesměrování routeru na tento port) |
| `PACO_TLS_DIR` | Složka s PEM soubory (připojena jen pro čtení) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Názvy souborů řetězce certifikátů a klíče v této složce |
| `PACO_DATA_DIR` | Datová složka (databáze, podpisový klíč). **Zálohovat!** |
| `PACO_UID` / `PACO_GID` | Uživatel, který vlastní datovou složku a má oprávnění číst TLS soubory (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Hlavní klíč** (`openssl rand -base64 32`). Šifruje všechna uložená tajemství (2FA, záchranné kódy, rodinný klíč, podpisový klíč). Úmyslně se nenachází v datové složce – kopie datové složky samotné je tak bezcenná. Uchovávej ho navíc ve správci hesel. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Spuštění

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

Při prvním spuštění trvá build několik minut. Sestaví server **a** instalační program pro Windows.

Při prvním startu vytvoří server v datové složce **podpisový klíč** `policy-signing-key.pem`. Všechny dětské PC důvěřují právě tomuto klíči. Pokud se ztratí, musí se všechna zařízení znovu spárovat, proto patří do zálohy (viz [Provoz](operations.md)).

## Push oznámení (ntfy)

Stack Compose navíc spustí vlastní server [ntfy](https://ntfy.sh) (kontejner `paco-ntfy`). Jednorázově:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Anonymní uživatelé mohou pouze **číst**, odesílání je možné pouze s tokenem PaCo. Každá rodina získá tajné, náhodné téma. Rodiče nastaví aplikaci přes **Oznámení na telefonu** na webu (návod s QR kódem).

## Volitelné: Sledování v domácí síti

Pokud se dětská PC (alespoň občas) nacházejí ve **stejné síti jako server**, může malý doplňkový kontejner (`paco-lan-watch`) hlásit, když je tam PC zapnuté, ale PaCo o něm mlčí – např. protože bylo vypnuto nebo byl spuštěn jiný operační systém. Rodiče pak po 15 minutách obdrží push zprávu (pro každé zařízení lze vypnout). Pro PC v jiných sítích sledování nepomáhá – pro to slouží upozornění po několika dnech bez kontaktu.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Jak to funguje: Sledovací nástroj se každou minutu dotazuje přes ARP, které hardwarové adresy (MAC) v síti odpovídají – na ARP odpovídá každé zapnuté zařízení, i za firewall Windows. Běží proto v hostitelské síti s jediným oprávněním `NET_RAW` a posílá PaCo pouze seznam adres (s tokenem). PaCo je porovnává s adresami, které hlásí vlastní PC, a o jiných zařízeních nic neukládá. Před přechodem do režimu spánku se PC krátce odhlásí, aby síťová karta, která i ve spánku odpovídá, nespustila falešný poplach. Pomocí `PaCo__LanSilentMinutes` lze změnit dobu čekání.

## 3. Router

Přesměruj TCP porty `PACO_PORT` (web, výchozí 8790) a `PACO_NTFY_PORT` (push, výchozí 8792) na server. Test zvenčí, např. z mobilu bez Wi-Fi:
`https://<adresa>:8790` musí zobrazit přihlašovací stránku s platným symboem zámku.

## 4. Vytvoření super-admina

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Výstup obsahuje **dočasné heslo**. Při prvním přihlášení musíš:

1. nastavit vlastní heslo (minimálně 12 znaků) a
2. nastavit aplikaci pro ověřování (Google Authenticator, Microsoft Authenticator, Aegis …) a zapsat si záchranné kódy.

Ztratil jsi přístup? `admin-reset` resetuje heslo a 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Pozvání rodičů

**Správa → Pozvat rodiče**: zadej jméno, e-mail a rodinu (nová nebo stávající) a vygenerovaný odkaz pošli např. přes messenger. Odkaz je platný 7 dní a funguje pouze jednou. Rodiče si tak nastaví heslo a zapnou 2FA.

## Aktualizace

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Změny v databázi se při startu provedou automaticky. Dětská PC aktualizuješ spuštěním nového instalačního programu na PC a volbou **Aktualizovat** (viz [Dětské PC](client-install.md)).

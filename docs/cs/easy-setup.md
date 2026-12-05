<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – jednoduché nastavení

Pro rodiče bez technických znalostí: Server běží na PC nebo malém domácím serveru, který je ideálně stále zapnutý
(Windows PC, Linux počítač, Raspberry Pi 4/5, NAS s Dockerem). Skript se zeptá na vše potřebné. Adresu, certifikát,
povolení portů a push zprávy nastaví sám.

## Co potřebuješ

- **Docker**: pod Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), pod Linuxem Docker s Compose
- **Bezplatný účet DuckDNS**: [duckdns.org](https://www.duckdns.org), přihlášení např. přes Google nebo GitHub.
  Tam vytvoříš název, např. `familie-mueller-paco`, a zkopíruješ si **Token**.
  - **Už používáš DuckDNS pro Home Assistant?** Pak použij stejný Token a jednoduše vytvoř *druhý* název pro
    PaCo (až 5 názvů je zdarma). Home Assistant běží beze změny dál.
- **Router s UPnP**, nebo ručně povol dva porty (viz níže).

## Nastavení

1. Tuto složku trvale ulož na nějaké místo, např. `C:\PaCo-Server` nebo `~/paco-server`.
2. Spusť:
   - **Windows**: Dvojím kliknutím na **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Zadej název DuckDNS, Token a svou e-mailovou adresu. Po 2–5 minutách skript zobrazí adresu stránky PaCo
   a tvé dočasné heslo.
4. **Důležité:** Obsah souboru `.env` zkopíruj do svého správce hesel. Obsahuje hlavní klíč.

Poté se přihlásíš na stránce PaCo, vytvoříš profily dětí a nainstaluješ PaCo na jejich PC.

## Router

Skript povolí porty **8790** (PaCo) a **8792** (Push) přes UPnP. Pokud to nefunguje:

- **FRITZ!Box**: *Domácí síť → Síť → Nastavení sítě →* zapni „Přenášet stavové informace o UPnP“,
  a v sekci *Internet → Povolení →* u PC se serverem nastav „Povolit samostatné povolení portů pro toto zařízení“.
  Nebo tam ručně vytvoř dvě povolení portů (TCP 8790 a 8792) pro tento PC.
- **Jiné routery**: Hledej v manuálu „UPnP“ nebo „přesměrování portů“.
- Pokud skript hlásí **„žádná vlastní veřejná IPv4“** (DS-Lite/CGNAT, např. u některých kabelových a optických přípojek),
  nelze se k serveru připojit zvenčí. Požádej poskytovatele o veřejnou IPv4 adresu; často je to zdarma.

## Dobré vědět

- **Aktualizace**: Spusť znovu `setup.cmd` resp. `setup.sh`. Stáhne se nový obraz, nastavení zůstane zachováno.
- **PC se serverem by měl být zapnutý.** Pokud je vypnutý, na PC dětí platí naposledy známá pravidla.
  Změny a hlášení dorazí až poté, co znovu běží. Pod Windows ve schématu správy energie vypni režim spánku.
  Docker Desktop se po přihlášení do Windows spustí sám.
- **Data** jsou uložena v Docker volumech (`paco-server_paco-data` atd.), ne v této složce. Mazat pouze pomocí `docker compose down -v`.
- **Problémy**: `docker compose logs duckdns` zobrazí adresu a certifikát, `docker compose logs paco` zobrazí server.

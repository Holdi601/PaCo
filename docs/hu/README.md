<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Gyermekvédelem Windowsra, saját üzemeltetésű

**➡ Projekt weboldal képekkel és beállítási útmutatóval: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

A PaCo korlátozza a gyerekek **képernyőidejét** Windows PC-ken, szűri a **weboldalakat és programokat**, és a szülőknek
**élőben** mutatja, ki éppen meddig van a gépen. A szerver a saját otthoni szervereden fut (Docker). Nincs felhő és
nincs előfizetés, a gyerekek adatai nem hagyják el a saját hálózatodat.

> Készült a Microsoft Family Safety helyettesítéseként, amely nálunk néhány hét után újra és újra abbahagyta az
> időkorlátok betartatását.

## Funkciók

**Szülőknek (webes felület, mobilon is)**
- Áttekintés gyerekenként: ma használt idő, maradék idő, *épp a gépen van*, aktuális program, eszközönkénti állapot (online/offline)
- Egy kattintás **+15 / +30 / +60 percre** vagy „ma korlátlan”. Ha a PC online, ez néhány másodperc alatt érvényesül.
- **Azonnali letiltás** (egyesével vagy az összes gyereknek)
- **Feloldó kódok** (pl. „30 perc”). Ezek akkor is működnek, ha a gyerekgép **offline**, és csak erre a gyerekre,
  csak ma és csak egyszer érvényesek.
- Heti ütemterv: percek naponta és engedélyezett időszak (pl. 14:00–19:00), másolással másik napokra
- Több PC: napi idő az összes PC-re együtt vagy PC-nként; egyes PC-k (pl. iskolai laptop) időkorlát nélkül
- **Időkorlátok alkalmazásokhoz, weboldalakhoz és kategóriákhoz** (pl. „Játékok 60 perc”, „Videók 30 perc”) – csak az
  előtérben lévő dolgokat számolja; utána a programokat bezárja, a weboldalakat éjfélig letiltja
- **Tanulási idő**: Tanulóalkalmazások és tanulási weboldalak előtérben nem fogyasztanak PC-időt
- **Tanulási mód** (opcionális): Ha elfogyott az idő, a tanulóalkalmazások, tanulási weboldalak és **eszközök** (pl.
  számológép) használhatók maradnak – akár **egyes oldalak vagy videók** (pl. pontosan egy YouTube-videó, máskülönben nincs YouTube).
  Minden más bezárul, a beágyazott idegen oldalak letiltva maradnak, a háttérzene leáll.
- **Gyakorlatok extra időért** (magyar és matematika, általános iskola KMK-szabványok szerint): minden feladat újragenerálódik, pl.
  szövegértés mindig új történetekkel; nehézség 1–10 fix vagy automatikus; X perc megoldott gyakorlatonként;
  opcionális „előbb gyakorolj, aztán PC-idő”; statisztika, milyen kérdésfajták nehezek
  Más nyelvek: Olvasási és matekfeladatokat ingyenes AI-val (helyileg Ollamával vagy DeepL Free-vel) fordítja le és ellenőrzi – `python tools/exercises/build_bank.py --lang fr`; a felület szövegei ugyanígy
  `python tools/i18n/ai_translate.py` paranccsal; mindez együtt éjjel-nappal: `python tools/ai/run_all.py`
- Időleteltekor választhatóan **zárolt képernyő** vagy **azonnali kijelentkezés**, előtte a hang kikapcsolva; figyelmeztetés 5 és 1 perccel korábban
- Letiltott programok, letiltott weboldalak (sablonokkal), SafeSearch, YouTube ifjúságvédelem, nincs privát böngészés,
  más böngészők letiltása
- Statisztika: 14 napos előzmények, programok naponta, események (letiltva, kijelentkezve, hibás kód …)
- Figyelmeztetések: Gyerekkontó rendszergazdai jogosultsággal, eszköz hosszú ideig offline, óra átállítva, eltávolítás
- **Riasztások**: Kulcsszavak (önkínzás, drogok, erőszak, szexuális tartalmak, zaklatás, grooming, extrémizmus, egyéni) a
  keresésekben, ablaktitulusokban és chatben **helyileg** felismerve. Csak a találat jelentkezik rövid részlettel,
  **azonnali push értesítésként telefonra** saját üzemeltetésű [ntfy](https://ntfy.sh) segítségével. Önkínzás kulcsszavaknál a
  gyerek segítségi ajánlatot lát.
- **Képernyőkép gombnyomásra**: titkosítva tárolva, csak a saját család számára látható, 7 nap után törölve.
  A gyereket opcionálisan értesíti.
- **Család**: A szülők további szülőket hívnak meg a családjukba.
- **Biztonsági ellenőrzés** a gyerekgépen (beállításkor és naponta): Alapértelmezett fiók, rendszergazdai jelszó, UAC,
  vírusvédelem, tűzfal, SmartScreen, vendégfiók, automatikus bejelentkezés. Ahol lehetséges, automatikus javítással.
- **Automatikus frissítés** a PC-kre gombnyomásra. A frissítések csak a saját szerveren keresztül és csak aláírva érkeznek.
- **Helymeghatározás** eszközönként (ki / kérésre / 15 percenként) a Windows helymeghatározó szolgáltatáson keresztül, térképpel
  (OpenStreetMap) és IP-előzményekkel. Működik a bejelentkezési képernyőn is, pl. lopás esetén. Tárolás 30 napig.

- **39 nyelv**: minden EU hivatalos nyelv, további európai nyelvek (többek között norvég, izlandi, ukrán,
  török, szerb) valamint kínai (egyszerűsített és hagyományos/tajvani), japán és koreai. Minden
  szülő kiválasztja a nyelvét a weboldalon. Gyerekenként beállítható a nyelv a PC-n (zárolt képernyő,
  üzenetek). A riasztási kulcsszavak minden nyelven elérhetők, és a segítségi ajánlat megadja az ország segélyhívó számait.

**Szerverüzemeltetőnek (szuper-admin)**
- Családok létrehozása, szülők meghívása **meghívó linkkel** (7 napig érvényes, egyszeri). Nincs nyitott regisztráció.
- Fiókok letiltása, hozzáférés visszaállítása (elfelejtett jelszó / elveszett telefon), családok kezelése
- Az admin **nem látja** a gyerekek adatait. Minden család csak a saját gyerekeit és eszközeit látja.

**A gyerekgépen**
- Egyetlen telepítőprogram beépített .NET futtatókörnyezettel. Nem igényel előtelepítést (Windows 10/11, x64).
- Töltsd le a programot a weboldalról, indítsd el a rendszergazdai fiókban és jelöld be a gyerekkontókat. Kész.
- Figyelmeztetések 10 / 5 / 1 perccel az idő letelte előtt, maradék idő az értesítési tálcán

## Felépítés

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

| Mappa | Tartalom |
|---|---|
| `src/PaCo.Shared` | Közös mag: szabályok, időlogika, aláírások, feloldó kódok |
| `src/PaCo.Server` | Webkiszolgáló, szülői felület, eszköz-API |
| `src/PaCo.Client` | Windows: Telepítő, szolgáltatás, munkamenet-ügynök (egyetlen `PaCo.exe`) |
| `tests/PaCo.Tests` | Egység-, API- és végponttól-végpontig tesztjei a webes felületnek |
| `deploy/` | Dockerfile, docker-compose, példa konfiguráció |
| `docs/` | Útmutatók és biztonsági koncepció |

## Dokumentáció

- [Szerver beállítása](server-setup.md): Docker, HTTPS-tanúsítvány, router, első rendszergazda
- [Gyerekszámítógép beállítása](client-install.md): Útmutató szülőknek
- [Biztonság](security.md): Védelem manipuláció ellen, határok, fenyegetési modell
- [Üzemeltetés](operations.md): Naplók, hibakeresés, biztonsági mentés, frissítések
- [Fejlesztés](development.md): Fordítás, tesztek, architektúra részletei

## Gyorsindítás (szerver)

**Technikai ismeretek nélkül:** Bontsd ki a `PaCo-Server-Einfach.zip` fájlt a legfrissebb kiadásból, és indítsd el a `setup.cmd` (Windows Docker Desktoppal) vagy a `setup.sh` (Linux) parancsot – kész image, DuckDNS, tanúsítvány és UPnP alapú porttovábbítás automatikusan beállítva ([Útmutató](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Ezután nyisd meg a `https://<deine-adresse>:8790` címet, jelentkezz be a megjelenített ideiglenes jelszóval, állíts be egy saját jelszót, és konfiguráld az hitelesítő alkalmazást.

## Adatvédelem

- Minden adat a saját szervereden tárolódik (SQLite-fájl az adatkönyvtárban).
- A mentett adatok: programonkénti használati idők, események és szabályok, **nincsenek** képernyőképek és **nincsenek**
  billentyűbevitel.
- A repó **nem** tartalmaz belépési adatokat, kulcsokat vagy felhasználói adatokat. Egy pre-commit hook ezt megakadályozza
  (lásd [docs/development.md](development.md)).

<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Zaštita djece za Windows, samostalno hostano

**➡ Web stranica projekta sa slikama i uputama za postavljanje: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo ograničava **vrijeme pred ekranom** djece na Windows računalima, filtrira **web stranice i programe** te roditeljima prikazuje
**uživo**, tko je trenutno koliko dugo za PC-em. Server radi na vlastitom kućnom serveru (Docker). Ne postoji cloud niti
pretplata, a podaci o djeci ne napuštaju vašu mrežu.

> Nastao kao zamjena za Microsoft Family Safety, koji je kod nas nakon nekoliko tjedana prestajao provoditi
> vremenska ograničenja.

## Značajke

**Za roditelje (web sučelje, dostupno i na mobitelu)**
- Pregled po djetetu: iskorišteno danas, preostalo vrijeme, *trenutno je za PC-em*, trenutni program, status po uređaju (online/offline)
- Jedan klik za **+15 / +30 / +60 minuta** ili „danas neograničeno“. Ako je PC online, promjena se primjenjuje nakon nekoliko sekundi.
- **Blokiraj sada** (pojedinačno ili sve djecu)
- **Kodovi za otključavanje** (npr. „30 minuta“). Funkcioniraju i kada je dječji PC **offline**, a vrijede samo
  za to dijete, samo danas i samo jednom.
- Tjedni raspored: minute po danu i dopušteno razdoblje (npr. 14:00–19:00), uz mogućnost kopiranja na druge dane
- Više PC-a: dnevno vrijeme za sve PC-e zajedno ili po PC-u; pojedini PC-i (npr. školski laptop) bez vremenskog ograničenja
- **Vremenska ograničenja za aplikacije, web stranice i kategorije** (npr. „Igre 60 min“, „Videozapisi 30 min“) – broji se samo ono što je
  u prvom planu; nakon toga programi se zatvaraju, a web stranice blokiraju do ponoći
- **Vrijeme učenja**: aplikacije za učenje i web stranice za učenje u prvom planu ne troše PC vrijeme
- **Način učenja** (opcionalno): Kada je vrijeme potrošeno, aplikacije za učenje, web stranice za učenje i **pomoćna sredstva** (npr.
  kalkulator) ostaju dostupni – također i **pojedine stranice ili videozapisi** (npr. točno jedan YouTube video, inače bez YouTubea).
  Sve ostalo se zatvara, ugrađene strane stranice ostaju blokirane, glazba u pozadini prestaje.
- **Vježbe za dodatno vrijeme** (hrvatski i matematika, osnovna škola prema KMK standardima): svaki zadatak generira se iznova, npr.
  razumijevanje čitanja s uvijek novim pričama; težina 1–10 fiksna ili automatska; X minuta po riješenom vježbanju;
  opcionalno „prvo vježbaj, pa PC vrijeme“; statistika koje vrste pitanja su teške
  Drugi jezici: zadaci za čitanje i matematiku prevode se i provjeravaju besplatnom AI (lokalno s Ollama ili DeepL Free)
  `python tools/exercises/build_bank.py --lang fr`; tekstovi sučelja isto tako s
  `python tools/i18n/ai_translate.py`; sve zajedno non-stop: `python tools/ai/run_all.py`
- Po isteku vremena izborom **zaslon za blokiranje** ili **trenutna odjava**, u oba slučaja prethodno se isključuje zvuk; upozorenje 5 i 1 minutu ranije
- Blokirani programi, blokirane web stranice (s predlošcima), SafeSearch, zaštita mladih na YouTubeu, bez privatnog pregledavanja,
  blokiranje drugih preglednika
- Statistika: pregled kroz 14 dana, programi po danu, događaji (blokirano, odjavljeno, krivi kod …)
- Upozorenja: dječji račun s administratorskim pravima, uređaj dugo offline, promijenjen sat, deinstalacija
- **Alarmi**: ključne riječi (samoubojstvo, droge, nasilje, seksualni sadržaji, vršnjačko nasilje, grooming, ekstremizam, vlastite) u
  pretragama, naslovima prozora i chatovima se prepoznaju **lokalno**. Prijavljuje se samo pogodak s kratkim isječkom,
  **odmah kao push na mobitel** putem samostalno hostanog [ntfy](https://ntfy.sh). Kod ključnih riječi za samoubojstvo dijete
  vidi ponudu pomoći.
- **Slika zaslona na pritisak gumba**: enkriptirano spremljena, vidljiva samo vlastitoj obitelji, briše se nakon 7 dana.
  Dijete je opcionalno obaviješteno.
- **Obitelj**: roditelji pozivaju dodatne roditelje u svoju obitelj.
- **Sigurnosna provjera** dječjeg PC-a (pri postavljanju i dnevno): standardni račun, administratorska lozinka, UAC,
  antivirus, firewall, SmartScreen, gostujući račun, automatska prijava. Gdje je moguće, uz automatsku korekciju.
- **Automatsko ažuriranje** PC-a na pritisak gumba. Ažuriranja dolaze samo preko vlastitog servera i samo potpisana.
- **Lokacija** po uređaju (na zahtjev / svakih 15 minuta) putem Windows usluge lociranja, s kartom
  (OpenStreetMap) i povijesti IP adresa. Radi i na zaslonu za prijavu, npr. u slučaju krađe. Spremanje 30 dana.

- **39 jezika**: svi službeni jezici EU-a, dodatni europski jezici (između ostalog norveški, islandski, ukrajinski,
  turski, srpski) te kineski (pojednostavljeni i tradicionalni/tajvanski), japanski i korejski. Svaki
  roditelj bira svoj jezik na web stranici. Jezik se po djetetu može postaviti na PC-u (zaslon za blokiranje,
  obavijesti). Ključne riječi alarma dostupne su na svakom jeziku, a ponuda pomoći navodi brojeve hitnih poziva zemlje.

**Za administratora servera (Super-Admin)**
- Kreiranje obitelji, pozivanje roditelja putem **linka za pozivnicu** (valjan 7 dana, jednokratno). Ne postoji otvorena registracija.
- Blokiranje računa, resetiranje pristupa (zaboravljena lozinka / izgubljeni mobitel), upravljanje obiteljima
- Admin **ne vidi** podatke o djeci. Svaka obitelj vidi samo svoju vlastitu djecu i uređaje.

**Na dječjem PC-u**
- Jedan instalacijski program s ugrađenim .NET runtimeom. Ne zahtijeva prethodnu instalaciju (Windows 10/11, x64).
- Preuzmite program s web stranice, pokrenite ga u administratorskom računu i označite dječje račune. Gotovo.
- Upozorenja 10 / 5 / 1 minutu prije isteka, preostalo vrijeme u info traci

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

| Mapa | Sadržaj |
|---|---|
| `src/PaCo.Shared` | Zajednička jezgra: pravila, vremenska logika, potpisi, kodovi za otključavanje |
| `src/PaCo.Server` | Web server, roditeljsko sučelje, API za uređaje |
| `src/PaCo.Client` | Windows: instalater, usluga, agent sesije (jedini `PaCo.exe`) |
| `tests/PaCo.Tests` | Unit-, API- i end-to-end testovi web sučelja |
| `deploy/` | Dockerfile, docker-compose, primjer konfiguracije |
| `docs/` | Upute i sigurnosni koncept |

## Dokumentacija

- [Postavljanje poslužitelja](server-setup.md): Docker, HTTPS certifikat, router, prvi administrator
- [Postavljanje dječjeg računala](client-install.md): Upute za roditelje
- [Sigurnost](security.md): Zaštita od manipulacije, granice, model prijetnji
- [Rad](operations.md): Zapisi, otklanjanje grešaka, sigurnosna kopija, ažuriranja
- [Razvoj](development.md): Izgradnja, testovi, detalji arhitekture

## Brzi početak (poslužitelj)

**Bez tehničkog znanja:** Raspakiraj `PaCo-Server-Einfach.zip` iz najnovijeg izdanja i pokreni `setup.cmd` (Windows s
Docker Desktopom) odnosno `setup.sh` (Linux) – gotova slika, DuckDNS, certifikat i prosljeđivanje porta putem UPnP-a
automatski se postavljaju ([upute](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Zatim otvori `https://<tvoja-adresa>:8790`, prijavi se s prikazanom privremenom lozinkom, postavi vlastitu lozinku
i postavi aplikaciju za provjeru autentičnosti.

## Zaštita podataka

- Svi podaci nalaze se na vlastitom poslužitelju (SQLite datoteka u mapi s podacima).
- Spremaju se vremena korištenja po programu, događaji i pravila, **bez** snimki zaslona i **bez**
  unosa tipkovnice.
- Repozitorij ne sadrži **nikakve** pristupne podatke, ključeve ili korisničke podatke. Pre-commit kuka to sprječava
  (pogledaj [docs/development.md](development.md)).

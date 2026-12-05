<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Zaštita djece za Windows, samohostovano

**➡ Web stranica projekta sa slikama i uputstvom za podešavanje: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo ograničava **vrijeme pred ekranom** djece na Windows računarima, filtrira **web stranice i programe** i roditeljima
prikazuje **uživo**, ko je trenutno koliko dugo za računarom. Server radi na vašem kućnom serveru (Docker). Ne postoji cloud
ni pretplata, a podaci o djeci ne napuštaju vašu lokalnu mrežu.

> Nastalo kao zamjena za Microsoft Family Safety, koji je kod nas nakon nekoliko sedmica prestajao da primjenjuje vremenska ograničenja.

## Funkcionalnosti

**Za roditelje (web interfejs, dostupan i na mobitelu)**
- Pregled po djetetu: iskorišteno danas, preostalo vrijeme, *trenutno je za računarom*, trenutni program, status po uređaju (online/offline)
- Jedan klik za **+15 / +30 / +60 minuta** ili „danas neograničeno“. Ako je računar online, promjena se primjenjuje nakon nekoliko sekundi.
- **Blokiraj sada** (pojedinačno ili sve djecu)
- **Kodovi za otključavanje** (npr. „30 minuta“). Rade i kada je dječji računar **offline**, važe samo
  za to dijete, samo danas i samo jednom.
- Sedmični raspored: minute po danu i dozvoljeni vremenski period (npr. 14:00–19:00), sa kopiranjem na druge dane
- Više računara: dnevno vrijeme za sve računare zajedno ili po računaru; pojedinačni računari (npr. školski laptop) bez vremenskog ograničenja
- **Vremenska ograničenja za aplikacije, web stranice i kategorije** (npr. „Igre 60 min“, „Video zapisi 30 min“) – broji se samo ono što je
  u prvom planu; nakon toga se programi zatvaraju a web stranice blokiraju do ponoći
- **Vrijeme učenja**: aplikacije i web stranice za učenje u prvom planu ne troše vrijeme na računaru
- **Način učenja** (opcionalno): Kada je vrijeme potrošeno, aplikacije i web stranice za učenje te **pomoćna sredstva** (npr.
  kalkulator) ostaju dostupni – uključujući **pojedinačne stranice ili video zapise** (npr. tačno jedan YouTube video, inače bez YouTubea).
  Sve ostalo se zatvara, ugrađene strane stranice ostaju blokirane, muzika u pozadini prestaje.
- **Vježbe za dodatno vrijeme** (jezik i matematika, osnovna škola prema KMK standardima): svaki zadatak se generira iznova, npr.
  razumijevanje čitanja sa uvijek novim pričama; težina 1–10 fiksna ili automatska; X minuta po riješenom vježbanju;
  opcionalno „prvo vježbaj, pa vrijeme za računar“; statistika koje vrste pitanja predstavljaju teškoću
  Drugi jezici: zadaci iz čitanja i matematike se prevode i provjeravaju pomoću besplatne AI (lokalno sa Ollama ili DeepL Free)
  `python tools/exercises/build_bank.py --lang fr`; tekstovi interfejsa isto tako sa
  `python tools/i18n/ai_translate.py`; sve zajedno non-stop: `python tools/ai/run_all.py`
- Po isteku vremena opcionalno **ekran za blokiranje** ili **trenutno odjavljivanje**, u oba slučaja zvuk se isključuje unaprijed; upozorenje 5 i 1 minutu ranije
- Blokirani programi, blokirane web stranice (sa šablonama), SafeSearch, zaštita mladih na YouTubeu, bez privatnog pregledanja,
  blokiranje drugih preglednika
- Statistika: pregled za 14 dana, programi po danu, događaji (blokirano, odjavljeno, pogrešan kod …)
- Upozorenja: dječji nalog sa administratorskim pravima, uređaj dugo offline, promijenjen sat, deinstalacija
- **Uzbune**: ključne riječi (samoubistvo, droge, nasilje, seksualni sadržaji, vršnjačko nasilje, grooming, ekstremizam, vlastite) u
  pretragama, naslovima prozora i chatovima se prepoznaju **lokalno**. Prijavljuje se samo pogodak sa kratkim isječkom,
  **odmah kao push notifikacija na mobitel** preko samohostovanog [ntfy](https://ntfy.sh). Kod ključnih riječi za samoubistvo dijete
  vidi ponudu pomoći.
- **Snimak ekrana na pritisak dugmeta**: enkriptirano spremljen, vidljiv samo vašoj porodici, brisan nakon 7 dana.
  Dijete se opcionalno obavještava.
- **Porodica**: roditelji pozivaju druge roditelje u svoju porodicu.
- **Sigurnosna provjera** dječjeg računara (pri podešavanju i svakodnevno): standardni nalog, lozinka administratora, UAC,
  antivirus, firewall, SmartScreen, gostujući nalog, automatska prijava. Gdje je moguće sa automatskom korekcijom.
- **Automatsko ažuriranje** računara na pritisak dugmeta. Ažuriranja dolaze samo preko vašeg servera i samo potpisana.
- **Lokacija** po uređaju (na zahtjev / svakih 15 minuta) putem Windows usluge za lociranje, sa kartom
  (OpenStreetMap) i historijom IP adresa. Radi i na ekranu za prijavu, npr. u slučaju krađe. Spremanje podataka 30 dana.

- **39 jezika**: svi službeni jezici EU, dodatni evropski jezici (između ostalog norveški, islandski, ukrajinski,
  turski, srpski) te kineski (pojednostavljeni i tradicionalni/tajvanski), japanski i korejski. Svaki
  roditelj bira svoj jezik na web stranici. Jezik se po djetetu može podesiti na računaru (ekran za blokiranje,
  obavijesti). Ključne riječi za uzbune postoje na svakom jeziku, a ponuda pomoći navodi brojeve hitnih poziva te zemlje.

**Za administratora servera (Super-Admin)**
- Kreiranje porodica, pozivanje roditelja putem **linka za pozivnicu** (važi 7 dana, jednokratno). Ne postoji otvorena registracija.
- Blokiranje naloga, resetovanje pristupa (zaboravljena lozinka / izgubljen mobitel), upravljanje porodicama
- Admin **ne vidi** podatke o djeci. Svaka porodica vidi samo svoju vlastitu djecu i uređaje.

**Na dječjem računaru**
- Jedan instalacijski program sa ugrađenim .NET runtime okruženjem. Nije potrebna prethodna instalacija (Windows 10/11, x64).
- Preuzmite program sa web stranice, pokrenite ga pod administratorskim nalogom i označite dječje naloge. Gotovo.
- Upozorenja 10 / 5 / 1 minutu prije isteka, preostalo vrijeme u sistemskoj traci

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

| Folder | Sadržaj |
|---|---|
| `src/PaCo.Shared` | Zajednička jezgra: pravila, vremenska logika, potpisi, kodovi za otključavanje |
| `src/PaCo.Server` | Web server, roditeljski interfejs, API za uređaje |
| `src/PaCo.Client` | Windows: instalater, servis, agent sesije (jedini `PaCo.exe`) |
| `tests/PaCo.Tests` | Unit, API i end-to-end testovi web interfejsa |
| `deploy/` | Dockerfile, docker-compose, primjer konfiguracije |
| `docs/` | Uputstva i koncept sigurnosti |

## Dokumentacija

- [Postavljanje servera](server-setup.md): Docker, HTTPS certifikat, ruter, prvi administrator
- [Postavljanje dječjeg računala](client-install.md): Uputstvo za roditelje
- [Sigurnost](security.md): Zaštita od manipulacije, granice, model prijetnji
- [Rad](operations.md): Logovi, otklanjanje grešaka, sigurnosne kopije, ažuriranja
- [Razvoj](development.md): Build, testovi, detalji arhitekture

## Brzi početak (Server)

**Bez tehničkog znanja:** Raspakuj `PaCo-Server-Einfach.zip` iz najnovijeg izdanja i pokreni `setup.cmd` (Windows s
Docker Desktop) odnosno `setup.sh` (Linux) – gotova slika, DuckDNS, certifikat i otvaranje portova putem UPnP-a se
automatski postavljaju ([Uputstvo](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Zatim otvori `https://<deine-adresse>:8790`, prijavi se s prikazanom privremenom lozinkom, postavi vlastitu lozinku
i postavi aplikaciju za autentifikaciju.

## Zaštita podataka

- Svi podaci su pohranjeni na vlastitom serveru (SQLite datoteka u direktoriju podataka).
- Pohranjuju se vremena korištenja po programu, događaji i pravila, **ne** snimke ekrana i **ne**
  unosi s tipkovnice.
- Repozitorij ne sadrži **nikakve** pristupne podatke, ključeve ili korisničke podatke. Pre-commit hook to sprječava
  (pogledaj [docs/development.md](development.md)).

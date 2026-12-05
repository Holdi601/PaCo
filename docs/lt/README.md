<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Vaikų apsauga „Windows“ sistemoms, savarankiškai talpinama

**➡ Projekto svetainė su nuotraukomis ir diegimo vadovu: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo riboja vaikų **ekrano laiką** „Windows“ kompiuteriuose, filtruoja **tinklalapius ir programas** bei rodo tėvams
**gyvai**, kas šiuo metu kiek laiko praleido prie kompiuterio. Serveris veikia jūsų namų serveryje (Docker). Nėra debesijos
ir prenumeratos, o vaikų duomenys nepalieka jūsų tinklo.

> Sukurta kaip alternatyva „Microsoft Family Safety“, kuri pas mus po kelių savaičių nuolat nustodavo taikyti
> laiko apribojimus.

## Funkcijos

**Tėvams (tinklo sąsaja, taip pat telefone)**
- Apžvalga kiekvienam vaikui: šiandien sunaudota, likęs laikas, *ar šiuo metu prie kompiuterio*, dabartinė programa, įrenginio būsena (prisijungęs/neprisijungęs)
- Patarimas **+15 / +30 / +60 minučių** arba „šiandien neribotai“. Jei kompiuteris prisijungęs, tai įsigalioja po kelių sekundžių.
- **Dabar užblokuoti** (vieną ar visus vaikus)
- **Aktyvinimo kodai** (pvz., „30 minučių“). Jie veikia net tada, kai vaikų kompiuteris yra **neprisijungęs**, ir galioja tik
  tam vaikui, tik šiandien ir tik vieną kartą.
- Savaitės planas: minutės per dieną ir leidžiamas laikotarpis (pvz., 14:00–19:00), su kopijavimu į kitas dienas
- Keli kompiuteriai: dienos laikas visiems kompiuteriams kartu arba kiekvienam atskirai; atskiri kompiuteriai (pvz., mokyklinis nešiojamasis) be laiko apribojimo
- **Laiko apribojimai programoms, tinklalapiams ir kategorijoms** (pvz., „Žaidimai 60 min“, „Vaizdo įrašai 30 min“) – skaičiuojama tik tai, kas yra
  priekiniame plane; po to programos uždaromos, o tinklalapiai iki vidurnakčio blokuojami
- **Mokymosi laikas**: mokymosi programos ir mokymosi tinklalapiai priekiniame plane neeikvoja kompiuterio laiko
- **Mokymosi režimas** (pasirinktinai): kai laikas išnaudotas, lieka naudojami mokymosi programos, mokymosi tinklalapiai ir **pagalbinės priemonės** (pvz.,
  skaičiuotuvas) – taip pat **atskiri puslapiai arba vaizdo įrašai** (pvz., tik vienas „YouTube“ vaizdo įrašas, kitų „YouTube“ nėra).
  Viskas kita uždaroma, įterpti svetimi tinklalapiai lieka blokuojami, muzika fone sustoja.
- **Užduotys papildomam laikui** (vokiečių kalba ir matematika, pradinė mokykla pagal KMK standartus): kiekviena užduotis generuojama iš naujo, pvz.,
  skaitymo supratimas su vis naujomis istorijomis; sudėtingumas 1–10 fiksuotas arba automatinis; X minučių už kiekvieną atliktą užduotį;
  pasirinktinai „pirmiausia mokytis, tada kompiuterio laikas“; statistika, kokio tipo klausimai kelia sunkumų
  Kitos kalbos: skaitymo ir matematikos užduotys verčiamos ir tikrinamos naudojant nemokamą DI (vietai su „Ollama“ arba „DeepL Free“)
  `python tools/exercises/build_bank.py --lang fr`; sąsajos tekstai taip pat su
  `python tools/i18n/ai_translate.py`; viskas kartu paros metu: `python tools/ai/run_all.py`
- Pasibaigus laikui pasirinktinai **blokuotasis ekranas** arba **iškart atsijungti**, kiekvienu atveju prieš tai išjungiamas garsas; perspėjimas likus 5 ir 1 minutei
- Blokuotos programos, blokuojami tinklalapiai (su šablonais), „SafeSearch“, „YouTube“ jaunimo apsauga, jokių privačių naršymų,
  kitų naršyklių blokavimas
- Statistika: 14 dienų istorija, programos per dieną, įvykiai (blokuota, atsijungta, neteisingas kodas …)
- Įspėjimai: vaiko paskyra su administratoriaus teisėmis, įrenginys ilgai neprisijungęs, laikrodis nustatytas klaidingai, išdiegimas
- **Aliarmai**: raktiniai žodžiai (savižudybė, narkotikai, smurtas, seksualinis turinys, patyčios, viliojimas, ekstremizmas, savarankiški) paieškoje,
  langų pavadinimuose ir pokalbiuose atpažįstami **vietai**. Pranešama tik apie sutapimą su trumpu ištrauku,
  **iškart kaip pranešimas telefone** naudojant savarankiškai talpinamą [ntfy](https://ntfy.sh). Esant savižudybės raktiniams žodžiams vaikas
  mato pagalbos pasiūlymą.
- **Ekrano nuotrauka vienu mygtuko paspaudimu**: šifruotai saugoma, matoma tik jūsų šeimai, ištrinama po 7 dienų.
  Vaikas pasirinktinai informuojamas.
- **Šeima**: tėvai pakviečia kitus globėjus į savo šeimą.
- **Saugumo patikra** vaikų kompiuteryje (diegiant ir kasdien): standartinė paskyra, administratoriaus slaptažodis, UAC,
  antivirusinė programa, ugniasienė, „SmartScreen“, svečio paskyra, automatinis prisijungimas. Kur įmanoma – su automatiniu taisymu.
- **Automatinis atnaujinimas** kompiuteriams vienu mygtuko paspaudimu. Atnaujinimai gaunami tik per jūsų serverį ir tik pasirašyti.
- **Vieta** kiekvienam įrenginiui (iš / pagal užklausą / kas 15 minučių) naudojant „Windows“ vietos nustatymo tarnybą, su žemėlapiu
  („OpenStreetMap“) ir IP istorija. Veikia ir prisijungimo ekrane, pvz., vagystės atveju. Duomenys saugomi 30 dienų.

- **39 kalbos**: visos ES oficialiosios kalbos, kitos Europos kalbos (tarp jų norvegų, islandų, ukrainiečių,
  turkų, serbų) bei kinų (supaprastinta ir tradicinė/Tajvanio), japonų ir korėjiečių. Kiekvienas globėjas
  pasirenka savo kalbą svetainėje. Kiekvienam vaikui galima nustatyti kalbą kompiuteryje (blokuotasis ekranas,
  pranešimai). Aliarmų raktiniai žodžiai yra kiekviena kalba, o pagalbos pasiūlyme nurodomos šalies pagalbos telefonų numeriai.

**Serverio administratoriui (superadministratorius)**
- Kurti šeimas, kviečiant tėvus per **kvietimo nuorodą** (galioja 7 dienas, vienkartinė). Nėra atviros registracijos.
- Blokuoti paskyras, atstatyti prieigą (pamirštas slaptažodis / prarastas telefonas), valdyti šeimas
- Administratorius **nemato** jokių vaikų duomenų. Kiekviena šeima mato tik savo vaikus ir įrenginius.

**Vaikų kompiuteryje**
- Vienintelė diegimo programa su integruota .NET vykdymo aplinka. Nereikia jokio išankstinio diegimo („Windows“ 10/11, x64).
- Atsisiųsti programą iš svetainės, paleisti administratoriaus paskyroje ir pažymėti vaikų paskyras. Viskas.
- Perspėjimai likus 10 / 5 / 1 minutei iki pabaigos, likęs laikas informacijos srityje

## Struktūra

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

| Aplankas | Turinys |
|---|---|
| `src/PaCo.Shared` | Bendras branduolys: taisyklės, laiko logika, parašai, aktyvinimo kodai |
| `src/PaCo.Server` | Žiniatinklio serveris, tėvų sąsaja, įrenginių API |
| `src/PaCo.Client` | „Windows“: diegiklis, tarnyba, sesijos agentas (vienintelė `PaCo.exe`) |
| `tests/PaCo.Tests` | Vienetiniai, API ir galų-galui žiniatinklio sąsajos testai |
| `deploy/` | Dockerfile, docker-compose, pavyzdinė konfigūracija |
| `docs/` | Vadovai ir saugumo koncepcija |

## Dokumentacija

- [Serverio konfigūravimas](server-setup.md): Docker, HTTPS sertifikatas, maršrutizatorius, pirmasis administratorius
- [Vaiko kompiuterio konfigūravimas](client-install.md): Vadovas tėvams
- [Saugumas](security.md): Apsauga nuo manipuliacijos, ribos, grėsmių modelis
- [Eksploatavimas](operations.md): Žurnalai, klaidų šalinimas, atsarginės kopijos, atnaujinimai
- [Kūrimas](development.md): Kompiliavimas, testai, architektūros detalės

## Greita pradžia (serveris)

**Be techninių žinių:** išpakuokite `PaCo-Server-Einfach.zip` iš naujausios versijos ir paleiskite `setup.cmd` (Windows su
Docker Desktop) arba `setup.sh` (Linux) – paruoštas atvaizdas, DuckDNS, sertifikatas ir prievado perdavimas per UPnP bus
automatiškai sukonfigūruoti ([vadovas](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Tada atidarykite `https://<jūsų-adresas>:8790`, prisijunkite naudodami rodomą laikiną slaptažodį, nustatykite savo
slaptažodį ir sukonfigūruokite autentifikatoriaus programėlę.

## Duomenų privatumas

- Visi duomenys saugomi jūsų pačių serveryje (SQLite failas duomenų kataloge).
- Saugoma naudojimo laikas pagal programą, įvykiai ir taisyklės, **jokių** ekrano nuotraukų ir **jokių** klaviatūros
  įvesties.
- Repozitorijoje yra **jokių** prisijungimo duomenų, raktų ar vartotojų duomenų. Pre-commit kabliukas tai užkerta kelią
  (žr. [docs/development.md](development.md)).

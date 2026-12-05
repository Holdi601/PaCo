<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Vaiko kompiuterio konfigūravimas (instrukcija tėvams)

Trukmė: apie 5 minutes. Tau reikia vaiko kompiuterio ir **administratoriaus paskyros** tame kompiuteryje.

## Prieš pradedant patikrinkite

- **Vaikas turi savo Windows paskyrą**, kuri **nėra administratoriaus**. Diegimo programoje galite žymimu laukeliu paversti administratoriaus vaiko paskyrą į standartinę paskyrą.
- Žinote bet kurios **administratoriaus paskyros** kompiuteryje slaptažodį (pvz., savo paties paskyros). Vaikas jo neturi žinoti.
- Rekomenduojama: Windows nustatymuose išjunkite Microsoft Family apribojimus vaikui, kad abi sistemos neprieštaraus viena kitai.

## Diegimas

1. Prisijunkite prie vaiko kompiuterio naudodami **administratoriaus paskyrą**, o ne vaiko paskyrą.
2. Atidarykite PaCo svetainę → **Įrenginiai** → **Atsisiųsti diegimo programą**.
   Failas jau turi serverio adresą ir vienkartinį susiejimo kodą (galioja 24 valandas).
3. Paleiskite `PaCo-Setup.exe` ir į Windows klausimą „Leisti pakeitimus?“ atsakykite **Taip**.
   Jei pasirodo pranešimas „Kompiuteris buvo apsaugotas Windows“: **Daugiau informacijos → Vykdyti vis tiek**.
4. Spustelėkite **Prisijungti**.
5. Kiekvienai Windows paskyrai pasirinkite, kuriam vaikui ji priklauso, arba „jokio vaiko“ suaugusiems.
6. **Saugumo patikra**: PaCo tikrina, ar vaiko paskyra yra standartinė, ar administratorių paskyros turi slaptažodžius,
   ar veikia antivirusinė programa, ugniasienė ir SmartScreen ir t.t. Žymint varnelę ties „Automatiškai taikyti rekomenduojamus pataisymus“, PaCo išsprendžia tai, ką gali išspręsti pats. **Raudonus taškus be automatinio sprendimo prašome sutvarkyti patys**, ypač nustatyti slaptažodį kiekvienai administratoriaus paskyrai.
7. **Įdiegti**. Baigta.

Po to svetainėje skiltyje **Pranešimai telefone** sukonfigūruokite ntfy programėlę, kad įspėjimai iškart atvyktų į telefoną.

Taisyklės iškart galioja visiems prisijungusiems vaikams ir nuo kito prisijungimo – visiems kitiems.

## Ką mato vaikas

- Skydo piktograma informacijos srityje apačioje dešinėje. Užvedus pele, ji parodo likusį laiką.
- Pranešimai likus 10, 5 ir 1 minutei iki laiko pabaigos.
- Pasibaigus laikui, priklausomai nuo nustatymo:
  - **Užrakto ekranas**: Garsas išjungiamas ir atsiranda juodas ekranas. Tęsti galima tik su tėvų atblokavimo kodu arba papildomu laiku per svetainę. Vaikas ten gali atsijungti.
  - **Atsijungimas**: Garsas išjungiamas ir vaikas atsijungia. Jei jis vėl prisijungs, turės 60 sekundžių įvesti atblokavimo kodą.

## Atblokavimo kodas

Svetainėje prie vaiko: **Atblokavimo kodas → Pasirinkite trukmę → Sugeneruoti**. 10 skaitmenų kodą pasakykite vaikui,
 pvz., telefonu. Kodas galioja tik šiandien, tik šiam vaikui ir tik vieną kartą, bei veikia **net be interneto** kompiuteryje.
 Po 5 klaidingų bandymų įvedimas laikinai užblokuojamas kelioms minutėms.

## Atnaujinimas / Šalinimas

- **Atnaujinti**: Paleiskite naują diegimo programą administratoriaus paskyroje ir pasirinkite **Atnaujinti**. Visi nustatymai išsaugomi.
- **Šalinti**: Pirmiausia svetainėje pasirinkite **Įrenginiai → Šalinti įrenginį**. Tada kompiuteryje, administratoriaus paskyroje, per
  *Nustatymai → Programos → PaCo vaiko apsauga → Išdiegti*.

## Patarimai didesnei saugumui

- Nustatykite **BIOS/UEFI slaptažodį** ir išjunkite paleidimą iš USB. Priešingu atveju technologiškai įgudęs vaikas gali pakeisti laiką BIOS'e arba paleisti kitą sistemą.
- Joks vaikas nežino administratoriaus paskyros slaptažodžio.
- Svetainėje skiltyje **Taisyklės → Internetas** įjunkite parinktį „Blokuoti kitas naršykles“.

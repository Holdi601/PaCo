<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Podešavanje dječijeg računara (uputstvo za roditelje)

Trajanje: oko 5 minuta. Treba ti dječije računalo i **administratorski nalog** na tom računalu.

## Provjeri prije

- **Dijete ima vlastiti Windows nalog** koji **nije administrator**. U instalacijskom programu možeš pretvoriti
  administratorski dječji nalog u standardni nalog pomoću kvačice.
- Znaš lozinku **administratorskog naloga** na PC-u (npr. svog vlastitog naloga). Dijete je ne smije znati.
- Preporučeno: U Windows postavkama ukloni Microsoft Family ograničenja za dijete, kako se
  oba sustava ne bi međusobno ometala.

## Instalacija

1. Prijavite se na dječje računalo s **Administratorovim računom**, a ne s računom djeteta.
2. Otvorite PaCo web stranicu → **Uređaji** → **Preuzmi instalacijski program**.
   Datoteka već sadrži adresu poslužitelja i jednokratni kod za povezivanje (valjan 24 sata).
3. Pokrenite `PaCo-Setup.exe` i odgovorite **Da** na Windows pitanje „Dozvoliti promjene?“.
   Ako se pojavi poruka „Windows je zaštitio ovo računalo“: **Više informacija → Ipak pokreni**.
4. Kliknite **Poveži**.
5. Za svaki Windows račun odaberite kojem djetetu pripada, ili „nijedno dijete“ za odrasle.
6. **Sigurnosna provjera**: PaCo provjerava je li dječji račun standardni račun, imaju li administratorski računi lozinku,
jesu li antivirus, vatrozid i SmartScreen aktivni itd. Uz kvačicu na „Automatski primijeni preporučene ispravke“
   PaCo rješava ono što može sam riješiti. **Crvene točke bez automatskog rješenja riješite sami**, osobito
   postavite lozinku za svaki administratorski račun.
7. **Instaliraj**. Gotovo.

Nakon toga na web stranici pod **Obavijesti telefona** postavite ntfy aplikaciju, kako bi alarmi odmah stigli na telefon.

Pravila važe odmah za sve prijavljenu djecu, a od sljedeće prijave i za sve ostale.

## Što dijete vidi

- Ikona štitova u sistem tray-u (donji desni ugao). Kada mišem pređete preko nje, prikazuje se preostalo vrijeme.
- Upozorenja 10, 5 i 1 minut prije isteka.
- Po isteku vremena, zavisno od podešavanja:
  - **Zaključani ekran**: Zvuk se isključuje i pojavljuje se crni ekran. Dalje se može nastaviti samo sa
    kodom za otključavanje koji daju roditelji ili sa dodatnim vremenom putem web stranice. Dijete se tamo također može odjaviti.
  - **Odjava**: Zvuk se isključuje i dijete je odjavljeno. Ako se ponovo prijavi, ima 60 sekundi da
    unese kod za otključavanje.

## Kod za otključavanje

Na web stranici za dijete: **Kod za otključavanje → Odaberi trajanje → Generiši**. Djetetu se kaže 10-cifreni kod,
npr. telefonom. Važi samo danas, samo za ovo dijete i samo jednom, te radi **čak i bez interneta** na
računaru. Nakon 5 pogrešnih unosa unos će biti blokiran nekoliko minuta.

## Ažuriranje / Uklanjanje

- **Ažuriranje**: Pokrenite novi instalacijski program u administratorskom računu i odaberite **Ažuriraj**. Sve
  postavke će ostati sačuvane.
- **Uklanjanje**: Prvo na web stranici odaberite **Uređaji → Ukloni uređaj**. Zatim na PC-u, u administratorskom računu,
  uklonite aplikaciju putem *Postavke → Aplikacije → PaCo roditeljska kontrola → Deinstaliraj*.

## Savjeti za veću sigurnost

- Postavi **BIOS/UEFI lozinku** i onemogući pokretanje s USB-a. Inače, tehnološki potkovano dijete može
  podesiti sat u BIOS-u ili pokrenuti drugi sistem.
- Nijedno dijete ne smije znati lozinku administratorskog naloga.
- Na web stranici pod **Pravila → Internet** uključi opciju „Blokiraj druge preglednike“.

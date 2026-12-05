<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Postavljanje dječjeg računala (Vodič za roditelje)

Trajanje: oko 5 minuta. Treba ti računalo djeteta i **administratorski račun** na tom računalu.

## Provjeri prije

- **Dijete ima vlastiti Windows račun** koji **nije administrator**. U instalacijskom programu možeš pretvoriti
  administratorski dječji račun u standardni račun pomoću kvačice.
- Znaš lozinku **administratorskog računa** na PC-u (npr. svog vlastitog računa). Dijete je ne smije znati.
- Preporučeno: U Windows postavkama ukloni Microsoft Family ograničenja za dijete kako se
  oba sustava ne bi međusobno ometala.

## Instalacija

1. Prijavite se na dječje računalo s **Administratorovim računom**, a ne s dječjim računom.
2. Otvorite PaCo web stranicu → **Uređaji** → **Preuzmi instalacijski program**.
   Datoteka već sadrži adresu poslužitelja i jednokratni kod za povezivanje (valjan 24 sata).
3. Pokrenite `PaCo-Setup.exe` i odgovorite na Windows pitanje „Dozvoli promjene?“ s **Da**.
   Ako se pojavi poruka „Windows je zaštitio ovo računalo“: **Više informacija → Ipak pokreni**.
4. Kliknite na **Poveži**.
5. Za svako Windows račun odaberite kojem djetetu pripada ili odaberite „nijedno dijete“ za odrasle.
6. **Sigurnosna provjera**: PaCo provjerava je li dječji račun standardni račun, imaju li administratorski računi lozinku,
je li antivirus aktivan, radi li vatrozid i SmartScreen itd. Uz kvačicu na „Automatski primijeni preporučene ispravke“
   PaCo rješava ono što može sam riješiti. **Crvene točke bez automatskog rješavanja morate sami riješiti**, osobito
   postavite lozinku za svaki administratorski račun.
7. **Instaliraj**. Gotovo.

Zatim na web stranici pod **Obavijesti na mobitelu** postavite ntfy aplikaciju kako bi alarmi odmah stigli na vaš mobitel.

Pravila vrijede odmah za sve prijavljenu djecu, a od sljedeće prijave i za svu ostalu.

## Što dijete vidi

- Ikona sata u informacijskom području dolje desno. Kada mišem prijeđete preko nje, prikazuje se preostalo vrijeme.
- Upozorenja 10, 5 i 1 minutu prije isteka.
- Po isteku vremena, ovisno o postavkama:
  - **Zaslon zaključan**: Zvuk se isključuje i pojavljuje se crni zaslon. Nastavak je moguć samo uz kod za otključavanje roditelja ili dodatno vrijeme putem web stranice. Tamo se dijete može i odjaviti.
  - **Odjava**: Zvuk se isključuje i dijete se odjavljuje. Ako se ponovno prijavi, ima 60 sekundi za unos koda za otključavanje.

## Kod za otključavanje

Na web stranici za dijete: **Kod za otključavanje → Odaberi trajanje → Generiraj**. Djetetu se kaže 10-znamenkasti kod,
npr. telefonom. Važi samo danas, samo za ovo dijete i samo jednom, te funkcionira **i bez interneta** na
računalu. Nakon 5 netočnih unosa unos je blokiran nekoliko minuta.

## Ažuriranje / Uklanjanje

- **Ažuriranje**: Pokrenite novi instalacijski program u administratorskom računu i odaberite **Ažuriraj**. Sve
  postavke ostaju sačuvane.
- **Uklanjanje**: Prvo na web stranici odaberite **Uređaji → Ukloni uređaj**. Zatim na PC-u u administratorskom računu pod
  *Postavke → Aplikacije → PaCo roditeljska kontrola → Deinstaliraj* uklonite aplikaciju.

## Savjeti za veću sigurnost

- Postavi **lozinku za BIOS/UEFI** i onemogući pokretanje s USB-a. Inače bi tehnički potkovano dijete moglo
  promijeniti vrijeme u BIOS-u ili pokrenuti drugi sustav.
- Nijedno dijete ne smije znati lozinku administratorskog računa.
- Na web stranici pod **Pravila → Internet** uključi opciju „Blokiraj druge preglednike“.

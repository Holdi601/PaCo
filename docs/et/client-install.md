<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Lapse arvuti seadistamine (juhend vanematele)

Kestus: umbes 5 minutit. Sul on vaja lapse arvutit ja selle arvuti **halduri kontot**.

## Enne alustamist kontrolli

- **Lapsel on oma Windowsi konto**, mis **ei ole haldur**. Paigaldusprogrammis saad halduri-lapsekontot muuta standardkontoks, märkides vastava linnukese.
- Sa tead arvutis oleva **halduri konto** parooli (nt sinu enda kontot). Laps ei tohi seda teada.
- Soovitatav: Windowsi seadetes eemalda lapse Microsoft Family piirangud, et need kaks süsteemi üksteisele jalga ei astuks.

## Paigaldamine

1. Logi sisse lapse arvutis **halduri kontoga**, mitte lapse kontoga.
2. Ava PaCo veebisait → **Seadmed** → **Laadi alla paigaldusprogramm**.
   Fail sisaldab juba serveri aadressi ja ühekordse sidestuskoodi (kehtiv 24 tundi).
3. Käivita `PaCo-Setup.exe` ja vasta Windowsi küsimusele „Lubada muudatused?“ **Jah**.
   Kui ilmub teade „Windows kaitses arvutit“: **Rohkem teavet → Käivita ikkagi**.
4. Klõpsa **Ühenda**.
5. Määra iga Windowsi konto jaoks, millise lapsele see kuulub, või vali „pole laps“ täiskasvanute jaoks.
6. **Turvakontroll**: PaCo kontrollib, kas lapsekonto on standardkonto, kas haldurikontodel on paroolid,
   kas viirusetõrje, tulemüür ja SmartScreen töötavad jne. Linnukesega „Rakenda soovitatud parandused automaatselt“
   teeb PaCo seda, mida see ise suudab parandada. **Punased punktid ilma automaatikata palun lahenda ise**,
   eelkõige määra iga haldurikonto jaoks parool.
7. **Paigalda**. Valmis.

Seejärel seadista veebisaidil jaotises **Mobiiliteavitused** ntfy-rakendus, et alarmid jõuaksid kohe telefoni.

Reeglid kehtivad kohe kõigi sisselogitud laste jaoks ja järgmisest sisselogimisest alates ka kõigi teiste jaoks.

## Mida laps näeb

- Silt sümbol infopaneelis all paremas nurgas. Hiirega selle kohal viibides kuvatakse järelejäänud aeg.
- Hoiatused 10, 5 ja 1 minut enne aja lõppu.
- Aja lõppedes, sõltuvalt seadistusest:
  - **Lukustatud ekraan**: Helid vaibuvad ja ilmub must ekraan. Jätkamiseks on vaja vanemate avakoodi või lisaaega
    veebisaidi kaudu. Laps saab seal ka end logida välja.
  - **Logi välja**: Helid vaibuvad ja laps logitakse välja. Kui ta uuesti sisse logib, on tal 60 sekundit aega,
    sisestada avakood.

## Avakood

Veebisaidil lapse juures: **Avakood → Vali kestus → Loo**. 10-kohaline kood öeldakse lapsele,
nt telefoni teel. See kehtib ainult täna, ainult selle lapse jaoks ja ainult ühe korra, ning see töötab
**ka ilma internetita** arvutis. Pärast 5 vale sisestust blokeeritakse sisestamine mõneks minutiks.

## Uuendamine / Eemaldamine

- **Uuenda**: Käivita halduri kontos uus paigaldusprogramm ja vali **Uuenda**. Kõik seaded jäävad alles.
- **Eemalda**: Vali esmalt veebisaidil **Seadmed → Eemalda seade**. Seejärel eemalda arvutis halduri kontos
  *Seaded → Rakendused → PaCo Lastekaitse → Desinstalli*.

## Näpunäited suurema turvalisuse jaoks

- Määra **BIOS/UEFI parool** ja keela USB-lt käivitamine. Vastasel juhul võib tehniliselt osav laps
  muuta BIOS-is aega või käivitada teise süsteemi.
- Ükski laps ei tea halduri konto parooli.
- Lülita veebisaidil jaotises **Reeglid → Internet** sisse valik „Blokeeri muud brauserid“.

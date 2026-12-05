<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Setja upp barnatölvu (leiðarvísir fyrir foreldra)

Tími: u.þ.b. 5 mínútur. Þú þarft að hafa aðgang að tölvu barnsins og **kerfisstjórnaraðgangi** á þessari tölvu.

## Athugaðu áður en byrjað er

- **Barnið á sér Windows-reikning** sem er **ekki kerfisstjóri**. Í uppsetningarforritinu geturðu breytt kerfisstjórnareikningi barns í venjulegan reikning með því að haka við.
- Þú þekkir lykilorð **kerfisstjórnaraðgangs** á tölvunni (t.d. þinn eigin reikningur). Barnið má ekki vita það.
- Mælt er með því að fjarlægja takmarkanir Microsoft Family fyrir barnið í Windows-stillingum, svo að kerfin komist ekki í veg fyrir hvort annað.

## Uppsetning

1. Skráðu þig inn á barnatölvuna með **kerfisstjórnaraðgangnum**, ekki með reikningi barnsins.
2. Opnaðu PaCo vefsíðuna → **Tæki** → **Sækja uppsetningarforrit**.
   Skráin inniheldur þegar netfang servers og einnota tengikóða (gildur í 24 klst.).
3. Ræstu `PaCo-Setup.exe` og svaraðu Windows-spurningunni „Leyfa breytingar?“ með **Já**.
   Ef kemur fram „Tölvan var vernduð af Windows“: **Frekari upplýsingar → Keyta samt**.
4. Smelltu á **Tengja**.
5. Veldu fyrir hvern Windows-reikning hvaða barni hann tilheyrir, eða „ekkert barn“ fyrir fullorðna.
6. **Öryggispróf**: PaCo athugar hvort barnareikningurinn sé venjulegur reikningur, hvort kerfisstjórnaraðgangar hafi lykilorð,
   hvort veiruvörn, eldveggur og SmartScreen séu í gangi o.s.frv. Með því að haka við „Beita mæltum leiðréttingum sjálfkrafa“
   lagfærir PaCo það sem það getur lagað. **Rauðar punkta án sjálfbirtis þarftu að leysa sjálf(ur)**, sérstaklega
   lykilorð fyrir hvern kerfisstjórnaraðgang.
7. **Setja upp**. Búinn.

Síðan á vefsíðunni undir **Vasareikningsviðvaranir** stilltu ntfy-appið, svo að viðvaranir berist strax í vasann.

Reglurnar gilda strax fyrir öll innskráð börn og frá næstu innskráningu fyrir öll önnur börn.

## Hvað barnið sér

- Skjöldur-merki í upplýsingasvæðinu neðst til hægri. Með músinni yfir sýnir það tímann sem eftir er.
- Viðvaranir 10, 5 og 1 mínútu áður en tíminn rennur út.
- Þegar tíminn rennur út, eftir stillingum:
  - **Lásaskjár**: Hljóðið slökknar og svartur skjár birtist. Áfram er hægt að halda aðeins með
    opnunarkóða foreldra eða með aukatíma í gegnum vefsíðuna. Barnið getur einnig skráð sig út þar.
  - **Skrá út**: Hljóðið slökknar og barnið er skráð út. Ef það skráir sig inn aftur, hefur það 60 sekúndur til að
    slá inn opnunarkóða.

## Opnunarkóði

Á vefsíðunni við barnið: **Opnunarkóði → Velja lengd → Búa til**. Segðu barninu 10-stafa kóðann,
 t.d. í síma. Hann gildir aðeins í dag, aðeins fyrir þetta barn og aðeins einu sinni, og hann virkar **án nettengingar**
 á tölvunni. Eftir 5 rangar inntökur er inntakið læst í nokkrar mínútur.

## Uppfæra / Fjarlægja

- **Uppfæra**: Ræstu nýja uppsetningarforritið undir kerfisstjórnaraðgangnum og veldu **Uppfæra**. Allar
  stillingar varðveitast.
- **Fjarlægja**: Veldu fyrst á vefsíðunni **Tæki → Fjarlægja tæki**. Síðan á tölvunni undir kerfisstjórnaraðgangnum í
  *Stillingar → Forrit → PaCo Barnavörn → Afsetja* fjarlægðu.

## Ábendingar fyrir aukna öryggi

- Stilltu **BIOS/UEFI-lykilorð** og slökktu á ræsingu frá USB. Annars getur tæknifrótt barn stillt klukkuna í BIOS eða
  ræst annað kerfi.
- Ekkert barn þekkir lykilorð kerfisstjórnaraðgangsins.
- Á vefsíðunni undir **Reglur → Internet** kveiktu á valkostinum „Læsa öðrum vafra“.

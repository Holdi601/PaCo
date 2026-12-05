<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Opsætning af børne-PC (vejledning til forældre)

Varighed: ca. 5 minutter. Du skal bruge barnets PC og **administrator-kontoen** på denne PC.

## Tjek inden installation

- **Barnet har en egen Windows-konto**, som **ikke er administrator**. I installationsprogrammet kan du omdanne en
  admin-børnekonto til en standardkonto ved at sætte et flueben.
- Du kender adgangskoden til en **administrator-konto** på PC'en (f.eks. din egen konto). Barnet må ikke kende den.
- Anbefalet: Fjern Microsoft Family-indstillingerne for barnet i Windows-indstillingerne, så de to systemer ikke
  kommer i konflikt med hinanden.

## Installation

1. Log ind på børne-PC'en med **administrator-kontoen**, ikke med barnets konto.
2. Åbn PaCo-webstedet → **Enheder** → **Download installationsprogram**. Filen indeholder allerede serveradressen og
   en engangskoblingskode (gyldig i 24 timer).
3. Start `PaCo-Setup.exe` og besvar Windows-spørgsmålet „Tillad ændringer?“ med **Ja**.
   Hvis der vises „Computeren blev beskyttet af Windows“: **Flere oplysninger → Kør alligevel**.
4. Klik på **Forbind**.
5. Vælg for hver Windows-konto, hvilket barn den tilhører, eller „intet barn“ for voksne.
6. **Sikkerhedstjek**: PaCo tjekker, om børnekontoen er en standardkonto, om admin-konti har adgangskoder,
   om antivirus, firewall og SmartScreen kører osv. Med flueben ved „Anbefalede rettelser anvendes automatisk“
   løser PaCo det, det selv kan løse. **Røde prikker uden automatik skal du selv håndtere**, især en adgangskode
   til hver admin-konto.
7. **Installer**. Færdig.

Derefter opsættes ntfy-appen under **Telefonnotifikationer** på webstedet, så alarmer straks kommer til telefonen.

Reglerne gælder straks for alle indloggede børn og fra næste login for alle andre.

## Hvad barnet ser

- Et skilt-symbol i statuslinjen nederst til højre. Hold musen over det for at se den resterende tid.
- Notifikationer 10, 5 og 1 minut før udløb.
- Ved tidsudløb afhængigt af indstilling:
  - **Låseskærm**: Lyden slukkes og en sort skærm vises. Man kan kun fortsætte med en frigivelseskode fra forældrene
    eller ekstra tid via webstedet. Barnet kan også logge ud der.
  - **Log ud**: Lyden slukkes og barnet logges ud. Hvis det logger ind igen, har det 60 sekunder til at indtaste en
    frigivelseskode.

## Frigivelseskode

På webstedet ved barnet: **Frigivelseskode → Vælg varighed → Opret**. Den 10-cifrede kode gives til barnet,
  f.eks. over telefonen. Den gælder kun i dag, kun for dette barn og kun én gang, og den virker **også uden internet** på
  PC'en. Efter 5 forkerte indtastninger låses indtastningen i nogle minutter.

## Opdater / Fjern

- **Opdater**: Start det nye installationsprogram under admin-kontoen og vælg **Opdater**. Alle indstillinger bevares.
- **Fjern**: Vælg først på webstedet **Enheder → Fjern enhed**. Derefter fjernes det på PC'en under admin-kontoen via
  *Indstillinger → Apps → PaCo Børnesikring → Afinstaller*.

## Tips til øget sikkerhed

- Sæt en **BIOS/UEFI-adgangskode** og deaktiver boot fra USB. Ellers kan et teknisk kyndigt barn ændre uret i BIOS
  eller starte et andet system.
- Ingen børn kender adgangskoden til administrator-kontoen.
- Slå muligheden „Blokér andre browsere“ til på webstedet under **Regler → Internet**.

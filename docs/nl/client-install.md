<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Kindercomputer instellen (handleiding voor ouders)

Duur: ca. 5 minuten. Je hebt de computer van het kind en het **beheerdersaccount** op deze computer nodig.

## Vooraf controleren

- **Het kind heeft een eigen Windows-account** dat **geen beheerder** is. In het installatieprogramma kun je een
  admin-kinderaccount met een vinkje omzetten naar een standaardaccount.
- Je kent het wachtwoord van een **beheerdersaccount** op de computer (bijv. je eigen account). Het kind mag dit niet kennen.
- Aanbevolen: Verwijder in de Windows-instellingen de Microsoft Family-beperkingen voor het kind, zodat de
  twee systemen elkaar niet hinderen.

## Installatie

1. Meld je op de computer van het kind aan met het **beheerdersaccount**, niet met het account van het kind.
2. Open de PaCo-website → **Apparaten** → **Installatieprogramma downloaden**.
   Het bestand bevat al het serveradres en een eenmalige koppelingscode (24 uur geldig).
3. Start `PaCo-Setup.exe` en beantwoord de Windows-vraag „Wijzigingen toestaan?“ met **Ja**.
   Als „De computer werd door Windows beschermd“ verschijnt: **Meer informatie → Toch uitvoeren**.
4. Klik op **Verbinden**.
5. Selecteer voor elk Windows-account bij welk kind het hoort, of kies „geen kind“ voor volwassenen.
6. **Beveiligingscontrole**: PaCo controleert of het kinderaccount een standaardaccount is, of admin-accounts een wachtwoord hebben,
   of antivirus, firewall en SmartScreen actief zijn, enz. Met het vinkje bij „Aanbevolen correcties automatisch
   toepassen“ lost PaCo op wat het zelf kan oplossen. **Rode stippen zonder automatische oplossing moet je zelf doen**, vooral
   een wachtwoord voor elk admin-account.
7. **Installeren**. Klaar.

Stel daarna op de website onder **Mobiele meldingen** de ntfy-app in, zodat alarmen direct op je telefoon binnenkomen.

De regels gelden onmiddellijk voor alle aangemelde kinderen en vanaf de volgende aanmelding voor alle anderen.

## Wat het kind ziet

- Een schild-icoon in het systeemvak rechtsonder. Beweeg de muis eroverheen om de resterende tijd te zien.
- Meldingen 10, 5 en 1 minuut voordat de tijd verloopt.
- Bij tijdsverloop, afhankelijk van de instelling:
  - **Vergrendelscherm**: Het geluid gaat uit en een zwart scherm verschijnt. Doorgaan kan alleen met een
    ontgrendelingscode van de ouders of met extra tijd via de website. Het kind kan zich daar ook afmelden.
  - **Afmelden**: Het geluid gaat uit en het kind wordt afgemeld. Als het zich weer aanmeldt, heeft het 60 seconden de tijd
    om een ontgrendelingscode in te voeren.

## Ontgrendelingscode

Op de website bij het kind: **Ontgrendelingscode → Duur kiezen → Genereren**. De 10-cijferige code geef je door aan het kind,
bijv. telefonisch. Hij geldt alleen vandaag, alleen voor dit kind en slechts één keer, en hij werkt **ook zonder internet** op
op de computer. Na 5 onjuiste invoerpoogt wordt de invoer enkele minuten geblokkeerd.

## Bijwerken / Verwijderen

- **Bijwerken**: Start het nieuwe installatieprogramma in het admin-account en kies **Bijwerken**. Alle
  instellingen blijven behouden.
- **Verwijderen**: Kies eerst op de website **Apparaten → Apparaat verwijderen**. Verwijder daarna op de computer in het admin-account onder
  *Instellingen → Apps → PaCo Kindersoftware → Verwijderen*.

## Tips voor meer veiligheid

- Stel een **BIOS/UEFI-wachtwoord** in en schakel opstarten vanaf USB uit. Anders kan een technisch begaafd kind de
  klok in het BIOS verzetten of een ander systeem starten.
- Geen enkel kind kent het wachtwoord van het beheerdersaccount.
- Schakel op de website onder **Regels → Internet** de optie „Andere browsers blokkeren“ in.

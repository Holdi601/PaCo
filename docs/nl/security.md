<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Beveiligingsconcept

PaCo gaat uit van twee tegenstanders: **aanvallers vanuit het internet** (de server is openbaar bereikbaar) en
**het kind aan de pc** (standaard Windows-account, technisch nieuwsgierig, fysieke toegang tot de pc).

## Server

| Maatregel | Implementatie |
|---|---|
| Transport | Alleen HTTPS (eigen Kestrel-TLS met Let's Encrypt-certificaat, automatisch herladen bij vernieuwing), HSTS |
| Aanmelden | ASP.NET Core Identity, PBKDF2-wachtwoordhashes, wachtwoord ≥ 12 tekens |
| 2FA | TOTP (RFC 6238, bijv. Google Authenticator), **verplicht** voor alle accounts, 8 noodcodes |
| Brute-force | Accountvergrendeling na 5 mislukte pogingen (15 min), IP-rate-limit op aanmeldpagina's en apparaten-API |
| Accounts | Geen zelfregistratie. Accounts ontstaan alleen via CLI (super-admin) of uitnodigingslink (7 dagen, eenmalig). |
| Sessies | Cookies `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; anti-forgery-token voor alle formulieren; „overal afmelden“ |
| Huurderscheiding | Globale EF-Core-queryfilter op `FamilyId` voor **elke** familietabel (standaard: niets zichtbaar), bovendien schrijfbeveiliging in `SaveChanges`, met tests |
| Browserbeveiliging | Strikte Content-Security-Policy (geen inline scripts), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Apparaten | Eigen willekeurig token per apparaat (256 bit), alleen de SHA-256-hash wordt opgeslagen. Koppelcode eenmalig, 24 uur geldig. |
| Container | Draait als niet-root, read-only bestandssysteem, `no-new-privileges`, alle capabilities verwijderd |

## Alarmen, screenshots, push

| Onderwerp | Implementatie |
|---|---|
| Dataminimalisatie | Trefwoorden worden **op de pc** gecontroleerd. Naar de server gaan alleen treffers met max. 300 tekens uittreksel, nooit hele chats. Er is geen keylogger. |
| Screenshots | Alleen op uitdrukkelijke klik van de ouders. Ze worden met ASP.NET Data Protection **versleuteld** buiten `wwwroot` opgeslagen en na 7 dagen verwijderd. Het ophalen verloopt alleen via een aangemelde pagina met familiefilter: Een vreemde of geraden ID geeft „niet gevonden“. |
| IDs | Willekeurige GUIDs (122 bit). Zelfs een bekende ID geeft geen toegang (familiefilter, getest). |
| Upload | Apparaten kunnen alleen uploaden voor openstaande aanvragen van de eigen familie voor een eigen kind, alleen JPEG, max. 6 MB. |
| Push | Eigen ntfy-server: anoniem alleen lezen, verzenden alleen met PaCo's token. Het onderwerp per familie is geheim (128 bit) en kan worden geroteerd. iPhone-wekkers via ntfy.sh bevatten geen inhoud. |

## Kinder-pc

| Aanval door het kind | Tegenmaatregel |
|---|---|
| Programma beëindigen (Taakbeheer) | Dienst en sessie-agent draaien als **SYSTEM**; een standaardaccount kan ze niet beëindigen. De dienst start na een crash automatisch opnieuw op. |
| Dienst stoppen / verwijderen | Vereist beheerdersrechten. Bij een verwijdering worden de ouders geïnformeerd. Als een pc helemaal niet meer aanstaat (bijv. PaCo uitgeschakeld), krijgen de ouders na een instelbaar aantal dagen een pushmelding (standaard 7, per apparaat), en nog een zodra hij weer online is. Staat de pc in het netwerk van de server, dan detecteert de optionele bewaker in het thuisnetwerk al na 15 minuten dat de pc aanstaat maar PaCo zwijgt. |
| Regelbestand bewerken | Map `C:\ProgramData\PaCo` is alleen leesbaar voor SYSTEM/beheerders. Regels zijn bovendien **door de server ondertekend** (ECDSA P-256); gemanipuleerde of vreemde regels worden geweigerd. |
| Apparaatgegevens kopiëren | `device.bin` is met DPAPI versleuteld en gebonden aan deze pc. |
| Internet verbreken | Regels gelden **offline** door. De tijd wordt lokaal bijgehouden en later nagemeld. Offline is er **geen** extra tijd, behalve via een ontgrendelingscode van de ouders. |
| Klok / tijdzone verzetten | Standaardaccounts mogen de klok niet instellen. De tijdzone wordt genegeerd (de gezinstijdzone geldt). Teruggezette klokken worden gemeld; online wordt de servertijd gebruikt. |
| Verkeerde server (DNS-/hosts-omleiding, eigen proxy, „placeholder-server“ met meer tijd) | De verbinding is TLS met normale certificaatcontrole; het serveradres staat beveiligd in `C:\ProgramData\PaCo`, het hosts-bestand is alleen voor beheerders wijzigbaar. Daarnaast geldt: regels, extra tijd en updates zijn ondertekend met de **serversleutel** die bij koppeling is opgeslagen, en ook de **servertijd** telt alleen als ze ondertekend is, gebonden aan het apparaat en een willekeurig getal (nonce) van de betreffende aanvraag – een verkeerde server kan noch regels noch tijd vervalsen of oude antwoorden herhalen. Ondertekende tijd wordt verworpen en aan de ouders gemeld. |
| Ontgrendelingscode raden | 100.000 mogelijkheden, na 5 mislukte pogingen exponentiële blokkering tot 60 min. Codes gelden slechts voor één kind, één dag en één keer. |
| Vergrendelscherm omzeilen (Alt+Tab, Win-toets, Taakbeheer) | Het vergrendelscherm draait op een **eigen Windows-bureaublad**. De programma's van het kind zijn daar niet bereikbaar, en een bewaker schakelt onmiddellijk terug. |
| Sessie-agent saboteren | Als het vergrendelscherm niet weergegeven kan worden, wordt het kind **afgemeld** (fail closed). |
| Veilige modus (bijv. Shift + Herstart → Problemen oplossen → Opstartinstellingen, gaat zonder beheerderswachtwoord) | De dienst is geregistreerd voor de veilige modus (met en zonder netwerk) en blokkeert daar net zo – getest in een test-VM. Aan de ouders wordt gemeld dat de pc in de veilige modus is gestart. |
| Systeemtools (Register-editor, Opdrachtprompt, PowerShell, Script-hosts, winget) | Windows-gebruikersbeleid in het account van het kind (zoals in de Groepsbeleidseditor): `DisableRegistryTools`, `DisableCMD` (batchbestanden blijven draaien), PowerShell-scripts uit, Windows Script Host uit, plus `DisallowRun` met alle geblokkeerde programma's – Windows weigert de start met een melding. Wat toch start, wordt door PaCo beëindigd. Elke tool is op de website individueel blokkeer- en deblokkeerbaar; het bijbehorende beleid volgt automatisch. De sleutels zijn voor het kind alleen leesbaar; PaCo verwijdert precies zijn waarden weer als het account geen kinderaccount meer is of als PaCo wordt verwijderd. |
| Apps zelf installeren (Microsoft Store, winget) | De Store en winget zijn standaard geblokkeerd (op de website per kind uitschakelbaar). Het Windows-beleid „Store uitschakelen“ werkt alleen in Enterprise/Education, daarom blokkeert PaCo de Store-app zelf. |
| Geblokkeerd programma hernoemen | Daarnaast wordt de originele bestandsnaam uit de versie-informatie van de exe gecontroleerd. |
| Andere browser / incognito | Browserbeleid voor Edge, Chrome en Firefox (blokkeerlijsten, SafeSearch, geen InPrivate). Andere browsers kunnen geblokkeerd worden. De registersleutels zijn voor het kind alleen leesbaar. |
| Meerdere accounts / gebruikerswissel | Elke sessie wordt afzonderlijk bewaakt. Nieuwe Windows-accounts verschijnen op de website. |

## Beveiligingscontrole (november 2026)

Een pentest van de server (website, accounts, gezinsisolatie, apparaatinterface) en een hardingscontrole van de
Windows-client hebben geen kritieke kwetsbaarheden aan het licht gebracht; gezinsisolatie, CSRF-bescherming, XSS-bescherming en beveiligingsheaders
hielden stand bij alle tests. Onder andere zijn opgelost:

- Native bibliotheken van de client worden uitgepakt in de beveiligde map `C:\ProgramData\PaCo\bundle` in plaats van in het voor iedereen
  schrijfbare `C:\Windows\Temp` (voorheen was DLL-injectie in een SYSTEM-proces mogelijk).
- Vergrendelscherm op een bureaublad met een willekeurige naam, alleen toegankelijk voor SYSTEM; de service vereist een bevestiging,
  anders wordt het kind afgemeld. Als de verbinding tijdens de vergrendeling verbroken wordt, wordt ook afgemeld.
- Gegevensmap: wordt bij de eerste installatie nieuw aangemaakt en bij elke start opgeschoond (vreemde eigenaars, eigen
  rechten, snelkoppelingen). Updates: geen volgen van snelkoppelingen, beperkte grootte, bestand tot aan de start vergrendeld.
- Ondertekende documenten hebben een type (regels, update, tijd) en kunnen niet onderling uitgewisseld worden.
- Vrijgavecodes: sleutel per kind in plaats van per gezin; een pc ontvangt alleen de sleutels van zijn kinderen.
- Server: sjablonen van apparaten worden alleen als bekende teksten met eenvoudige tijdelijke aanduidingen geaccepteerd (voorheen konden ze
  pagina's blokkeren), limieten op aantallen en bewaartermijnen voor apparaatgegevens, authenticatorcodes slechts één keer geldig,
  sessies serverzijde (afmelden beëindigt ze echt), geen conclusies over bestaande accounts, pushmelding naar het gezin
  wanneer de serverbeheerder iemand uitnodigt of een toegangslink aanmaakt, apparaatverificatie vóór het lezen van gegevens.
- Regelmatig: CodeQL-analyse en controle op kwetsbare pakketten (GitHub Actions, wekelijks), Dependabot.

Eveneens geïmplementeerd (november 2026):

- **Release-handtekening** met een offline-sleutel (alleen op de pc van de ontwikkelaar); de server neemt alleen ondertekende releases over.
- **Versleutelde geheimen**: 2FA-sleutels, noodcodes, familiesleutels en signatursleutels zijn alleen
  versleuteld opgeslagen; de sleutelbos is versleuteld met de mastersleutel uit `.env` (niet in de gegevensmap).
  Wachtwoorden worden sowieso alleen als niet-omkeerbare hash opgeslagen – ook de serverbeheerder kan ze niet lezen.
- **Opnieuw wachtwoord opvragen** voordat er nieuwe noodcodes worden gegenereerd of de authenticator-app opnieuw wordt ingesteld.
- De superbeheerder kan **alleen het wachtwoord**, **alleen de 2FA** of **beide** resetten. Een wachtwoordlink opent
  het account nooit alleen (de 2FA blijft vereist); het gezin krijgt telkens een pushmelding.
- **Versleutelde nachtelijke back-up** naar een tweede NAS (zie docs/operations.md).

## Bekende grenzen

- **Fysieke toegang met kennis van admin of BIOS** (opstarten vanaf USB, BIOS-klok verzetten) kan elke
  softwareoplossing omzeilen. Daarom horen een BIOS-wachtwoord en een geheim admin-wachtwoord erbij.
- **Leertijd** herkent leer-apps aan de programmanaam en de programmabeschrijving, leer-websites aan de adresbalk van de
  browser. Wie de programmabeschrijving van een spel bewust aanpast, zou het als leer-app kunnen maskeren.
- **Leermodus**: PaCo sluit alleen programma's met venster die tot het kinderaccount behoren, plus bekende muziek- en
  audioboek-spelers in het systeemvak en bij het opstarten één keer alle browsers. Een onbekende speler die zonder venster
  op de achtergrond blijft afspelen, wordt niet herkend. Firefox neemt 'alleen leerpagina's' pas over na een herstart (die PaCo
  bij het starten van de leermodus uitvoert). Individuele pagina's herkent PaCo aan de adresbalk; wisselt een pagina intern naar
  andere inhoud (bijv. een andere YouTube-video), dan wordt het tabblad gesloten.
- **Meerdere pc's offline tegelijk**: Elke pc kent het gebruik van de andere alleen tot het laatste contact.
- **Webfilters** werken in Edge, Chrome en Firefox. Voor een netwerkbrede filter (alle apparaten, ook telefoons) kun je
  bovendien een DNS-filter zoals AdGuard Home draaien.
- **Bewust niet geblokkeerd**, zodat de pc bruikbaar blijft: Taakbeheer, Instellingen/Systeemconfiguratie, Uitvoeren-dialoog en programma's in de gebruikersmap (AppLocker/Softwarebeperking zou spellen zoals Roblox, Minecraft of Discord blokkeren). Een kind kan met Taakbeheer alleen eigen programma's beëindigen, niet PaCo.
- Het installatieprogramma is niet code-getekend, daarom toont Windows SmartScreen een waarschuwing.

## Beveiligingslek melden

Vermeld dit niet openbaar als issue, maar rechtstreeks aan de beheerder van de repository.

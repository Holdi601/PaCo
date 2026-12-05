<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Sikkerhedskoncept

PaCo udgår fra to modstandere: **angribere fra internettet** (serveren er offentligt tilgængelig) og
**barnet ved PC'en** (standard Windows-konto, teknisk nysgerrig, fysisk adgang til PC'en).

## Server

| Foranstaltning | Implementering |
|---|---|
| Transport | Kun HTTPS (eget Kestrel-TLS med Let's Encrypt-certifikat, automatisk genindlæsning ved fornyelse), HSTS |
| Login | ASP.NET Core Identity, PBKDF2-adgangskode-hashes, adgangskode ≥ 12 tegn |
| 2FA | TOTP (RFC 6238, f.eks. Google Authenticator), **obligatorisk** for alle konti, 8 nødsituationer-koder |
| Brute-force | Kontolås efter 5 forkerte forsøg (15 min), IP-hastighedsbegrænsning på loginsider og enheds-API |
| Konti | Ingen selvregistrering. Konti oprettes kun via CLI (super-admin) eller inviteringslink (7 dage, engangsbrug). |
| Sessioner | Cookies `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; anti-forgery-token for alle formularer; „log ud overalt“ |
| Lejeradskillelse | Global EF-Core-spørgselsfilter på `FamilyId` for **hver** familietabel (standard: intet synligt), yderligere skrivebeskyttelse i `SaveChanges`, med tests |
| Browserbeskyttelse | Streng Content-Security-Policy (ingen inline-scripts), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Enheder | Eget tilfældigt token pr. enhed (256 bit), kun SHA-256-hash gemmes. Parringskode engangsbrug, gyldig i 24 t. |
| Container | Kører som ikke-root, read-only filsystem, `no-new-privileges`, alle capabiliteter fjernet |

## Alarmer, skærmbilleder, push

| Emne | Implementering |
|---|---|
| Dataminimalisme | Nøgleord tjekkes **på PC'en**. Til serveren sendes kun træffere med maks. 300 tegn uddrag, aldrig hele chats. Der er ingen keylogger. |
| Skærmbilleder | Kun ved udtrykkeligt klik fra forældrene. De gemmes krypteret med ASP.NET Data Protection **uden for** `wwwroot` og slettes efter 7 dage. Hentning sker kun via en logget ind side med familiefilter: En fremmed eller gættet ID giver „ikke fundet“. |
| ID'er | Tilfældige GUID'er (122 bit). Selv et kendt ID giver ikke adgang (familiefilter, testet). |
| Upload | Enheder kan kun uploade til åbne forespørgsler fra deres egen familie for et eget barn, kun JPEG, maks. 6 MB. |
| Push | Egen ntfy-server: anonymt kun læsning, afsendelse kun med PaCos token. Emnet pr. familie er hemmeligt (128 bit) og kan roteres. iPhone-vækkere via ntfy.sh indeholder ikke indhold. |

## Børne-PC

| Angreb fra barnet | Modforanstaltning |
|---|---|
| Afslut program (Jobstyring) | Tjenesten og sessionsagenten kører som **SYSTEM**; en standardkonto kan ikke afslutte dem. Tjenesten starter automatisk igen efter et crash. |
| Stop / afinstaller tjeneste | Kræver administratorrettigheder. Ved en afinstallation informeres forældrene. Hvis en PC slet ikke rapporterer (f.eks. PaCo er slået fra), modtager forældrene efter et indstillbart antal dage en push-besked (standard 7, pr. enhed), og en yderligere, så snart den er tilbage. Hvis PC'en er på serverens netværk, registrerer den valgfrie vagt i hjemmenetværket allerede efter 15 minutter, at PC'en er tændt, men PaCo er tavst. |
| Rediger regelfil | Mappen `C:\ProgramData\PaCo` er kun læsbar for SYSTEM/administratorer. Reglerne er desuden **underskrevet af serveren** (ECDSA P-256); manipulerede eller fremmede regler afvises. |
| Kopiér enhedsdata | `device.bin` er krypteret med DPAPI, bundet til denne PC. |
| Afbryd internetforbindelsen | Reglerne gælder **offline** videre. Tiden tælles lokalt og rapporteres senere. Offline fås der **ingen** ekstra tid, undtagen via en frigivelseskode fra forældrene. |
| Justér ur / tidszone | Standardkonti må ikke stille uret. Tidszonen ignoreres (familiens tidszone gælder). Tilbagestillede ure rapporteres; online bruges servertiden. |
| Forkert server (DNS-/hosts-omdirigering, egen proxy, „pladsholder-server“ med mere tid) | Forbindelsen er TLS med normal certifikatkontrol; serveradressen ligger beskyttet i `C:\ProgramData\PaCo`, og hosts-filen kan kun ændres af administratorer. Derudover gælder: Regler, ekstra tid og opdateringer er **underskrevet med servernøglen**, der blev gemt ved parring, og også **servertiden** tæller kun, hvis den er underskrevet, bundet til enheden og en tilfældig værdi (nonce) for den pågældende anmodning – en forkert server kan hverken forfalske regler eller tid eller gentage gamle svar. Usignerede tidsangivelser kasseres og rapporteres til forældrene. |
| Gæt frigivelseskode | 100.000 muligheder, efter 5 fejl forsøg eksponentiel spærring op til 60 min. Koder gælder kun for ét barn, én dag og én gang. |
| Omgå låseskærmen (Alt+Tab, Windows-tasten, Jobstyring) | Låseskærmen kører på et **eget Windows-skrivebord**. Barnets programmer er ikke tilgængelige der, og en vagt skifter straks tilbage. |
| Sabotér sessionsagenten | Hvis låseskærmen ikke kan vises, bliver barnet **logget af** (fail closed). |
| Sikker tilstand (f.eks. Shift + genstart → Fejlfinding → Startindstillinger, kræver ikke admin-adgangskode) | Tjenesten er registreret for sikker tilstand (med og uden netværk) og spærrer på samme måde der – testet i en test-VM. Forældrene rapporteres, at PC'en blev startet i sikker tilstand. |
| Systemværktøjer (Registreditoren, Kommandoprompten, PowerShell, Skriptværter, winget) | Windows-brugerpolitikker på barnets konto (som i gruppepolitikeditoren): `DisableRegistryTools`, `DisableCMD` (batchfiler kører videre), PowerShell-scripts slået fra, Windows Script Host slået fra, samt `DisallowRun` med alle spærrede programmer – Windows nægter at starte dem med en besked. Det, der alligevel starter, afsluttes af PaCo. Hvert værktøj kan spærreres og frigives individuelt på hjemmesiden; den passende politik følger automatisk. Nøglerne er kun læsbare for barnet; PaCo fjerner præcis sine værdier igen, når kontoen ikke længere er en børnekonto eller PaCo afinstalleres. |
| Installer apps selv (Microsoft Store, winget) | Store og winget er spærret som standard (kan slås fra pr. barn på hjemmesiden). Windows-politikken „Deaktivér Store“ virker kun i Enterprise/Education, derfor spærrer PaCo Store-appen selv. |
| Omdøb spærret program | Derudover kontrolleres det oprindelige filnavn fra exe-filens versionsoplysninger. |
| Anden browser / inkognito | Browserpolitikker for Edge, Chrome og Firefox (spærringslister, SafeSearch, ingen InPrivate). Andre browsere kan spærres. Registernøglerne er kun læsbare for barnet. |
| Flere konti / brugerskift | Hver session overvåges individuelt. Nye Windows-konti vises på hjemmesiden. |

## Sikkerhedsgennemgang (november 2026)

En penetrationstest af serveren (hjemmeside, konti, familieradskillelse, enhedsgrænseflade) og en hærdningsgennemgang af
Windows-klienten viste ingen kritiske sårbarheder; familieradskillelse, CSRF-beskyttelse, XSS-beskyttelse og sikkerhedsheadere
holdt stand mod alle tests. Der blev blandt andet rettet:

- Klients native biblioteker udpakkes i den beskyttede `C:\ProgramData\PaCo\bundle` i stedet for i den alle-skriverbare `C:\Windows\Temp` (tidligere ville DLL-hijacking i en SYSTEM-proces have været mulig).
- Låseskærm på et skrivebord med tilfældigt navn, kun tilgængeligt for SYSTEM; tjenesten kræver en bekræftelse,
  ellers logges barnet ud. Hvis forbindelsen afbrydes under låsningen, logges der også ud.
- Datamappe: oprettes ved første installation og renses ved hver start (fremmede ejere, egne
  rettigheder, genveje). Opdateringer: ingen forfølgelse af genveje, begrænset størrelse, filen er låst indtil start.
- Signerede dokumenter har en type (regler, opdatering, tidspunkt) og kan ikke byttes indbyrdes.
- Oplåsningskoder: nøgle pr. barn i stedet for pr. familie; en PC modtager kun nøglerne til sine børn.
- Server: skabeloner fra enheder accepteres kun som kendte tekster med simple pladsholdere (tidligere kunne de
  lamme sider), mængdebegrænsning og opbevaringsfrister for enhedsdata, autentifikator-koder er kun gyldige én gang,
  sessioner server-side (log ud afslutter dem virkelig), ingen slutninger om eksisterende konti, push til familien,
  når serveroperatøren inviterer nogen eller opretter et adgangslink, enhedsautentificering før læsning af data.
- Regelmæssigt: CodeQL-analyse og kontrol for sårbare pakker (GitHub Actions, ugentligt), Dependabot.

Ligeledes implementeret (november 2026):

- **Udgivelsessignatur** med en offline-nøgle (kun på udvikler-PC'en); serveren accepterer kun signerede udgivelser.
- **Krypterede hemmeligheder**: 2FA-nøgler, nødkoder, familie-nøgler og signaturnøgler ligger kun
  krypteret; nøgleringen er krypteret med master-nøglen fra `.env` (ikke i datamappen).
  Adgangskoder gemmes alligevel kun som en ikke-reversibel hash – heller ikke serveroperatøren kan læse dem.
- **Gentagen adgangskodeforespørgsel** før nye nødkoder eller genopsætning af autentifikator-appen.
- Super-administratoren kan **kun nulstille adgangskoden**, **kun 2FA'en** eller **begge dele**. Et adgangskodelink åbner
  aldrig kontoen alene (2FA forbliver nødvendig); familien modtager en push-besked i hvert tilfælde.
- **Krypteret natlig sikkerhedskopi** til et andet NAS (se docs/operations.md).

## Kendte begrænsninger

- **Fysisk adgang med admin- eller BIOS-kendskab** (boot fra USB, ændre BIOS-uret) kan omgå enhver
  softwareløsning. Derfor hører et BIOS-adgangskode og en hemmelig admin-adgangskode til.
- **Læretid** genkender læring-apps efter programnavn og programbeskrivelse, læring-websteder efter browserens adressefelt.
  Den, der bevidst omskriver en spils programbeskrivelse, kunne maskere det som en læring-app.
- **Læremodus**: PaCo lukker kun programmer med vinduer, der tilhører børnekontoen, samt kendte musik- og
  lydbogsafspillere i statusfeltet og ved start alle browsere. En ukendt afspiller, der fortsætter uden vindue i
  baggrunden, ville ikke blive genkendt. Firefox overtager "kun læresider" først efter en genstart (som PaCo
  udløser ved start af læremodus). Enkelte sider genkender PaCo via adressefeltet; skifter en side internt til
  andet indhold (f.eks. en anden YouTube-video), lukkes fanen.
- **Flere PC'er offline samtidig**: Hver PC kender kun de andres forbrug indtil sidste kontakt.
- **Webfiltre** virker i Edge, Chrome og Firefox. For et netværksdækkende filter (alle enheder, også mobiltelefoner) kan man
  desuden køre et DNS-filter som AdGuard Home.
- **Bevidst ikke blokeret**, for at PC'en forbliver brugbar: Jobadministrator, Indstillinger/Kontrolpanel, Kør-dialog og programmer i brugermappe (AppLocker/softwarebegrænsning ville blokere spil som Roblox, Minecraft eller Discord). Et barn kan med jobadministratoren kun afslutte sine egne programmer, ikke PaCo.
- Installationsprogrammet er ikke kodesigneret, derfor viser Windows SmartScreen en advarsel.

## Rapportér sikkerhedshuller

Rapportér det venligst ikke offentligt som et issue, men direkte til ejeren af repositoryet.

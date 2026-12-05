<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Drošības koncepcija

PaCo pieņem, ka pastāv divi pretinieki: **uzbrucēji no interneta** (serveris ir publiski pieejams) un
**bērns pie datora** (standarta Windows konts, tehniski ziņkārīgs, fiziska pieeja datoram).

## Serveris

| Pasākums | Implementācija |
|---|---|
| Pārvadāšana | Tikai HTTPS (pašu Kestrel-TLS ar Let's Encrypt sertifikātu, automātiska pārlādēšana atjauninot), HSTS |
| Pieteikšanās | ASP.NET Core Identity, PBKDF2 paroles hashi, parole ≥ 12 rakstzīmes |
| 2FA | TOTP (RFC 6238, piem. Google Authenticator), **obligāts** visiem kontiem, 8 avārijas kodi |
| Brute-Force | Konta bloķēšana pēc 5 nepareizām mēģinājumiem (15 min), IP ātruma ierobežojums pieteikšanās lapās un ierīču API |
| Konti | Nav pašreģistrācijas. Konti tiek izveidoti tikai ar CLI (super-administrators) vai uzaicinājuma saiti (7 dienas, vienreizējs). |
| Sesijas | Sīkdatnes `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; Anti-Forgery-Token visām formām; „atvienoties visur“ |
| Klientu atdalīšana | Globāls EF-Core vaicājuma filtrs pēc `FamilyId` **katrai** ģimenes tabulai (pēc noklusējuma: nekas nav redzams), papildus rakstīšanas aizsardzība `SaveChanges`, ar testiem |
| Pārlūka aizsardzība | Stingra Content-Security-Policy (nav inline skriptu), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Ierīces | Pašs nejaušs tokens katrai ierīcei (256 biti), tiek glabāts tikai SHA-256 hash. Piesaistīšanas kods vienreizējs, derīgs 24 h. |
| Konteiners | Darbojas kā ne-root, tikai lasāma failu sistēma, `no-new-privileges`, visas iespējas (capabilities) noņemtas |

## Trauksmes, ekrānuzņēmumi, Push paziņojumi

| Tēma | Implementācija |
|---|---|
| Datu taupība | Atslēgas vārdi tiek pārbaudīti **uz datora**. Uz serveri nonāk tikai trāpījumi ar maks. 300 rakstzīmju fragmentu, nekad veseli čati. Nav keyloggera. |
| Ekrānuzņēmumi | Tikai pēc vecāku izteikta klikšķa. Tie tiek **šifrēti** ar ASP.NET Data Protection un glabāti ārpus `wwwroot`, dzēsti pēc 7 dienām. Iegūšana notiek tikai caur autentificētu lapu ar ģimenes filtru: sveša vai uzminēta ID dod „nav atrasts“. |
| ID | Nejauši GUID (122 biti). Pat zināms ID nedod piekļuvi (ģimenes filtrs, testēts). |
| Augšupielāde | Ierīces var augšupielādēt tikai savas ģimenes atvērtiem vaicājumiem sava bērna datiem, tikai JPEG, maks. 6 MB. |
| Push | Paša ntfy serveris: anonīmi tikai lasīt, sūtīt tikai ar PaCo tokeni. Katras ģimenes tēma ir noslēpums (128 biti) un to var rotēt. iPhone modinātāji caur ntfy.sh nesatur saturu. |

## Bērnu dators

| Bērna uzbrukums | Pretlīdzeklis |
|---|---|
| Programmas pārtraukšana (Uzdevumu pārvaldnieks) | Pakalpojums un sesijas aģents darbojas kā **SYSTEM**; standarta konts nevar tos apturēt. Pēc avārijas pakalpojums automātiski restartējas. |
| Pakalpojuma apturēšana / atinstalēšana | Nepieciešamas administratora tiesības. Atinstalējot, vecāki tiek informēti. Ja dators vispār vairs nepieslēdzas (piem., PaCo ir izslēgts), vecāki pēc iestatāma dienu skaita saņem push paziņojumu (noklusējums 7, uz katru ierīci) un vēl vienu, tiklīdz dators atkal ir pieejams. Ja dators atrodas servera tīklā, opcionalais sargs mājas tīklā jau pēc 15 minūtēm konstatē, ka dators ir ieslēgts, bet PaCo klusē. |
| Noteikumu faila rediģēšana | Mape `C:\ProgramData\PaCo` ir lasāma tikai SYSTEM/administratoriem. Noteikumi papildus ir **servera parakstīti** (ECDSA P-256); manipulēti vai sveši noteikumi tiek noraidīti. |
| Ierīces datu kopēšana | `device.bin` ir ar DPAPI šifrēts un piesaistīts šim datoram. |
| Interneta savienojuma pārtraukšana | Noteikumi turpina darboties **bezsaistes** režīmā. Laiks tiek skaitīts lokāli un vēlāk ziņots. Bezsaistē nav **nekāda** papildu laika, izņemot vecāku atslēgas kodu. |
| Pulksteņa / laika joslas mainīšana | Standarta konti nedrīkst iestatīt pulksteni. Laika josla tiek ignorēta (darbojas ģimenes laika josla). Atiestatīti pulksteņi tiek ziņoti; tiešsaistē tiek izmantots servera laiks. |
| Nepareizs serveris (DNS/hostu pāradresācija, savas proxy, „vietnes aizstājējs“ ar vairāk laika) | Savienojums ir TLS ar parastu sertifikātu pārbaudi; servera adrese ir aizsargāta `C:\ProgramData\PaCo`, hostu fails ir maināms tikai administratoriem. Papildus: noteikumi, papildu laiks un atjauninājumi ir parakstīti ar **servera atslēgu**, kas saglabāta sasaistes laikā, un arī **servera laiks** tiek ņemts vērā tikai tad, ja tas ir parakstīts, piesaistīts ierīcei un pieprasījuma nejaušam skaitlim (nonce) – nepareizs serveris nevar vilto ne noteikumus, ne laiku, ne atkārtot vecas atbildes. Neparakstīts laiks tiek noraidīts un ziņots vecākiem. |
| Atslēgas koda minēšana | 100.000 variantu, pēc 5 nepareiziem mēģinājumiem eksponenciāla bloķēšana līdz 60 minūtēm. Kodi derīgi tikai vienam bērnam, vienai dienai un vienu reizi. |
| Bloķētā ekrāna apiešana (Alt+Tab, Win taustiņš, Uzdevumu pārvaldnieks) | Bloķētais ekrāns darbojas **separātā Windows darbvirsmā**. Bērna programmas tur nav pieejamas, un sargs nekavējoties atgriež sākotnējā stāvoklī. |
| Sesijas aģenta sabotāža | Ja bloķēto ekrānu nevar parādīt, bērns tiek **atvienots** (fail closed). |
| Drošais režīms (piem., Shift + Restart → Atkļūdošana → Sākuma iestatījumi, strādā bez admina paroles) | Pakalpojums ir reģistrēts drošajam režīmam (ar un bez tīkla) un turpina bloķēt – pārbaudīts testu VM. Vecākiem tiek ziņots, ka dators startēts drošajā režīmā. |
| Sistēmas rīki (Reģistra redaktors, Komandrinda, PowerShell, Skriptu saimnieki, winget) | Windows lietotāja politikas bērna kontā (kā Grupas politiku redaktorā): `DisableRegistryTools`, `DisableCMD` (bat faili turpina darboties), PowerShell skripti izslēgti, Windows Script Host izslēgts, plus `DisallowRun` ar visiem bloķētajiem programmatūrām – Windows atsaka startu ar paziņojumu. Kas tomēr startējas, PaCo aptur. Katrs rīks vietnē ir individuāli bloķējams un atbloķējams; atbilstošā politika seko automātiski. Atslēgas bērnam ir tikai lasāmas; PaCo precīzi noņem savas vērtības, ja konts vairs nav bērna konts vai PaCo tiek atinstalēts. |
| Programmu instalēšana pašam (Microsoft Store, winget) | Store un winget pēc noklusējuma ir bloķēti (vietnē izslēdzami katram bērnam). Windows politika „Store deaktivēt“ darbojas tikai Enterprise/Education versijās, tāpēc PaCo pats bloķē Store lietotni. |
| Bloķētas programmas pārdēvēšana | Papildus tiek pārbaudīts oriģinālais faila nosaukums no Exe versijas informācijas. |
| Cits pārlūks / Inkognito režīms | Pārlūka politikas Edge, Chrome un Firefox (bloķēšanas saraksti, SafeSearch, nav InPrivate). Citus pārlūkus var bloķēt. Reģistra atslēgas bērnam ir tikai lasāmas. |
| Vairāki konti / Lietotāju maiņa | Katra sesija tiek uzraudzīta individuāli. Jauni Windows konti parādās vietnē. |

## Drošības pārbaude (novembris 2026)

Servera pentests (vietne, konti, ģimeņu atdalīšana, ierīču saskarne) un Windows klienta cietināšanas pārbaude neuzrādīja kritiskus drošības caurumus; ģimeņu atdalīšana, CSRF aizsardzība, XSS aizsardzība un drošības virsraksti izturēja visus testus. Novērsti tika cita starpā:

- Klienta ieviestās bibliotēkas tiek izpakotas aizsargātajā `C:\ProgramData\PaCo\bundle`, nevis visiem rakstāmajā `C:\Windows\Temp` (iepriekš bija iespējams DLL ievietošana SYSTEM procesā).
- Bloķēšanas ekrāns uz darbvirsmas ar nejaušu nosaukumu, pieejams tikai SYSTEM; pakalpojumam ir nepieciešams apstiprinājums, pretējā gadījumā bērns tiek atvienots. Ja savienojums tiek pārtraukts bloķēšanas laikā, arī notiek atvienošana.
- Datu mape: izveidota pirmreizējās instalācijas laikā un katras palaišanas laikā tīrīta (citi īpašnieki, savi tiesību iestatījumi, saites). Atjauninājumi: netiek sekot saitēm, ierobežots izmērs, fails bloķēts līdz palaišanai.
- Parakstītiem dokumentiem ir tips (noteikumi, atjauninājums, laiks), un tos nevar apmainīt savā starpā.
- Atbloķēšanas kodi: atslēga katram bērnam, nevis ģimenei; dators saņem tikai savu bērnu atslēgas.
- Serveris: ierīču veidnes tiek pieņemtas tikai kā zināmi teksti ar vienkāršiem rezervētām vietām (iepriekš tās varēja apturēt lapas), datu apjoma ierobežojumi un glabāšanas termiņi ierīču datiem, autentifikatora kodi derīgi tikai vienu reizi, sesijas servera pusē (atvienošanās tiešām beidz tās), nav iespējams secināt par esošajiem kontiem, push paziņojums ģimenei, kad servera operators kādu uzaicina vai izveido pieejas saiti, ierīces autentifikācija pirms datu lasīšanas.
- Regulāri: CodeQL analīze un pārbaude uz neaizsargātām pakotnēm (GitHub Actions, ik nedēļu), Dependabot.

Tāpat īstenots (2026. gada novembris):

- **Izlaides paraksts** ar atslēgu bezsaistē (tikai izstrādātāja datorā); serveris pieņem tikai parakstītas izlaidumus.
- **Šifrēti noslēpumi**: 2FA atslēgas, ārkārtas kodi, ģimenes atslēgas un paraksta atslēgas tiek glabātas tikai
  šifrētā formā; atslēgu kopne ir šifrēta ar galveno atslēgu no `.env` (nav datu mapē).
  Paroles tik un tā tiek glabātas tikai kā neatgriezenisks hash – arī servera operators nevar tās izlasīt.
- **Atkārtota paroles ievadīšana** pirms jaunu ārkārtas kodu ģenerēšanas vai autentifikatora lietotnes atkārtotas konfigurēšanas.
- Superadministrators var atiestatīt **tikai paroli**, **tikai 2FA** vai **abus**. Paroles saite nekad
  neatver kontu pati (2FA joprojām ir nepieciešama); ģimene katru reizi saņem push paziņojumu.
- **Šifrēta nakts dublējums** uz otro NAS (skat. docs/operations.md).

## Zināmie ierobežojumi

- **Fiziska piekļuve ar administratora vai BIOS zināšanām** (palaišana no USB, BIOS pulksteja pārkārtošana) var apiet jebkuru
  programmatūras risinājumu. Tāpēc ir nepieciešams BIOS parole un slepenā administratora parole.
- **Mācību laiks** atpazīst mācību lietotnes pēc programmas nosaukuma un apraksta, bet mācību tīmekļa vietnes – pēc pārlūka
  adrešu joslas. Ja kāds apzināti mainīs spēles programmas aprakstu, to varēs maskēt kā mācību lietotni.
- **Mācību režīms**: PaCo aizver tikai logus ar programmām, kas pieder bērna kontam, kā arī zināmos mūzikas un
  audiogrāmatu atskaņotājus sistemas teknes joslā (infoblokā) un vienu reizi palaižot – visus pārlūkus. Nezināms atskaņotājs, kas
  bez loga turpina darboties fonā, netiks atpazīts. Firefox „tikai mācību vietnes“ režīmu pārņem tikai pēc restarta (ko PaCo
  izsauc, sākoties mācību režīmam). Atsevišķas vietnes PaCo atpazīst pēc adrešu joslas; ja vietne iekšēji pāriet uz citu saturu
  (piem., cits YouTube video), cilne tiek aizvērta.
- **Vairāki datoru vienlaikus bezsaistē**: Katrs dators zina citu datoru lietošanas statistiku tikai līdz pēdējai
  savienojumam.
- **Tīmekļa filtrs** darbojas Edge, Chrome un Firefox. Lai nodrošinātu tīkla mēroga filtru (visām ierīcēm, arī mobilajiem tālruņiem),
  var papildus izmantot DNS filtru, piem., AdGuard Home.
- **Apzināti nebloķēts**, lai dators paliktu lietojams: Uzdevumu pārvaldnieks, Iestatījumi/Vadības panelis, Palaišanas dialoglodziņš un programmas lietotāja mapē (AppLocker/programmatūras ierobežojums bloķētu spēles, piem., Roblox, Minecraft vai Discord). Bērns ar Uzdevumu pārvaldnieku var aizvērt tikai savas programmas, nevis PaCo.
- Instalācijas programma nav parakstīta ar kodu, tāpēc Windows SmartScreen rāda brīdinājumu.

## Drošības nepilnības ziņošana

Lūdzu, neizvietojiet publiski kā problēmu (issue), bet sazinieties tieši ar repozitorija uzturētāju.

<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Saugumo koncepcija

PaCo numato du priešus: **puolėjus iš interneto** (serveris yra viešai pasiekiamas) ir
**vaiką prie kompiuterio** (standartinė „Windows“ paskyra, techniškai smalsus, turi fizinę prieigą prie kompiuterio).

## Serveris

| Priemonė | Įgyvendinimas |
|---|---|
| Perduodamas | Tik HTTPS (savo Kestrel TLS su Let's Encrypt sertifikatu, automatinis perkrovimas atnaujinus), HSTS |
| Prisijungimas | ASP.NET Core Identity, PBKDF2 slaptažodžių maišos, slaptažodis ≥ 12 ženklų |
| 2FA | TOTP (RFC 6238, pvz., „Google Authenticator“), **privaloma** visoms paskyroms, 8 atsarginiai kodai |
| Brutalios jėgos ataka | Paskyros užblokavimas po 5 klaidingų bandymų (15 min.), IP dažnio apribojimas prisijungimo puslapiuose ir įrenginių API |
| Paskyros | Nėra saviregistracijos. Paskyros kuriamos tik per CLI (super administratorius) arba kvietimo nuorodą (7 dienos, vienkartinis). |
| Sesijos | Slapukai `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; Anti-Forgery-Token visiems formoms; „atsijungti visur“ |
| Nuomininkų atskyrimas | Globalus EF-Core užklausų filtras pagal `FamilyId` **kiekvienoje** šeimos lentelėje (numatyta: niekas nematoma), papildomai rašymo apsauga `SaveChanges`, su testais |
| Naršyklės apsauga | Griežta Content-Security-Policy (jokių vidinių skriptų), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Įrenginiai | Atskiras atsitiktinis žetonas kiekvienam įrenginiui (256 bitai), saugomas tik SHA-256 maiša. Susiejimo kodas vienkartinis, galioja 24 val. |
| Konteineris | Veikia ne kaip root, tik skaitymui skirta failų sistema, `no-new-privileges`, visos funkcijos (capabilities) pašalintos |

## Aliarmai, ekrano kopijos, pranešimai

| Tema | Įgyvendinimas |
|---|---|
| Duomenų taupumas | Raktiniai žodžiai tikrinami **kompiuteryje**. Į serverį siunčiami tik sutapimai su maks. 300 ženklų ištrauka, niekada ne visos pokalbių istorijos. Nėra klavišų registravimo programos (keylogger). |
| Ekrano kopijos | Tik esant aiškiam tėvų paspaudimui. Jos yra **šifruojamos** naudojant ASP.NET Data Protection ir saugomos už `wwwroot` ribų, ištrinamos po 7 dienų. Peržiūra galima tik per prisijungusį puslapį su šeimos filtru: svetimas ar atspėtas ID grąžina „nerasta“. |
| ID | Atsitiktiniai GUID (122 bitai). Net žinomas ID nesuteikia prieigos (šeimos filtras, patikrinta). |
| Įkėlimas | Įrenginiai gali įkelti tik atidarytiems savo šeimos užklausoms skirtus failus savo vaikui, tik JPEG formatą, maks. 6 MB. |
| Pranešimai | Savo ntfy serveris: anonimiškai tik skaitymas, siuntimas tik su PaCo žetonu. Kiekvienos šeimos kanalas yra slaptas (128 bitai) ir gali būti keičiamas. iPhone pranešimai per ntfy.sh neturi turinio. |

## Vaiko kompiuteris

| Vaiko ataka | Priešpriemonė |
|---|---|
| Programos uždarymas (Užduočių tvarkyklė) | Paslauga ir seansų agentas veikia kaip **SYSTEM**; standartinė paskyra jų negali uždaryti. Po avarinio sustabdymo paslauga automatiškai paleidžiama iš naujo. |
| Paslaugos sustabdymas / pašalinimas | Reikalingos administratoriaus teisės. Pašalinant programą, tėvai informuojami. Jei kompiuteris visai neprisijungia (pvz., PaCo išjungtas), tėvai po nustatomo dienų skaičiaus (numatyta 7, kiekvienam įrenginiui) gauna push pranešimą, o dar vieną – kai jis vėl prisijungia. Jei kompiuteris yra serverio tinkle, neobligatorinis namų tinklo stebėtojas jau po 15 minučių pastebi, kad kompiuteris įjungtas, bet PaCo tyli. |
| Taisyklių failo redagavimas | Aplankas `C:\ProgramData\PaCo` skaitomas tik SYSTEM/administratoriams. Taisyklės taip pat yra **serverio pasirašytos** (ECDSA P-256); suklastotos arba svetimos taisyklės atmetamos. |
| Įrenginio duomenų kopijavimas | `device.bin` yra šifruotas su DPAPI ir susietas tik su šiuo kompiuteriu. |
| Interneto ryšio nutraukimas | Taisyklės galioja toliau **neprisijungus**. Laikas skaičiuojamas lokaliai ir vėliau persiunčiamas. Neprisijungus **nėra** papildomo laiko, išskyrus tėvų suteiktą aktyvinimo kodą. |
| Laikrodžio / laiko juostos keitimas | Standartinės paskyros negali keisti laikrodžio. Laiko juosta ignoruojama (galioja šeimos laiko juosta). Atstatyti laikrodžiai pranešami; prisijungus naudojamas serverio laikas. |
| Klaidingas serveris (DNS/hosts perkreipimas, savas proxy, „vietininko“ serveris su daugiau laiko) | Ryšys yra TLS su įprasta sertifikato patikra; serverio adresas saugomas `C:\ProgramData\PaCo`, o hosts failą gali keisti tik administratoriai. Be to: taisyklės, papildomas laikas ir atnaujinimai yra pasirašyti **serverio raktu**, išsaugotu susiejimo metu, taip pat **serverio laikas** galioja tik jei jis pasirašytas, susietas su įrenginiu ir kiekvieno užklausos atsitiktiniu skaičiumi (nonce) – klaidingas serveris negali suklastoti nei taisyklių, nei laiko, nei kartoti senų atsakymų. Nepasirašytas laikas atmestas ir pranešama tėvams. |
| Aktyvinimo kodo spėjimas | 100.000 variantų, po 5 klaidingų bandymų eksponentinė užraktas iki 60 min. Kodai galioja tik vienam vaikui, vienai dienai ir tik vieną kartą. |
| Užrakto ekrano apeinimas (Alt+Tab, Win klavišas, Užduočių tvarkyklė) | Užrakto ekranas veikia **atskirame Windows darbalaukyje**. Vaiko programos ten neprieinamos, o stebėtojas akimirksniu grąžina į užrakto ekraną. |
| Seansų agento sabotavimas | Jei užrakto ekrano negalima parodyti, vaikas **atsijungiamas** (fail closed). |
| Saugusis režimas (pvz., Shift + Paleisti iš naujo → Triktys → Paleidimo nustatymai, veikia be administratoriaus slaptažodžio) | Paslauga registruota saugiajam režimui (su ir be tinklo) ir ten taip pat blokuoja – patikrinta testinėje VM. Tėvams pranešama, kad kompiuteris paleistas saugiuoju režimu. |
| Sistemos įrankiai (Registre redaktorius, Komandų eilutė, PowerShell, Skriptų šeimininkai, winget) | Windows vartotojo politikos vaiko paskyroje (kaip grupių politikų redaktoriuje): `DisableRegistryTools`, `DisableCMD` (batch failai toliau veikia), PowerShell skriptai išjungti, Windows Script Host išjungtas, taip pat `DisallowRun` su visomis užblokuotomis programomis – Windows atsisako paleisti ir parodo pranešimą. Tai, kas vis tiek pasileidžia, PaCo uždaro. Kiekvienas įrankis svetainėje gali būti individualiai užblokuotas ir vėl atlaisvintas; tinkama politika taikoma automatiškai. Raktai vaikui yra tik skaitomi; PaCo pašalina būtent savo reikšmes, kai paskyra nebėra vaiko paskyra arba PaCo pašalinamas. |
| Programų diegimas savarankiškai (Microsoft Store, winget) | Store ir winget pagal nutylėjimą užblokuoti (svetainėje galima išjungti kiekvienam vaikui atskirai). Windows politika „Išjungti Store“ veikia tik Enterprise/Education versijose, todėl PaCo pats blokuoja Store programą. |
| Užblokuotos programos pervadinimas | Be to, patikrinamas originalus failo pavadinimas iš Exe versijos informacijos. |
| Kitas naršyklė / Inkognito režimas | Naršyklių politikos Edge, Chrome ir Firefox (blokuojamų sąrašai, SafeSearch, be InPrivate). Galima užblokuoti kitas naršykles. Registro raktai vaikui yra tik skaitomi. |
| Kelios paskyros / Vartotojo keitimas | Kiekviena sesija stebima atskirai. Naujos Windows paskyros pasirodo svetainėje. |

## Saugumo patikrinimas (Lapkritis 2026)

Serverio pentestas (svetainė, paskyros, šeimų atskyrimas, įrenginių sąsaja) ir Windows kliento sukietinimo patikra neatskleidė kritinių spragų; šeimų atskyrimas, CSRF apsauga, XSS apsauga ir saugumo antraštės išlaikė visus testus. Buvo ištaisytos tarp kitko:

- Kliento natyvios bibliotekos išskleidžiamos apsaugotame kataloge `C:\ProgramData\PaCo\bundle`, o ne visuomenei rašomame `C:\Windows\Temp` (anksčiau buvo įmanoma DLL failų perkėlimas į SYSTEM procesą).
- Užraktinis ekranas darbalaukyje su atsitiktiniu pavadinimu, prieinamas tik SYSTEM; tarnyba reikalauja patvirtinimo,
  priešingu atveju vaikas atsijungia. Jei ryšys užrakto metu nutrūksta, taip pat atsijungiama.
- Duomenų katalogas: sukurtas iš naujo pirmo diegimo metu ir valomas kiekvieno paleidimo metu (svetimi savininkai, savo
  teisės, nuorodos). Atnaujinimai: nesekamos nuorodos, apribotas dydis, failas užblokuotas iki paleidimo.
- Pasirašyti dokumentai turi tipą (taisyklės, atnaujinimas, laikas) ir negali būti keičiami tarpusavyje.
- Atrakcijos kodai: raktas kiekvienam vaikui, o ne šeimai; kompiuteris gauna tik savo vaikų raktus.
- Serveris: įrenginių šablonai priimami tik kaip žinomi tekstai su paprastais vietažymikliais (anksčiau jie galėjo
  paralyžiuoti puslapius), kiekybiniai apribojimai ir saugojimo terminai įrenginių duomenims, autentifikatoriaus kodai galioja tik vieną kartą,
  sesijos serverio pusėje (atsijungimas jas iš tikrųjų baigia), jokių išvadų apie egzistuojančias paskyras, pranešimai šeimai,
  kai serverio operatorius pakviečia žmogų arba sukuria prieigos nuorodą, įrenginio autentifikacija prieš duomenų skaitymą.
- Reguliariai: CodeQL analizė ir pažeidžiamų paketų tikrinimas (GitHub Actions, kas savaitę), Dependabot.

Taip pat įgyvendinta (lapkritis 2026):

- **Leidinio parašas** naudojant neprisijungusį raktą (tik kūrėjo kompiuteryje); serveris perima tik pasirašytus leidinius.
- **Šifruotos paslaptys**: 2FA raktai, avariniai kodai, šeimos raktai ir parašo raktai saugomi tik
  šifruota forma; raktų rinkinys šifruotas pagrindiniu raktu iš `.env` (ne duomenų kataloge).
  Slaptažodžiai vis tiek saugomi tik kaip negrįžtama maiša – net serverio operatorius jų negali perskaityti.
- **Pakartotinis slaptažodio įvedimas** prieš naujus avarinius kodus arba autentifikatoriaus programėlės nustatymą iš naujo.
- Superadministratorius gali atstatyti **tik slaptažodį**, **tik 2FA** arba **abu**. Slaptažodžio nuoroda niekada
  neatidaro paskyros vienos (2FA lieka būtina); šeima kiekvieną kartą gauna pranešimą.
- **Šifruota naktinė atsarginė kopija** į antrą NAS (žr. docs/operations.md).

## Žinomi apribojimai

- **Fizinė prieiga su administratoriaus arba BIOS žiniomis** (Paleidimas iš USB, BIOS laikrodžio perkėlimas) gali apeiti bet kokį
  programinės įrangos sprendimą. Todėl būtinas BIOS slaptažodis ir slaptas administratoriaus slaptažodis.
- **Mokymosi laikas** mokymosi programas atpažįsta pagal programos pavadinimą ir aprašą, mokymosi svetaines – pagal naršyklės
  adreso juostą. Kas sąmoningai pakeistų žaidimo programos aprašą, galėtų ją apsimetinėti kaip mokymosi programą.
- **Mokymosi režimas**: PaCo uždarо tik langus turinčias programas, priklausančias vaiko paskyrai, taip pat žinomus muzikos ir
  garso knygų grotuvus sistemos dėkle bei paleidimo metu vieną kartą visas naršykles. Nežinomas grotuvas, grojantis fone be lango,
  nebūtų atpažintas. Firefox „tik mokymosi svetaines“ perima tik po paleidimo iš naujo (ką PaCo inicijuoja
  paleidus mokymosi režimą). Atskiras svetaines PaCo atpažįsta pagal adreso juostą; jei svetainė viduje pereina prie
  kito turinio (pvz., kitas YouTube vaizdo įrašas), skirtukas uždaromas.
- **Keli kompiuteriai neprisijungę vienu metu**: Kiekvienas kompiuteris žino kitų naudojimą tik iki paskutinio kontakto.
- **Tinklo filtras** veikia Edge, Chrome ir Firefox. Norint tinklo lygio filtro (visi įrenginiai, taip pat telefonai), galima
  papildomai naudoti DNS filtrą, pvz., AdGuard Home.
- **Sąmoningai neblokuojama**, kad kompiuteris liktų naudojamas: Užduočių tvarkyklė, Nustatymai/Sistemos valdymo skydelis, Vykdyti dialogo langas ir programos vartotojo kataloge (AppLocker/programinės įrangos apribojimai blokuotų žaidimus, tokius kaip Roblox, Minecraft ar Discord). Vaikas su Užduočių tvarkykle gali užbaigti tik savo programas, ne PaCo.
- Diegimo programa nėra kodo parašu pasirašyta, todėl Windows SmartScreen rodo įspėjimą.

## Saugumo spragos pranešimas

Prašome nepranešti viešai kaip „Issue“, o tiesiogiai susisiekti su saugyklos operatoriumi.

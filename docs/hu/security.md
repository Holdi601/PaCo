<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Biztonsági koncepció

A PaCo két ellenféllel számol: **interneten belüli támadókkal** (a szerver nyilvánosan elérhető) és
**a gyerekekkel a számítógépen** (alapértelmezett Windows-fiók, technikai érdeklődésű, fizikai hozzáféréssel a PC-hez).

## Szerver

| Intézkedés | Megvalósítás |
|---|---|
| Átvitel | Csak HTTPS (saját Kestrel-TLS Let's Encrypt-tanúsítvánnyal, automatikus újratöltés megújításkor), HSTS |
| Bejelentkezés | ASP.NET Core Identity, PBKDF2 jelszóhash-ek, jelszó ≥ 12 karakter |
| 2FA | TOTP (RFC 6238, pl. Google Authenticator), **kötelező** minden fióknál, 8 vészhelyzeti kód |
| Brute-force | Fiókzárolás 5 sikertelen kísérlet után (15 perc), IP-alapú sebességkorlátozás a bejelentkezési oldalakon és az eszköz-API-n |
| Fiókok | Nincs önregisztráció. A fiókok csak CLI-vel (szuperadmin) vagy meghívólinkkel jönnek létre (7 nap, egyszeri használat). |
| Munkamenetek | `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict` sütik; anti-forgery token minden űrlaphoz; „jelentkezzen ki mindenhol” |
| Bérlőelkülönítés | Globális EF Core lekérdezési szűrő a `FamilyId` alapján **minden** családi táblánál (alapértelmezés: semmi nem látható), plusz írásvédelem a `SaveChanges`-ben, tesztekkel |
| Böngészővédelem | Szigorú Content-Security-Policy (nincs inline szkript), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Eszközök | Egyedi véletlenszerű token eszközönként (256 bit), csak a SHA-256 hash-t tároljuk. A párosítási kód egyszeri használatú, 24 óráig érvényes. |
| Konténer | Nem root felhasználóként fut, csak olvasható fájlrendszer, `no-new-privileges`, minden capability eltávolítva |

## Riasztások, képernyőképek, push értesítések

| Téma | Megvalósítás |
|---|---|
| Adatspórolás | A kulcsszavakat **a számítógépen** ellenőrizzük. A szerverre csak maximum 300 karakteres részletet tartalmazó találatok kerülnek, soha nem teljes csevegések. Nincs keylogger. |
| Képernyőképek | Csak a szülők kifejezett kattintására készülnek. Az ASP.NET Data Protection segítségével **titkosítva** tároljuk őket a `wwwroot` mappán kívül, és 7 nap után töröljük. A letöltés csak bejelentkezett oldalon keresztül történik családi szűrővel: idegen vagy kitalált ID esetén „nem található” üzenetet kapunk. |
| ID-k | Véletlenszerű GUID-ok (122 bit). Még egy ismert ID sem ad hozzáférést (családi szűrő, tesztelve). |
| Feltöltés | Az eszközök csak a saját családjuk nyitott kéréseihez tölthetnek fel a saját gyermekük számára, csak JPEG formátumban, max. 6 MB. |
| Push | Saját ntfy-szerver: névtelenül csak olvasás, küldés csak a PaCo tokenjével. A családok témája titkos (128 bit) és forgatható. Az iPhone-i riasztások az ntfy.sh-n keresztül nem tartalmaznak tartalmat. |

## Gyerekek számítógépe

| Támadás a gyermek részéről | Védintézkedés |
|---|---|
| Program bezárása (Feladatkezelő) | A szolgáltatás és a munkamenet-ügynök **SYSTEM** jogosultsággal fut; egy standard fiók nem tudja leállítani őket. Az ütközés után a szolgáltatás automatikusan újraindul. |
| Szolgáltatás leállítása / eltávolítása | Adminisztrátori jogosultság szükséges. Eltávolítás esetén a szülők értesítést kapnak. Ha egy PC egyáltalán nem jelentkezik be (pl. a PaCo ki van kapcsolva), a szülők egy beállítható számú nap elteltével push-értesítést kapnak (alapértelmezett: 7, eszközönként), valamint egy újabbat, amint az ismét elérhetővé válik. Ha a PC a szerver hálózatában van, az opcionális otthoni hálózati őrző már 15 perc alatt észleli, hogy a PC be van kapcsolva, de a PaCo nem kommunikál. |
| Szabályfájl szerkesztése | A `C:\ProgramData\PaCo` mappa csak SYSTEM/adminisztrátorok számára olvasható. A szabályok emellett **a szerver által aláírtak** (ECDSA P-256); a manipulált vagy idegen szabályokat elutasítja. |
| Eszközadatok másolása | A `device.bin` DPAPI-val ehhez a PC-hez kötve titkosított. |
| Internetkapcsolat megszakítása | A szabályok **offline** is érvényben maradnak. Az időt helyileg számolja, és később jelentik. Offline **nincs** extra idő, kivéve, ha a szülők feloldókódot adnak meg. |
| Óra / időzóna átállítása | A standard fiókok nem állíthatják az órát. Az időzónát figyelmen kívül hagyja (a család időzónája érvényes). A visszaállított órákat jelenti; online a szerveridőt használja. |
| Hamis szerver (DNS-/hosts-átirányítás, saját proxy, „helyettesítő szerver” több idővel) | A kapcsolat TLS normális tanúsítványellenőrzéssel; a szervercímet védett helyen tárolja a `C:\ProgramData\PaCo` mappában, a hosts fájl csak adminisztrátorok számára módosítható. Emellett: a szabályok, extra idő és frissítések a párosításkor mentett **szerverkulccsel vannak aláírva**, és a **szerveridő** is csak aláírva számít, az eszközhöz és az adott kérés véletlenszámához (nonce) kötve – egy hamis szerver sem szabályokat, sem időt nem tud meghamisítani, és régi válaszokat nem tud újrahasználni. Az aláíratlan időt eldobja, és jelenti a szülőknek. |
| Feloldókód kitalálása | 100.000 lehetőség, 5 hibás próbálkozás után exponenciális blokkolás maximum 60 percig. A kódok csak egy gyermekre, egy napra és egyszer érvényesek. |
| Zárolt képernyő megkerülése (Alt+Tab, Win-billentyű, Feladatkezelő) | A zárolt képernyő **saját Windows-asztalon** fut. A gyermek programjai onnan nem érhetők el, és egy őrző azonnal visszaállítja a helyes állapotot. |
| Munkamenet-ügynök szabotázs | Ha a zárolt képernyőt nem lehet megjeleníteni, a gyermeket **kijelentkezteti** (fail closed). |
| Biztonságos mód (pl. Shift + Újraindítás → Hibaelhárítás → Indítási beállítások, adminisztrátori jelszó nélkül is működik) | A szolgáltatás regisztrálva van a biztonságos módhoz (hálózattal és hálózat nélkül), és ott is ugyanúgy blokkol – teszt VM-en ellenőrizve. A szülőknek jelenti, hogy a PC biztonságos módban indult el. |
| Rendszereszközök (Registry-szerkesztő, Parancssor, PowerShell, Szkript-hosztok, winget) | Windows-felhasználói házirendek a gyermek fiókjában (ahogy a Csoportszabályzat-szerkesztőben): `DisableRegistryTools`, `DisableCMD` (a kötegelt fájlok futnak tovább), PowerShell-szkriptek letiltva, Windows Script Host letiltva, emellett `DisallowRun` minden blokkolt programmal – a Windows megtagadja az indítást egy üzenettel. Amit mégis elindul, azt a PaCo leállítja. Minden eszköz külön-külön blokkolható és feloldható a weboldalon; a megfelelő házirend automatikusan követi. A kulcsok a gyermek számára csak olvashatók; a PaCo pontosan eltávolítja a saját értékeit, ha a fiók már nem gyermekfiók, vagy ha a PaCo-t eltávolítják. |
| Alkalmazások saját telepítése (Microsoft Store, winget) | A Store és a winget alapértelmezés szerint blokkolva van (a weboldalon gyermekenként kikapcsolható). A „Store letiltása” Windows-házirend csak Enterprise/Education kiadásokban működik, ezért a PaCo maga blokkolja a Store-alkalmazást. |
| Blokkolt program átnevezése | Emellett az exe verzióinformációiból származó eredeti fájlnév is ellenőrzésre kerül. |
| Más böngésző / Inkognitó mód | Böngésző-házirendek Edge, Chrome és Firefox esetén (blokklisták, SafeSearch, nincs InPrivate). Egyéb böngészők is blokkolhatók. A Registry-kulcsok a gyermek számára csak olvashatók. |
| Több fiók / Felhasználóváltás | Minden munkamenetet külön-külön figyel. Az új Windows-fiókok megjelennek a weboldalon. |

## Biztonsági ellenőrzés (2026. november)

A szerver penteste (weboldal, fiókok, családok elkülönítése, eszköz-interfész) és a Windows-ügyfél keményítési ellenőrzése nem talált kritikus sebezhetőségeket; a családok elkülönítése, CSRF-védelem, XSS-védelem és a biztonsági fejlécek minden tesztnek ellenálltak. Többek között javították:

- Az ügyfél natív könyvtárai a védett `C:\ProgramData\PaCo\bundle` mappába kerülnek kibontásra, nem pedig az mindenki által
  írható `C:\Windows\Temp` mappába (korábban lehetséges lett volna DLL-helyettesítés egy SYSTEM-folyamatba).
- Zárolt képernyő egy véletlenszerű nevű asztalon, amelyhez csak a SYSTEM fér hozzá; a szolgáltatás megerősítést kér,
  ellenkező esetben a gyermek ki van jelentkeztetve. Ha a kapcsolat megszakad a zárolás alatt, szintén történik kijelentkeztetés.
- Adatmappa: az első telepítéskor jön létre, és minden indításkor megtisztításra kerül (idegen tulajdonosok, saját
  jogosultságok, parancsikonok). Frissítések: parancsikonok követésének tiltása, méretkorlát, fájl zárolva az indításig.
- Az aláírt dokumentumoknak típusuk van (szabályok, frissítés, idő), és nem cserélhetők fel egymással.
- Feloldó kódok: kulcs gyermekenként, nem családonként; egy PC csak a saját gyermekei kulcsait kapja meg.
- Szerver: az eszközök sablonjait csak ismert szövegként, egyszerű helyettesítőkkel fogadjuk el (korábban lefagyaszthatták
  az oldalakat), mennyiségi korlátok és megőrzési határidők az eszközadatokhoz, az hitelesítő kódok csak egyszer érvényesek,
  munkamenetek szerveroldalon (a kijelentkeztetés valóban befejezi őket), nincs következtetés a létező fiókokra, push
  értesítés a családnak, ha a szerverüzemeltető meghív valakit vagy belépési linket hoz létre, eszköz-hitelesítés az adatok
  olvasása előtt.
- Rendszeresen: CodeQL elemzés és sebezhető csomagok ellenőrzése (GitHub Actions, hetente), Dependabot.

Szintén megvalósítva (2026. november):

- **Kiadás-aláírás** offline kulccsal (csak a fejlesztői PC-n); a szerver csak aláírt kiadásokat fogad el.
- **Titkosított titkok**: A 2FA-kulcsok, vészhelyzeti kódok, család-kulcsok és aláírókulcsok csak titkosítva
  tárolódnak; a kulcstartót a `.env` fájlból származó főkulccsal titkosítjuk (nem az adatmappában).
  A jelszavak egyébként is csak visszafordíthatatlan hash-ként vannak tárolva – még a szerverüzemeltető sem olvashatja el őket.
- **Jelszó újragérelése** új vészhelyzeti kódok vagy az hitelesítő alkalmazás újra beállítása előtt.
- A szuperadmin **csak a jelszót**, **csak a 2FA-t** vagy **mindkettőt** állíthatja vissza. Egy jelszó-link soha nem
  nyitja meg önmagában a fiókot (a 2FA szükséges marad); a család minden alkalommal push-értesítést kap.
- **Titkosított éjszakai biztonsági mentés** egy második NAS-ra (lásd docs/operations.md).

## Ismert korlátok

- **Fizikai hozzáférés rendszergazdai vagy BIOS-ismeretekkel** (USB-ről indítás, BIOS-óra átállítása) bármely
  szoftveres megoldást kikerülheti. Ezért szükséges egy BIOS-jelszó és egy titkos rendszergazdai jelszó.
- A **Tanulási idő** a tanulási alkalmazásokat a programnévből és a programleírásból ismeri fel, a tanulási weboldalakat
  a böngésző címsorából. Aki szándékosan átírja egy játék programleírását, azt álcázhatja tanulási alkalmazásként.
- **Tanulási mód**: A PaCo csak azokat az ablakkal rendelkező programokat zárja be, amelyek a gyermekfiókhoz tartoznak,
  valamint az ismert zene- és hangoskönyv-lejátszókat az értesítési tálcán, és indításkor egyszer minden böngészőt. Egy
  ismeretlen lejátszó, amely ablak nélkül a háttérben folytatja a lejátszást, nem lenne felismerve. A Firefox a „csak tanulási
  oldalak” módot csak újraindítás után veszi át (amelyet a PaCo a tanulási mód indításakor kezdeményez). Az egyes oldalakat
  a PaCo a címsorból ismeri fel; ha egy oldal belsőleg más tartalomra vált (pl. másik YouTube-videó), a lap bezárul.
- **Több PC egyszerre offline**: Minden PC csak az utolsó kapcsolattartásig ismeri a többi használatát.
- A **Webes szűrők** Edge, Chrome és Firefox böngészőkben működnek. Hálózati szintű szűréshez (minden eszköz, beleértve
  a telefonokat is) üzemeltethető egy DNS-szűrő, például az AdGuard Home.
- **Szándékosan nem zárolt**, hogy a PC használható maradjon: Feladatkezelő, Beállítások/Vezérlőpult, Futtatás párbeszédpanel
  és a felhasználói mappában lévő programok (az AppLocker/Szoftverkorlátozás blokkolná az olyan játékokat, mint a Roblox,
  Minecraft vagy Discord). A gyermek a Feladatkezelővel csak a saját programjait zárhatja be, nem a PaCo-t.
- A telepítőprogram nincs kóddal aláírva, ezért a Windows SmartScreen figyelmeztetést jelenít meg.

## Biztonsági hiba jelentése

Kérjük, ne nyilvánosan jelentsd issue-ként, hanem közvetlenül a repository üzemeltetőjének.

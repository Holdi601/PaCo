<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Sigurnosni koncept

PaCo pretpostavlja dva protivnika: **napadače s interneta** (server je javno dostupan) i
**dijete za računalom** (standardni Windows račun, tehnički znatiželjno, fizički pristup računalu).

## Server

| Mjera | Implementacija |
|---|---|
| Prijenos | Samo HTTPS (vlastiti Kestrel-TLS s Let's Encrypt certifikatom, automatsko ponovno učitavanje pri obnovi), HSTS |
| Prijava | ASP.NET Core Identity, PBKDF2 hashovi lozinki, lozinka ≥ 12 znakova |
| 2FA | TOTP (RFC 6238, npr. Google Authenticator), **obavezno** za sve račune, 8 kodova za hitne slučajeve |
| Brute-force | Zaključavanje računa nakon 5 neuspjelih pokušaja (15 min), ograničenje brzine po IP-u na stranicama za prijavu i API uređajima |
| Računi | Nema samoregistracije. Računi se stvaraju samo putem CLI-ja (super-admin) ili pozivnice (7 dana, jednokratno). |
| Sesije | Kolačići `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; Anti-Forgery-Token za sve obrasce; „odjava svugdje“ |
| Odvajanje klijenata | Globalni EF-Core filter upita na `FamilyId` za **svaku** tablicu obitelji (zadano: ništa nije vidljivo), dodatna zaštita od pisanja u `SaveChanges`, s testovima |
| Zaštita preglednika | Stroga Content-Security-Policy (bez inline skripti), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Uređaji | Vlastiti nasumični token po uređaju (256 bita), sprema se samo SHA-256 hash. Kod za uparivanje je jednokratan, valjan 24 h. |
| Kontejner | Radi kao non-root, read-only datotečni sustav, `no-new-privileges`, sve Capabilities uklonjene |

## Alarmi, snimke zaslona, push obavijesti

| Tema | Implementacija |
|---|---|
| Štedljivost podataka | Ključne riječi se provjeravaju **na računalu**. Na server idu samo pogoci s isječkom od max. 300 znakova, nikada cijeli chatovi. Ne postoji keylogger. |
| Snimke zaslona | Samo na izričiti klik roditelja. One se šifriraju pomoću ASP.NET Data Protection i spremaju **izvan** `wwwroot`, te se brišu nakon 7 dana. Preuzimanje ide samo preko prijavljene stranice s filterom obitelji: Strani ili pogođeni ID rezultira „nije pronađeno“. |
| ID-ovi | Nasumični GUID-ovi (122 bita). Čak i poznati ID ne daje pristup (filter obitelji, testirano). |
| Upload | Uređaji mogu uploadati samo za otvorene zahtjeve vlastite obitelji za vlastito dijete, samo JPEG, max. 6 MB. |
| Push | Vlastiti ntfy server: anonimno samo čitanje, slanje samo s PaCo tokenom. Tema po obitelji je tajna (128 bita) i može se rotirati. iPhone alarmi putem ntfy.sh ne sadrže sadržaj. |

## Računalo djeteta

| Napad djeteta | Protumjera |
|---|---|
| Prekid programa (Upravitelj zadataka) | Usluga i agent sesije rade kao **SYSTEM**; standardni račun ih ne može prekinuti. Usluga se automatski ponovno pokreće nakon rušenja. |
| Zaustavljanje / deinstalacija usluge | Zahtijeva administratorske ovlasti. Prilikom deinstalacije roditelji su obaviješteni. Ako se PC uopće ne prijavi (npr. PaCo je isključen), roditelji nakon podešavanja broja dana dobivaju push poruku (zadano 7, po uređaju) i još jednu čim se ponovno pojavi. Ako je PC u mreži poslužitelja, opcionalni nadzornik kućne mreže već nakon 15 minuta prepoznaje da je PC uključen, ali PaCo šuti. |
| Uređivanje datoteke s pravilima | Mapa `C:\ProgramData\PaCo` čitljiva je samo za SYSTEM/administratore. Pravila su dodatno **potpisana od strane poslužitelja** (ECDSA P-256); manipulirana ili tuđa pravila se odbacuju. |
| Kopiranje podataka uređaja | `device.bin` je šifriran pomoću DPAPI i vezan uz ovaj PC. |
| Prekid internetske veze | Pravila vrijede **offline** i dalje. Vrijeme se broji lokalno i naknadno se prijavljuje. Offline ne postoji **dodatno** vrijeme, osim putem koda za otključavanje koji daju roditelji. |
| Promjena sata / vremenske zone | Standardni računi ne smiju postavljati sat. Vremenska zona se ignorira (vrijedi vremenska zona obitelji). Satovi pomaknuti unatrag prijavljuju se; online se koristi vrijeme poslužitelja. |
| Lažni poslužitelj (DNS-/hosts-preusmjeravanje, vlastiti proxy, „server zamjena“ s više vremena) | Veza je TLS s normalnom provjerom certifikata; adresa poslužitelja zaštićena je u `C:\ProgramData\PaCo`, a hosts datoteka promjenjiva je samo za administratore. Dodatno vrijedi: pravila, dodatno vrijeme i ažuriranja **potpisana su ključem poslužitelja** spremljenim pri uparivanju, a i **vrijeme poslužitelja** se računa samo ako je potpisano, vezano uz uređaj i slučajni broj (nonce) odgovarajućeg zahtjeva – lažni poslužitelj ne može krivotvoriti pravila ni vrijeme niti ponoviti stare odgovore. Nepotpisano vrijeme odbacuje se i prijavljuje roditeljima. |
| Pogađanje koda za otključavanje | 100.000 mogućnosti, nakon 5 neuspjelih pokušaja eksponencijalno zaključavanje do 60 min. Kodovi vrijede samo za jedno dijete, jedan dan i jednom. |
| Zaobilaženje zaslona za zaključavanje (Alt+Tab, tipka Win, Upravitelj zadataka) | Zaslon za zaključavanje radi na **vlastitoj Windows radnoj površini**. Programi djeteta tamo nisu dostupni, a nadzornik odmah vraća prikaz. |
| Sabotaža agenta sesije | Ako se zaslon za zaključavanje ne može prikazati, dijete se **odjavljuje** (fail closed). |
| Sigurnosni način rada (npr. Shift + Ponovno pokretanje → Rješavanje problema → Postavke pokretanja, radi bez administratorske lozinke) | Usluga je registrirana za sigurnosni način rada (s i bez mreže) i tamo jednako zaključava – provjereno u testnoj VM. Roditeljima se prijavljuje da je PC pokrenut u sigurnosnom načinu rada. |
| Alati sustava (Uređivač registra, Command Prompt, PowerShell, Skriptni hostovi, winget) | Windows korisničke politike na računu djeteta (kao u Uređivaču grupnih politika): `DisableRegistryTools`, `DisableCMD` (batch datoteke i dalje rade), PowerShell skripte isključene, Windows Script Host isključen, uz `DisallowRun` sa svim blokiranim programima – Windows odbija pokretanje uz poruku. Ono što se ipak pokrene, PaCo zaustavlja. Svaki alat pojedinačno se može blokirati i ponovno odobriti na web stranici; odgovarajuća politika slijedi automatski. Ključevi su djetetu samo čitljivi; PaCo uklanja točno svoje vrijednosti kada račun više nije dječji račun ili kada se PaCo deinstalira. |
| Samostalna instalacija aplikacija (Microsoft Store, winget) | Store i winget standardno su blokirani (na web stranici po djetetu moguće isključiti). Windows politika „Onemogući Store“ djeluje samo u Enterprise/Education izdanjima, stoga PaCo sam blokira Store aplikaciju. |
| Preimenovanje blokiranog programa | Dodatno se provjerava izvorno ime datoteke iz informacijskih podataka o verziji Exe datoteke. |
| Drugi preglednik / Inkognito | Politike preglednika za Edge, Chrome i Firefox (popisi blokada, SafeSearch, bez InPrivate). Drugi preglednici mogu se blokirati. Registry ključevi djetetu su samo čitljivi. |
| Više računa / promjena korisnika | Svaka sesija nadzire se pojedinačno. Novi Windows računi pojavljuju se na web stranici. |

## Sigurnosna provjera (studeni 2026)

Penetracijsko testiranje poslužitelja (web stranica, računi, odvajanje obitelji, sučelje uređaja) i provjera očvršćavanja
Windows klijenta nisu pokazale kritične propuste; odvajanje obitelji, CSRF zaštita, XSS zaštita i sigurnosni zaglavlja
izdržali su sve testove. Ispravljeno je m. n.:

- Klijentske nativne biblioteke raspakiravaju se u zaštićenu mapu `C:\ProgramData\PaCo\bundle` umjesto u svima
  upisivu mapu `C:\Windows\Temp` (prije je bilo moguće ubacivanje DLL datoteka u SYSTEM proces).
- Zaključani zaslon na radnoj površini s nasumičnim imenom, dostupan samo za SYSTEM; usluga zahtijeva potvrdu,
  inače se dijete odjavljuje. Ako veza prekine tijekom zaključavanja, također se odjavljuje.
- Mapa podataka: stvara se pri prvoj instalaciji i čisti se pri svakom pokretanju (strani vlasnici, vlastita
  prava, prečaci). Ažuriranja: ne prati prečace, ograničena veličina, datoteka je zaključana do pokretanja.
- Potpisani dokumenti imaju vrstu (pravila, ažuriranje, vrijeme) i ne mogu se međusobno zamjenjivati.
- Kodovi za otključavanje: ključ po djetetu umjesto po obitelji; jedno računalo dobiva samo ključeve svoje djece.
- Poslužitelj: predlošci uređaja prihvaćaju se samo kao poznati tekstovi s jednostavnim rezerviranim mjestima (prije su mogli
  onesposobiti stranice), ograničenja količine i rokovi čuvanja podataka o uređajima, kodovi autentifikatora vrijede samo jednom,
  sesije na poslužitelju (odjava ih stvarno završava), nema zaključivanja o postojanju računa, push obavijest obitelji
  kada administrator poslužitelja pozove nekoga ili kreira poveznicu za pristup, autentifikacija uređaja prije čitanja podataka.
- Redovito: CodeQL analiza i provjera ranjivih paketa (GitHub Actions, tjedno), Dependabot.

Također implementirano (studeni 2026.):

- **Potpis izdanja** pomoću offline ključa (samo na razvojnom računalu); poslužitelj preuzima samo potpisana izdanja.
- **Enkriptirane tajne**: ključevi za 2FA, hitni kodovi, obiteljski ključevi i ključevi za potpisivanje pohranjeni su samo
  enkriptirano; prsten s ključevima enkriptiran je glavnim ključem iz `.env` (nije u mapi podataka).
  Lozinke su ionako spremljene samo kao nepovratni hash – ni administrator poslužitelja ih ne može pročitati.
- **Ponovno traženje lozinke** prije novih hitnih kodova ili ponovnog postavljanja aplikacije za autentifikaciju.
- Superadministrator može resetirati **samo lozinku**, **samo 2FA** ili **oboje**. Poveznica za lozinku nikada ne otvara
  račun samostalno (2FA ostaje potrebna); obitelj prima push obavijest u svakom slučaju.
- **Enkriptirano noćno sigurnosno kopiranje** na drugi NAS (vidi docs/operations.md).

## Poznata ograničenja

- **Fizički pristup s administratorskim ili BIOS znanjima** (pokretanje s USB-a, pomicanje vremena u BIOS-u) može zaobići
  svako softversko rješenje. Zato su potrebne BIOS lozinka i tajna administratorska lozinka.
- **Vrijeme učenja** prepoznaje aplikacije za učenje po nazivu programa i opisu programa, web stranice za učenje po adresnoj traci
  preglednika. Tko namjerno promijeni opis igre, mogao bi je prikazati kao aplikaciju za učenje.
- **Način učenja**: PaCo zatvara samo programe s prozorom koji pripadaju dječjem računu, poznate glazbene i
  audio-book playere u području obavijesti te pri pokretanju jednom sve preglednike. Nepoznati player koji bez prozora nastavi
  reproducirati u pozadini ne bi bio prepoznat. Firefox primjenjuje „samo stranice za učenje“ tek nakon ponovnog pokretanja (koje PaCo
  pokreće pri startu načina učenja). Pojedinačne stranice PaCo prepoznaje po adresnoj traci; ako se stranica interno promijeni na
  drugi sadržaj (npr. drugi YouTube video), kartica se zatvara.
- **Više računala offline istovremeno**: Svako računalo poznaje korištenje drugih samo do zadnjeg kontakta.
- **Web filteri** djeluju u Edge, Chrome i Firefox preglednicima. Za mrežni filter (svi uređaji, uključujući mobitele) može se
  dodatno koristiti DNS filter kao što je AdGuard Home.
- **Namjerno nije blokirano**, kako bi računalo ostalo upotrebljivo: Upravitelj zadataka, Postavke/Nadzorna ploča, Dijalog Pokreni i programi u korisničkoj mapi (AppLocker/Ograničenja softvera blokirala bi igre kao što su Roblox, Minecraft ili Discord). Dijete može pomoću Upravitelja zadataka zatvoriti samo vlastite programe, ne i PaCo.
- Instalacijski program nije potpisan kodom, stoga Windows SmartScreen prikazuje upozorenje.

## Prijavljivanje sigurnosnih propusta

Molimo da ne prijavljujete javno kao issue, već izravno administratoru repozitorija.

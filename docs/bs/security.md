<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Sigurnosni koncept

PaCo pretpostavlja dva protivnika: **napadače iz interneta** (server je javno dostupan) i
**dijete za računarom** (standardni Windows nalog, tehnički znatiželjno, fizički pristup računaru).

## Server

| Mjera | Implementacija |
|---|---|
| Transport | Samo HTTPS (vlastiti Kestrel-TLS sa Let's Encrypt certifikatom, automatsko ponovno učitavanje pri obnovi), HSTS |
| Prijava | ASP.NET Core Identity, PBKDF2 hashovi lozinki, lozinka ≥ 12 znakova |
| 2FA | TOTP (RFC 6238, npr. Google Authenticator), **obavezno** za sve naloge, 8 kodova za hitne slučajeve |
| Brute-Force | Zaključavanje naloga nakon 5 neuspjelih pokušaja (15 min), ograničenje brzine po IP adresi na stranicama za prijavu i uređajima API |
| Nalozi | Bez samoregistracije. Nalozi se stvaraju samo putem CLI-ja (super-admin) ili pozivnice (7 dana, jednokratno). |
| Sesije | Kolačići `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; Anti-Forgery-Token za sve obrasce; „odjava svuda“ |
| Odvajanje stanara | Globalni EF-Core filter upita na `FamilyId` za **svaku** porodičnu tabelu (standardno: ništa nije vidljivo), dodatna zaštita od pisanja u `SaveChanges`, uz testove |
| Zaštita preglednika | Stroga Content-Security-Policy (bez inline skripti), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Uređaji | Vlastiti nasumični token po uređaju (256 bita), sprema se samo SHA-256 hash. Kod za uparivanje je jednokratan, važi 24 h. |
| Kontejner | Radi kao non-root, read-only datotečni sistem, `no-new-privileges`, sve Capabilities su uklonjene |

## Alarmi, snimke ekrana, Push

| Tema | Implementacija |
|---|---|
| Štednja podataka | Ključne riječi se provjeravaju **na računaru**. Na server idu samo pogoci s izrezom od max. 300 znakova, nikada cijeli chatovi. Ne postoji keylogger. |
| Snimke ekrana | Samo na eksplicitan klik roditelja. One se šifriraju pomoću ASP.NET Data Protection i spremaju **izvan** `wwwroot` te brišu nakon 7 dana. Preuzimanje ide samo preko prijavljene stranice s porodičnim filterom: Strani ili pogođeni ID rezultira „nije pronađeno“. |
| IDs | Nasumični GUID-ovi (122 bita). Čak i poznati ID ne daje pristup (porodični filter, testirano). |
| Upload | Uređaji mogu uploadati samo otvorene zahtjeve vlastite obitelji za vlastito dijete, samo JPEG, max. 6 MB. |
| Push | Vlastiti ntfy server: anonimno samo čitanje, slanje samo s PaCo tokenom. Tema po obitelji je tajna (128 bita) i može se rotirati. iPhone alarmi putem ntfy.sh ne sadrže sadržaj. |

## Računar za djecu

| Napad djeteta | Protumjera |
|---|---|
| Prekid programa (Upravitelj zadataka) | Usluga i agent sesije rade kao **SYSTEM**; standardni račun ih ne može prekinuti. Usluga se automatski ponovno pokreće nakon rušenja. |
| Zaustavljanje / deinstalacija usluge | Zahtijeva administratorske ovlasti. Prilikom deinstalacije roditelji su obaviješteni. Ako se PC uopće ne prijavljuje (npr. PaCo je isključen), roditelji nakon podešavanja broja dana dobivaju push poruku (zadano 7, po uređaju), a još jednu čim se ponovno pojavi. Ako je PC na mreži poslužitelja, opcionalni nadzornik u kućnoj mreži već nakon 15 minuta prepoznaje da je PC uključen, ali PaCo šuti. |
| Uređivanje datoteke s pravilima | Mapa `C:\ProgramData\PaCo` čitljiva je samo za SYSTEM/administratore. Pravila su dodatno **potpisana od strane poslužitelja** (ECDSA P-256); manipulirana ili tuđa pravila se odbijaju. |
| Kopiranje podataka uređaja | `device.bin` je šifriran pomoću DPAPI i vezan uz ovaj PC. |
| Prekid internetske veze | Pravila vrijede **offline** i dalje. Vrijeme se broji lokalno i naknadno se prijavljuje. Offline ne postoji **dodatno** vrijeme, osim putem koda za otključavanje koji daju roditelji. |
| Podešavanje sata / vremenske zone | Standardni računi ne smiju podešavati sat. Vremenska zona se ignorira (vrijedi vremenska zona obitelji). Satovi pomaknuti unatrag prijavljuju se; online se koristi vrijeme poslužitelja. |
| Lažni poslužitelj (DNS-/hosts-preusmjeravanje, vlastiti proxy, „server zamjena“ s više vremena) | Veza je TLS s normalnom provjerom certifikata; adresa poslužitelja zaštićena je u `C:\ProgramData\PaCo`, a hosts datoteka promjenjiva je samo za administratore. Dodatno vrijedi: pravila, dodatno vrijeme i ažuriranja **potpisana su ključem poslužitelja** spremljenim pri uparivanju, a i **vrijeme poslužitelja** se računa samo ako je potpisano, vezano uz uređaj i slučajni broj (Nonce) odgovarajućeg zahtjeva – lažni poslužitelj ne može krivotvoriti ni pravila ni vrijeme niti ponoviti stare odgovore. Nepotpisano vrijeme odbacuje se i prijavljuje roditeljima. |
| Pogađanje koda za otključavanje | 100.000 mogućnosti, nakon 5 neuspjelih pokušaja eksponencijalno zaključavanje do 60 min. Kodovi vrijede samo za jedno dijete, jedan dan i jednom. |
| Zaobilaženje zaslona za zaključavanje (Alt+Tab, tipka Win, Upravitelj zadataka) | Zaslon za zaključavanje radi na **vlastitoj Windows radnoj površini**. Programi djeteta tamo nisu dostupni, a nadzornik odmah vraća prikaz. |
| Sabotaža agenta sesije | Ako se zaslon za zaključavanje ne može prikazati, dijete se **odjavljuje** (fail closed). |
| Sigurnosni način rada (npr. Shift + Ponovno pokretanje → Rješavanje problema → Postavke pokretanja, radi bez administratorske lozinke) | Usluga je registrirana za sigurnosni način rada (s i bez mreže) i tamo jednako zaključava – provjereno u testnoj VM. Roditeljima se prijavljuje da je PC pokrenut u sigurnosnom načinu rada. |
| Alati sustava (Uređivač registra, naredbeni redak, PowerShell, hostovi skripti, winget) | Windows korisničke politike na računu djeteta (kao u Uređivaču grupnih politika): `DisableRegistryTools`, `DisableCMD` (batch datoteke i dalje rade), PowerShell skripte isključene, Windows Script Host isključen, uz `DisallowRun` sa svim blokiranim programima – Windows odbija pokretanje uz poruku. Ono što se ipak pokrene, PaCo zaustavlja. Svaki alat može se pojedinačno blokirati i ponovno otključati na web stranici; odgovarajuća politika slijedi automatski. Ključevi su za dijete samo čitljivi; PaCo uklanja točno svoje vrijednosti kada račun više nije dječji račun ili kada se PaCo deinstalira. |
| Samostalna instalacija aplikacija (Microsoft Store, winget) | Store i winget standardno su blokirani (na web stranici po djetetu moguće isključiti). Windows politika „Onemogući Store“ djeluje samo u Enterprise/Education izdanjima, zato PaCo sam blokira Store aplikaciju. |
| Preimenovanje blokiranog programa | Dodatno se provjerava izvorno ime datoteke iz informacijskih podataka o verziji Exe datoteke. |
| Drugi preglednik / Inkognito | Politike preglednika za Edge, Chrome i Firefox (popisi blokada, SafeSearch, bez InPrivate). Drugi preglednici mogu se blokirati. Registry ključevi su za dijete samo čitljivi. |
| Više računa / Promjena korisnika | Svaka sesija nadzire se pojedinačno. Novi Windows računi pojavljuju se na web stranici. |

## Sigurnosna provjera (studeni 2026)

Pentest poslužitelja (web stranica, računi, odvajanje obitelji, sučelje uređaja) i provjera očvršćavanja
Windows klijenta nisu pokazale kritične propuste; odvajanje obitelji, CSRF zaštita, XSS zaštita i sigurnosni zaglavlja
izdržali su sve testove. Ispravljeno je između ostalog:

- Native biblioteke klijenta raspakiravaju se u zaštićenu mapu `C:\ProgramData\PaCo\bundle` umjesto u svima
  upisivu mapu `C:\Windows\Temp` (ranije je bilo moguće ubacivanje DLL datoteka u SYSTEM proces).
- Zaključani ekran na desktopu sa slučajnim imenom, dostupan samo za SYSTEM; servis traži potvrdu,
  inače se korisnik odjavljuje. Ako veza pukne tokom zaključavanja, korisnik se također odjavljuje.
- Mapa podataka: kreira se pri prvoj instalaciji i čisti se pri svakom pokretanju (strani vlasnici, vlastita
  prava, prečice). Ažuriranja: praćenje prečica je onemogućeno, veličina ograničena, datoteka zaključana do pokretanja.
- Potpisani dokumenti imaju tip (pravila, ažuriranje, vrijeme) i ne mogu se međusobno zamjenjivati.
- Kodovi za otključavanje: ključ po djetetu umjesto po porodici; jedan PC prima samo ključeve svoje djece.
- Server: šabloni uređaja prihvaćaju se samo kao poznati tekstovi sa jednostavnim rezerviranim mjestima (ranije su mogli
  srušiti stranice), ograničenja količine i rokovi čuvanja podataka o uređajima, kodovi autentifikatora vrijede samo jednom,
  sesije se vode na serveru (odjava ih zaista završava), nema zaključivanja o postojanju računa, push obavijest porodici
  kada operator servera pozove nekoga ili kreira link za pristup, autentifikacija uređaja prije čitanja podataka.
- Redovito: CodeQL analiza i provjera ranjivih paketa (GitHub Actions, sedmično), Dependabot.

Također implementirano (novembar 2026):

- **Potpis izdanja** pomoću offline ključa (samo na PC-u developera); server preuzima samo potpisana izdanja.
- **Enkriptovane tajne**: ključevi za 2FA, hitni kodovi, ključevi porodice i ključevi za potpisivanje nalaze se samo
  enkriptovano; prsten ključeva je enkriptovan master ključem iz `.env` (nije u mapi podataka).
  Lozinke su ionako spremljene samo kao nepovratni hash – ni operator servera ne može da ih pročita.
- **Ponovno traženje lozinke** prije novih hitnih kodova ili ponovnog podešavanja aplikacije za autentifikaciju.
- Super-admin može resetovati **samo lozinku**, **samo 2FA** ili **oboje**. Link za lozinku nikada sam ne otvara
  nalog (2FA ostaje obavezna); porodica dobija push obavijest u svakom slučaju.
- **Enkriptovana noćna sigurnosna kopija** na drugi NAS (vidi docs/operations.md).

## Poznata ograničenja

- **Fizički pristup sa admin ili BIOS znanjem** (pokretanje s USB-a, pomicanje vremena u BIOS-u) može zaobići svako
  softversko rješenje. Zato su potrebni lozinka za BIOS i tajna admin lozinka.
- **Vrijeme učenja** prepoznaje aplikacije za učenje po nazivu programa i opisu programa, web stranice za učenje po
  adresnoj traci preglednika. Onaj ko namjerno promijeni opis igre mogao bi je prikazati kao aplikaciju za učenje.
- **Način učenja**: PaCo zatvara samo programe sa prozorom koji pripadaju dječjem nalogu, poznate muzičke i
  audio-book plejere u sistemskoj traci i pri pokretanju jednom sve preglednike. Nepoznati plejer koji nastavlja
  reprodukciju u pozadini bez prozora ne bi bio prepoznat. Firefox primjenjuje „samo stranice za učenje“ tek nakon
  ponovnog pokretanja (koje PaCo inicira pri startu načina učenja). Pojedinačne stranice PaCo prepoznaje po adresnoj traci;
  ako se stranica interno promijeni na drugi sadržaj (npr. drugi YouTube video), tab se zatvara.
- **Više PC-ova offline istovremeno**: Svaki PC zna korištenje drugih samo do posljednjeg kontakta.
- **Web filteri** rade u Edgeu, Chromeu i Firefoxu. Za mrežni filter (svi uređaji, uključujući telefone) može se
  dodatno koristiti DNS filter poput AdGuard Home-a.
- **Namjerno ne blokirano**, kako bi PC ostao upotrebljiv: Task Manager, Postavke/Kontrolna tabla, Dijalog za pokretanje i programi u korisničkoj mapi (AppLocker/Ograničenje softvera bi blokirao igre kao Roblox, Minecraft ili Discord). Dijete može putem Task Managera zatvoriti samo svoje programe, ne i PaCo.
- Instalacijski program nije potpisan kodom, zato Windows SmartScreen prikazuje upozorenje.

## Prijavljivanje sigurnosnih propusta

Molim vas da ih ne prijavljujete javno kao issue, već direktno operatoru repozitorija.

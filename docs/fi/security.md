<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Turvakäsite

PaCo olettaa kaksi vastustajaa: **hyökkääjät internetistä** (palvelin on julkisesti saavutettavissa) ja
**lapsen tietokoneella** (tavallinen Windows-tili, teknisesti utelias, fyysinen pääsy tietokoneeseen).

## Palvelin

| Toimenpide | Toteutus |
|---|---|
| Siirto | Vain HTTPS (oma Kestrel-TLS Let's Encrypt -varmenteella, automaattinen lataus uudistuksen yhteydessä), HSTS |
| Kirjautuminen | ASP.NET Core Identity, PBKDF2-salasanahashit, salasana ≥ 12 merkkiä |
| 2FA | TOTP (RFC 6238, esim. Google Authenticator), **pakollinen** kaikille tileille, 8 hätäkoodia |
| Brute-force | Tilin lukitus 5 virheellisen yrityksen jälkeen (15 min), IP-nopeusrajoitus kirjautumissivuilla ja laite-API:ssa |
| Tilit | Ei itserekisteröintiä. Tilien luonti vain CLI:n kautta (pääylläpitäjä) tai kutsulinkillä (7 päivää, kertakäyttöinen). |
| Istunnot | Evästeet `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; Anti-Forgery-token kaikissa lomakkeissa; "kirjaudu ulos kaikkialta" |
| Vuokraajien erottelu | Globaali EF Core -kyselysuodatin `FamilyId`-kentän perusteella **jokaisessa** perhetaulussa (oletus: ei mitään näkyvissä), lisäksi kirjoitussuojaus kohdassa `SaveChanges`, testattuna |
| Selainsuojaus | Tiukka Content-Security-Policy (ei inline-skriptejä), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Laitteet | Oma satunnainen token jokaiselle laitteelle (256 bittiä), vain SHA-256-hash tallennetaan. Paritus­koodi kertakäyttöinen, voimassa 24 h. |
| Kontti | Suorittaa ei-root-käyttäjänä, read-only-tiedostojärjestelmä, `no-new-privileges`, kaikki capabilityt poistettu |

## Hälytykset, näyttökuvat, push-ilmoitukset

| Aihe | Toteutus |
|---|---|
| Datan säästäväisyys | Avainsanoja tarkistetaan **tietokoneella**. Palvelimelle lähetetään vain osumat, joissa on enintään 300 merkin poiminta, ei koskaan koko keskusteluja. Keyloggeria ei ole. |
| Näyttökuvat | Vain vanhempien nimenomaisesta klikkauksesta. Ne tallennetaan **salattuna** ASP.NET Data Protectionin avulla `wwwroot`-hakemiston ulkopuolelle ja poistetaan 7 päivän kuluttua. Hakeminen tapahtuu vain kirjautuneella sivulla perhesuodattimen kautta: Vieras tai arvattu ID antaa tuloksen "ei löytynyt". |
| ID:t | Satunnaiset GUID:t (122 bittiä). Edes tunnettu ID ei anna pääsyä (perhesuodatin, testattu). |
| Lataus | Laitteet voivat ladata vain oman perheen avoimiin pyyntöihin omaa lastaan varten, vain JPEG, enintään 6 MB. |
| Push | Oma ntfy-palvelin: anonyymisti vain lukeminen, lähettäminen vain PaCon tokenilla. Perhekohtainen aihe on salainen (128 bittiä) ja sitä voidaan vaihtaa. iPhone-hälytykset ntfy.sh:n kautta eivät sisällä sisältöä. |

## Lasten tietokone

| Hyökkäys lapsen toimesta | Vastatoimi |
|---|---|
| Ohjelman lopettaminen (Tehtävienhallinta) | Palvelu ja istunnon agentti toimivat **SYSTEM**-oikeuksin; tavallinen käyttäjätili ei voi lopettaa niitä. Palvelu käynnistyy automaattisesti uudelleen kaatumisen jälkeen. |
| Palvelun pysäyttäminen / poisto | Vaatii järjestelmänvalvojan oikeudet. Poiston yhteydessä vanhemmat saavat ilmoituksen. Jos tietokone ei ole lainkaan yhteydessä (esim. PaCo on sammutettu), vanhemmat saavat push-ilmoituksen asetettujen päivien jälkeen (oletus 7, per laite) ja toisen ilmoituksen, kun se on jälleen paikalla. Jos tietokone on palvelimen verkossa, kodin verkon valvonta havaitsee jo 15 minuutissa, että tietokone on päällä mutta PaCo ei lähetä tietoja. |
| Sääntötiedoston muokkaaminen | Kansio `C:\ProgramData\PaCo` on luettavissa vain SYSTEM- ja järjestelmänvalvojatiliöille. Säännöt ovat lisäksi **palvelimen allekirjoittamia** (ECDSA P-256); manipuloidut tai ulkopuoliset säännöt hylätään. |
| Laitetietojen kopiointi | `device.bin` on salattu DPAPI:lla ja sidottu tähän tietokoneeseen. |
| Internet-yhteyden katkaiseminen | Säännöt ovat voimassa **offline**-tilassa edelleen. Aikaa lasketaan paikallisesti ja raportoidaan myöhemmin. Offline-tilassa ei ole **mitään** lisäaikaa, paitsi vanhempien antaman vapautuskoodin kautta. |
| Kellon / aikavyöhykkeen muuttaminen | Tavalliset käyttäjätilit eivät saa asettaa kelloa. Aikavyöhyke ohitetaan (perheen aikavyöhyke on voimassa). Taaksepäin siirretyt kellot ilmoitetaan; online-tilassa käytetään palvelimen aikaa. |
| Väärä palvelin (DNS-/hosts-uudelleenohjaus, oma välityspalvelin, "paikkamerkkipalvelin" lisäajalla) | Yhteys käyttää TLS:ää normaalin varmenteen tarkistuksen kanssa; palvelinosoite on suojattuna sijainnissa `C:\ProgramData\PaCo`, ja hosts-tiedostoa voi muuttaa vain järjestelmänvalvoja. Lisäksi: säännöt, lisäaika ja päivitykset ovat **allekirjoitettu palvelimen avaimella**, joka tallennettiin pariliitoksen yhteydessä, ja myös **palvelimen aika** on voimassa vain allekirjoitettuna, sidottuna laitteeseen ja kunkin pyynnön satunnaiseen lukuun (nonce) – väärä palvelin ei voi väärentää sääntöjä tai aikaa eikä toistaa vanhoja vastauksia. Allekirjoittamaton aika hylätään ja ilmoitetaan vanhemmille. |
| Vapautuskoodin arvailu | 100.000 vaihtoehtoa, eksponentiaalinen esto enintään 60 minuuttiin 5 virheellisen yrityksen jälkeen. Koodit ovat voimassa vain yhdelle lapselle, yhtenä päivänä ja kerran. |
| Lukitusnäytön ohittaminen (Alt+Tab, Win-näppäin, Tehtävienhallinta) | Lukitusnäyttö toimii **omalla Windows-työpöydällään**. Lapsen ohjelmat eivät ole siellä saavutettavissa, ja valvonta palauttaa näytön välittömästi. |
| Istunnon agentin sabotointi | Jos lukitusnäyttöä ei voida näyttää, lapsi **kirjaudutaan ulos** (fail closed). |
| Turvatila (esim. Shift + Käynnistä uudelleen → Vianmääritys → Käynnistysasetukset, onnistuu ilman järjestelmänvalvojan salasanaa) | Palvelu on rekisteröity turvatilaa varten (sekä verkolla että ilman verkkoa) ja lukitsee siellä samalla tavalla – testattu VM-ympäristössä. Vanhemmille ilmoitetaan, että tietokone käynnistettiin turvatilassa. |
| Järjestelmätyökalut (Rekisterieditori, Komentorivi, PowerShell, Skripti-isännät, winget) | Windowsin käyttäjäkäytännöt lapsen tilillä (kuten ryhmäkäytäntöeditorissa): `DisableRegistryTools`, `DisableCMD` (batch-tiedostot toimivat edelleen), PowerShell-skriptit pois päältä, Windows Script Host pois päältä, sekä `DisallowRun` kaikkien estettyjen ohjelmien kanssa – Windows kieltää käynnistyksen ilmoituksella. PaCo lopettaa sen, mikä silti käynnistyy. Jokainen työkalu voidaan erikseen estää ja vapauttaa verkkosivustolla; vastaava käytäntö seuraa automaattisesti. Avaimet ovat lapselle vain luettavissa; PaCo poistaa juuri omat arvonsa, kun tili ei enää ole lasten tili tai kun PaCo poistetaan. |
| Sovellusten asentaminen itse (Microsoft Store, winget) | Store ja winget ovat oletuksena estettyjä (voidaan kytkeä pois päältä per lapsi verkkosivustolla). Windowsin käytäntö "Store pois päältä" toimii vain Enterprise/Education-versioissa, joten PaCo estää Store-sovelluksen itse. |
| Estetyn ohjelman nimeäminen uudelleen | Lisäksi alkuperäinen tiedostonimi tarkistetaan Exe-tiedoston versiotiedoista. |
| Toisen selaimen / inkognito-tilan käyttö | Selaimen käytännöt Edge, Chrome ja Firefox (estolistat, SafeSearch, ei InPrivate). Muita selaimia voidaan estää. Rekisteriavaimet ovat lapselle vain luettavissa. |
| Useat tilit / käyttäjän vaihto | Jokainen istunto valvotaan erikseen. Uudet Windows-tilit näkyvät verkkosivustolla. |

## Turvallisuustarkastus (marraskuu 2026)

Palvelimen pentest (verkkosivusto, tilit, perheiden erottaminen, laiterajapinta) ja Windows-asiakkaan kovetustarkastus eivät paljastaneet kriittisiä aukkoja; perheiden erottaminen, CSRF-suojaus, XSS-suojaus ja turvallisuusotsikot kestivät kaikki testit. Korjattuja asioita olivat muun muassa:

- Asiakkaan natiivikirjastot puretaan suojattuun kansioon `C:\ProgramData\PaCo\bundle` eikä kaikkien
  kirjoitettavissa olevaan hakemistoon `C:\Windows\Temp` (aiemmin DLL-hijack SYSTEM-prosessiin olisi voinut olla mahdollinen).
- Lukitusnäyttö työpöydällä, jolla on satunnainen nimi ja joka on vain SYSTEM-käyttäjän käytettävissä; palvelu vaatii
  vahvistuksen, muuten lapsi kirjataan ulos. Jos yhteys katkeaa lukituksen aikana, lapsi kirjataan myös ulos.
- Tietokansio: luodaan uudelleen asennuksen yhteydessä ja siivotaan jokaisen käynnistyksen yhteydessä (vieraiden omistajien
  poisto, omat oikeudet, pikakuvakkeet). Päivitykset: ei pikakuvakkeiden seuraamista, rajoitettu koko, tiedosto lukittu
  käynnistykseen asti.
- Allekirjoitetuilla dokumenteilla on tyyppi (säännöt, päivitys, aika) eikä niitä voi vaihtaa keskenään.
- Vapautuskoodit: avain per lapsi perhekohtaisen sijaan; tietokone saa vain omien lastensa avaimet.
- Palvelin: laitepohjat hyväksytään vain tunnettuna tekstinä, jossa on yksinkertaisia paikkamerkkejä (aiemmin ne
  saattoivat kaataa sivuja), määrärajoitukset ja säilytysajat laitetiedoille, todennuskoodit voimassa vain kerran,
  istunnot palvelimella (uloskirjautuminen lopettaa ne todella), ei päätelmiä olemassa olevista tileistä, push-ilmoitus
  perheelle, kun palvelimen ylläpitäjä kutsuu jonkun tai luo kirjautumislinkin, laitevarmennus ennen tietojen lukemista.
- Säännöllisesti: CodeQL-analyysi ja haavoittuvien pakettien tarkistus (GitHub Actions, viikoittain), Dependabot.

Myös toteutettu (marraskuu 2026):

- **Julkaisun allekirjoitus** offline-avaimella (vain kehittäjän tietokoneella); palvelin hyväksyy vain allekirjoitetut julkaisut.
- **Salattu salainen tieto**: 2FA-avaimet, hätäkoodit, perheavaimet ja allekirjoitusavaimet ovat vain
  salattuja; avainnippu on salattu `.env`-tiedoston pääavaimella (ei datakansion sisällä).
  Salasanat tallennetaan joka tapauksessa vain peruuttamattomana tiivisteenä – myös palvelimen ylläpitäjä ei voi lukea niitä.
- **Salasanan uudelleen kysyminen** ennen uusia hätäkoodeja tai todennussovelluksen uudelleen asennusta.
- Pääylläpitäjä voi nollata **vain salasanan**, **vain 2FA:n** tai **molemmat**. Salasanalinkki ei koskaan avaa tiliä yksinään (2FA vaaditaan edelleen); perhe saa kussakin tapauksessa push-ilmoituksen.
- **Salattu yöllinen varmuuskopiointi** toiseen NAS-laitteeseen (katso docs/operations.md).

## Tunnetut rajoitukset

- **Fyysinen pääsy järjestelmänvalvojan tai BIOS-taitojen avulla** (käynnistys USB:ltä, BIOS-kellon siirtäminen eteenpäin) voi kiertää minkä tahansa
  ohjelmistoratkaisun. Siksi BIOS-salasana ja salainen järjestelmänvalvojan salasana ovat välttämättömiä.
- **Oppimisaika** tunnistaa oppimissovellukset ohjelman nimen ja kuvauksen perusteella, oppimissivustot selaimen
  osoiteriviltä. Jos pelin kuvausta muokataan tarkoituksellisesti, se voidaan naamioita oppimissovellukseksi.
- **Oppimistila**: PaCo sulkee vain ikkunalliset ohjelmat, jotka kuuluvat lapsitiliin, sekä tunnetut musiikki- ja
  äänikirjatoistimet ilmoitusalueella ja käynnistyksen yhteydessä kaikki selaimet. Tuntematon taustalla ilman
  ikkunaa toistava soitin ei tule tunnistetuksi. Firefox ottaa "vain oppimissivut" -tilan käyttöön vasta uudelleenkäynnistyksen
  jälkeen (minkä PaCo käynnistää oppimistilan alkaessa). Yksittäiset sivut tunnistetaan osoiteriviltä; jos sivu vaihtaa
  sisällöltään toiseen (esim. toinen YouTube-video), välilehti suljetaan.
- **Useat tietokoneet offline-tilassa samanaikaisesti**: Jokainen tietokone tuntee muiden käytön vain viimeiseen
  yhteyteen asti.
- **Web-suodatus** toimii Edge-, Chrome- ja Firefox-selaimissa. Verkkojen laajuisen suodattimen (kaikki laitteet,
  myös matkapuhelimet) saamiseksi voidaan käyttää lisäksi DNS-suodatinta kuten AdGuard Homea.
- **Tarkoituksellisesti ei estetty**, jotta tietokone pysyy käyttökelpoisena: Tehtävienhallinta, Asetukset/Ohjauspaneeli,
  Suorita-valintaikkuna ja käyttäjäkansion ohjelmat (AppLocker/ohjelmistorajoitus estäisi pelit kuten Roblox, Minecraft
  tai Discord). Lapsi voi Tehtävienhallinnalla lopettaa vain omat ohjelmansa, ei PaCoa.
- Asennusohjelmaa ei ole koodinimettu, joten Windows SmartScreen näyttää varoituksen.

## Turvallisuusaukon ilmoittaminen

Älä julkaise tätä julkisena ongelmana, vaan ota yhteyttä suoraan repositorion ylläpitäjään.

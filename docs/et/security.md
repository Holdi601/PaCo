<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Turvakontseptsioon

PaCo eeldab kahte vastast: **ründajad internetist** (server on avalikult kättesaadav) ja
**laps arvutis** (standardne Windowsi konto, tehniliselt uudishimulik, füüsiline ligipääs arvutile).

## Server

| Meede | Rakendus |
|---|---|
| Transport | Ainult HTTPS (oma Kestrel-TLS Let's Encrypti sertifikaadiga, automaatne laadimine uuendamisel), HSTS |
| Sisselogimine | ASP.NET Core Identity, PBKDF2 parooliräsid, parool ≥ 12 tähemärki |
| 2FA | TOTP (RFC 6238, nt Google Authenticator), **kohustuslik** kõigile kontodele, 8 hädaolukorra koodi |
| Brute-force | Konto lukustamine pärast 5 ebaõnnestunud katset (15 min), IP kiirusepiirang sisselogimislehtedel ja seadme API-l |
| Kontod | Ise-registreerimine pole lubatud. Kontod luuakse ainult CLI kaudu (superadmin) või kutselingiga (7 päeva, ühekordne). |
| Sessioonid | Küpsised `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; Anti-Forgery-Token kõigis vormides; „logi kõikjalt välja“ |
| Klientide eraldamine | Globaalne EF Core päringufilter veerulele `FamilyId` **igas** perekonna tabelis (vaikimisi: midagi pole nähtav), lisaks kirjutuskaitse funktsioonis `SaveChanges`, testidega |
| Brauseri kaitse | Range Content-Security-Policy (pole inline-skripte), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Seadmed | Iga seadme jaoks oma juhuslik token (256 bitti), salvestatakse ainult SHA-256 räsi. Sidestuskood on ühekordne, kehtiv 24 h. |
| Konteiner | Jookseb mitte-root kasutajana, lugemisõigusega failisüsteem, `no-new-privileges`, kõik Capabilities eemaldatud |

## Hoiatused, ekraanipildid, push-teavitused

| Teema | Rakendus |
|---|---|
| Andmete kokkuhoid | Võtmesõnu kontrollitakse **arvutis**. Serverisse saadetakse ainult tabamused maksimaalselt 300 tähemärgi pikkuse lõiguga, mitte kunagi terved vestlused. Keyloggerit pole. |
| Ekraanipildid | Ainult vanemate selgesõnalisel klõpsul. Need krüpteeritakse ASP.NET Data Protectioniga ja salvestatakse väljaspool `wwwroot` kausta, kustutatakse 7 päeva pärast. Hõive toimub ainult registreeritud lehe kaudu perekonna filtriga: võõras või ära arvatud ID annab tulemuseks „ei leitud“. |
| ID-d | Juhuslikud GUID-id (122 bitti). Isegi teadaolev ID ei anna ligipääsu (perekonna filter, testitud). |
| Üleslaadimine | Seadmed saavad üles laadida ainult oma perekonna avatud päringutele oma lapse jaoks, ainult JPEG, maks. 6 MB. |
| Push | Oma ntfy-server: anonüümne ainult lugemine, saatmine ainult PaCo tokeniga. Iga perekonna teema on saladus (128 bitti) ja seda saab muuta. iPhonei äratused läbi ntfy.sh ei sisalda sisu. |

## Lapse arvuti

| Rünnak lapse poolt | Vastumeede |
|---|---|
| Programmi lõpetamine (Teguhaldur) | Teenus ja seansiagent töötavad **SYSTEM**-õigustega; tavakasutaja ei saa neid lõpetada. Teenus käivitub pärast kokkujooksmist automaatselt uuesti. |
| Teenuse peatamine / desinstallimine | Nõuab administraatori õigusi. Desinstallimisel teavitatakse vanemaid. Kui arvuti ei ühendu üldse (nt PaCo on välja lülitatud), saavad vanemad pärast määratud arvu päevi (vaikimisi 7, seadme kohta) push-teatise ja veel ühe, kui arvuti taas ühendub. Kui arvuti on serveri võrgus, tuvastab valikuline koduvõrgu valve juba 15 minuti pärast, et arvuti on sisse lülitatud, kuid PaCo ei edasta andmeid. |
| Reeglifaili muutmine | Kaust `C:\ProgramData\PaCo` on loetav ainult SYSTEM-i ja administraatorite jaoks. Reeglid on lisaks **serveri poolt allkirjastatud** (ECDSA P-256); muudetud või võõrad reeglid lükatakse tagasi. |
| Seadme andmete kopeerimine | `device.bin` on DPAPI abil krüpteeritud ja seotud selle arvutiga. |
| Internetiühenduse katkestamine | Reeglid kehtivad **võrguühenduseta** edasi. Aega loetakse kohapeal ja saadetakse hiljem edasi. Võrguühenduseta ei lisandu **ühtegi** täiendavat aega, välja arvatud vanemate vabakoodi kaudu. |
| Kella / ajavööndi muutmine | Tavakasutajatel pole õigust kella seada. Ajavööndit eiratakse (kehtib perekonna ajavöönd). Tagasi keeratud kellad teatatakse; võrgus kasutatakse serveri aega. |
| Vale server (DNS-/hosts-i ümbersuunamine, oma proksi, „kohatäiteserver“ rohkema ajaga) | Ühendus on TLS tavapärase sertifikaadi kontrolliga; serveri aadress on kaitstud asukohas `C:\ProgramData\PaCo`, hosts-faili saab muuta ainult administraator. Lisaks kehtib: reeglid, lisaaeg ja uuendused on **allkirjastatud sidumise ajal salvestatud serverivõtmega**, ka **serveriaeg** arvestatakse ainult allkirjastatuna, seotud seadme ja iga päringu juhusliku arvuga (nonce) – vale server ei saa võltsida reegleid ega aega ega korrata vanu vastuseid. Allkirjastamata ajaandmed visatakse minema ja teatatakse vanematele. |
| Vabakoodi äraarvamine | 100.000 võimalust, pärast 5 valekatset eksponentsiaalne blokeerimine kuni 60 minutiks. Koodid kehtivad ainult ühe lapse, ühe päeva ja korraga. |
| Lukustusekraami vältimine (Alt+Tab, Win-klahv, Teguhaldur) | Lukustusekraam töötab **omal Windowsi töölauale**. Lapse programmid pole seal kättesaadavad ja valve lülitab kohe tagasi. |
| Seansiagendi saboteerimine | Kui lukustusekraami ei saa kuvada, laps **logitakse välja** (fail closed). |
| Turvarežiim (nt Shift + Restart → Tõrkeotsing → Käivitusseaded, toimib ilma administraatori paroolita) | Teenus on registreeritud turvarežiimi jaoks (koos ja ilma võrguta) ja blokeerib seal samamoodi – testitud virtuaalmasinas. Vanematele teatatakse, et arvuti käivitati turvarežiimis. |
| Süsteemitööriistad (Registriredaktor, Käsuviip, PowerShell, Skriptihostid, winget) | Windowsi kasutajapoliitikad lapse kontol (nagu Group Policy Editoris): `DisableRegistryTools`, `DisableCMD` (batch-failid käivad edasi), PowerShell-skriptid välja, Windows Script Host välja, lisaks `DisallowRun` kõigi blokeeritud programmidega – Windows keeldub käivitamisest teatusega. Mis siiski käivitub, lõpetab PaCo. Iga tööriist on veebisaidil eraldi blokeeritav ja taasvabastatav; vastav poliitika rakendub automaatselt. Võtmed on lapse jaoks ainult loetavad; PaCo eemaldab täpselt oma väärtused, kui konto ei ole enam lastekonto või kui PaCo desinstallitakse. |
| Rakenduste ise paigaldamine (Microsoft Store, winget) | Store ja winget on vaikimisi blokeeritud (veebilehel lapse kaupa väljalülitatav). Windowsi poliitika „Store'i deaktiveerimine“ mõjub ainult Enterprise/Edition versioonides, seega blokeerib PaCo Store'i rakenduse ise. |
| Blokeeritud programmi ümbernimetamine | Lisaks kontrollitakse algset failinime Exe versiooniinfo põhjal. |
| Teine brauser / inkognito | Brauseripoliitikad Edge, Chrome ja Firefox (blokeerimisloendid, SafeSearch, pole InPrivate). Teised brauserid saab blokeerida. Registri võtmed on lapse jaoks ainult loetavad. |
| Mitu kontot / kasutajavahetus | Iga seanss jälgitakse eraldi. Uued Windowsi kontod ilmuvad veebisaidile. |

## Turvalisuse kontroll (november 2026)

Serveri penetratsioonitest (veebisait, kontod, perekondade lahutamine, seadmete liides) ja Windowsi kliendi tugevdamise kontroll ei tuvastanud kriitilisi haavatavusi; perekondade lahutamine, CSRF-kaitse, XSS-kaitse ja turvapäised pidasid kõigile testidele vastu. Parandatud on muu hulgas:

- Kliendi algkeelsed teegid pakitakse lahti kaitstud kausta `C:\ProgramData\PaCo\bundle` asemel, mitte kõigile kirjutatavasse `C:\Windows\Temp` (varem oleks olnud võimalik DLL-i süstimine SYSTEM-protsessi).
- Lukustusekraan töölauaga juhusliku nimega, ligipääsetav ainult SYSTEM-kontole; teenus nõuab kinnitust,
  vastasel juhul laps logitakse välja. Kui ühendus katkeb lukustuse ajal, logitakse samuti välja.
- Andmekataloog: luuakse esmakordsel installimisel ja puhastatakse iga käivitamisel (võõrad omanikud, omad õigused,
  otseteed). Uuendused: ei järgita otseteid, piiratud suurus, fail on lukustatud kuni käivitamiseni.
- Allkirjastatud dokumendid on tüübiga (reeglid, uuendus, kellaaeg) ja neid ei saa omavahel vahetada.
- Avamiskoodid: võti iga lapse kohta, mitte pere kohta; arvuti saab ainult oma laste võtmed.
- Server: seadmete malleid aktsepteeritakse ainult tuntud tekstidena lihtsate kohatäitjatega (varem said need
  lehed lammutada), piirangud andmete koguse ja säilitusajaga, autentikaatorikoodid kehtivad ainult korra,
  sessioonid serveripoolsed (väljalogimine lõpetab need tõeliselt), ei saa järeldada olemasolevaid kontosid, push-teavitus
  perele, kui serveri haldaja kutub kedagi või loob ligipääsulingi, seadme autentimine enne andmete lugemist.
- Regulaarselt: CodeQL-i analüüs ja haavatavate pakettide kontroll (GitHub Actions, kord nädalas), Dependabot.

Samaaegselt rakendatud (november 2026):

- **Väljaande allkiri** offline-võtmega (ainult arendaja arvutis); server võtab vastu ainult allkirjastatud väljalaskeid.
- **Krüpteeritud saladused**: 2FA-võtmed, hädaabikoodid, perevõtmed ja allkirjavõtmed on salvestatud ainult
  krüpteeritult; võtmering on krüpteeritud `.env` failis oleva master-võtmega (mitte andmekataloogis).
  Paroolid on niikuinii salvestatud pöördumatuna räsimäärtusena – ka serveri haldaja ei saa neid lugeda.
- **Parooli kordasküsimine** enne uute hädaabikoodide loomist või autentikaatori rakenduse uuesti seadistamist.
- Super-admin saab lähtestada **ainult parooli**, **ainult 2FA** või **mõlemad**. Paroolilink ei ava
  kontot kunagi iseenesest (2FA jääb vajalikuks); pere saab igal juhul push-teavituse.
- **Krüpteeritud öine varukoopia** teisele NAS-seadmele (vaata docs/operations.md).

## Teadaolevad piirangud

- **Füüsiline ligipääs admini või BIOS-i teadmistega** (USB-lt käivitamine, BIOS-i kella ette keeramine) võib
  igat tarkvaralist lahendust nurjata. Seetõttu on vaja BIOS-i parooli ja saladat admini parooli.
- **Õppimisaeg** tuvastab õpperakendused programmi nime ja kirjelduse järgi, õppevebilehti brauseri aadressiriba
  järgi. Kui mängu programmikirjeldust tahtlikult ümber kirjutada, võib seda varjata õpperakendusena.
- **Õpperežiim**: PaCo sulgeb ainult akendega programmid, mis kuuluvad lapse kontole, lisaks teadaolevad muusika- ja
  heliraamatumängijad süsteemialal ning käivitamisel korra kõik brauserid. Tundmatu mängija, mis mängib ilma
  akneta taustal edasi, ei tuvastata. Firefox rakendab „ainult õppelehed“ alles pärast taaskäivitamist (mille PaCo
  õpperežiimi käivitamisel põhjustab). Üksikuid lehti tuvastab PaCo aadressiriba järgi; kui leht vahetab sisemiselt
  teise sisu (nt teine YouTube'i video), suletakse vahekaart.
- **Mitmed arvutid korraga võrguühenduseta**: Iga arvuti teab teiste kasutust ainult viimase ühenduseni.
- **Veebifiltrid** töötavad Edge'is, Chrome'is ja Firefoxis. Võrgupõhise filtri jaoks (kõik seadmed, ka telefonid) saab
  lisaks kasutada DNS-filtrit nagu AdGuard Home.
- **Tahtlikult mitte blokeeritud**, et arvuti jääks kasutatavaks: Tegumihaldur, Seaded/Juhtpaneel, Käivita-dialoog ja
  kasutajakaustas olevad programmid (AppLocker/tarkvarapiirang blokeeriks mängud nagu Roblox, Minecraft või Discord).
  Laps saab Tegumihalduriga lõpetada ainult oma programme, mitte PaCo.
- Installimise programm ei ole koodiallkirjastatud, seetõttu näitab Windows SmartScreen hoiatust.

## Turvanõrkusest teatamine

Palun ära avalda seda avaliku probleemina (issue), vaid pöördu otse repositooriumi haldaja poole.

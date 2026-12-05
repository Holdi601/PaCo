<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Sécherheetskonzept

PaCo geet vun zwee Géigner aus: **Angreifer aus dem Internet** (de Server ass ëffentlech erreechbar) an
**dem Kand um PC** (Standard-Windows-Konto, technesch neiegéierig, physeschen Zougrëff op de PC).

## Server

| Moossnam | Ëmsetzung |
|---|---|
| Transport | Nëmmen HTTPS (eege Kestrel-TLS mat Let's-Encrypt-Zertifikat, automatesch Nolaade bei Erneierung), HSTS |
| Umeldung | ASP.NET Core Identity, PBKDF2-Passworthashes, Passwuert ≥ 12 Zeechen |
| 2FA | TOTP (RFC 6238, z. B. Google Authenticator), **Pflicht** fir all Konten, 8 Noutfall-Codes |
| Brute-Force | Konto-Spär no 5 Feeler-Versich (15 min), IP-Rate-Limit op Umeldungssäiten an Geräte-API |
| Konten | Keng Selbstregistrierung. Konten entstinn nëmmen iwwer CLI (Super-Admin) oder Invitatiounslink (7 Deeg, eemoleg). |
| Sessiounen | Cookies `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; Anti-Forgery-Token fir all Formualairen; „iwwerall ofmellen“ |
| Mandantentrennung | Globale EF-Core-Ofgefëltter op `FamilyId` fir **jiddwer** Familljen-Tabelle (Standard: näischt siichtbar), zousätzlech Schreifschutz am `SaveChanges`, mat Tests |
| Browser-Schutz | Streng Content-Security-Policy (keng Inline-Skripter), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Geräte | Eege zufällegt Token pro Gerät (256 Bit), nëmmen de SHA-256-Hash gëtt gespäichert. Koppelungscode eemoleg, 24 h gülteg. |
| Container | Leeft als Nicht-Root, read-only Dateisystem, `no-new-privileges`, all Capabilities ewechgeholl |

## Alarmen, Bildschirmafotos, Push

| Thema | Ëmsetzung |
|---|---|
| Datensporsamkeet | Stichwierder ginn **um PC** iwwerpréift. Zum Server ginn nëmmen Treffer mat max. 300 Zeechen Ausschnëtt, ni ganz Chats. Et gëtt kee Keylogger. |
| Bildschirmafotos | Nëmmen op ausdréckleche Klick vun den Elteren. Si ginn mat ASP.NET Data Protection **verschlësselt** baussent `wwwroot` gespäichert an no 7 Deeg geläscht. Den Ofroef leeft nëmmen iwwer eng ugemellt Säit mat Familljefilter: Eng friem oder erraade ID gëtt „net fonnt“. |
| IDs | Zoufälleg GUIDs (122 Bit). Och eng bekannt ID gëtt kee Zougrëff (Familljefilter, getest). |
| Upload | Geräte kënnen nëmmen op oppen Ufroen vun der eege Famill fir eent vun hire Kanner eroplueden, nëmmen JPEG, max. 6 MB. |
| Push | Eege ntfy-Server: anonym nëmme Liesen, Schécken nëmme mat PaCo säin Token. D'Thema pro Famill ass geheim (128 Bit) a kann rotéiert ginn. iPhone-Weckruff iwwer ntfy.sh enthalen keen Inhalt. |

## Kanner-PC

| Ugrëff vum Kand | Géigemoossnam |
|---|---|
| Programm ofschléissen (Task-Manager) | De Dienst an de Sessiouns-Agent lafen als **SYSTEM**; e Standardkont kann se net ofschléissen. De Dienst start no engem Ofsturz automatesch nei. |
| Dienst stoppen / deinstalléieren | Erfuerdert Administratorrechter. Bei enger Deinstallatioun ginn d'Eltere informéiert. Wann e PC guer net méi umellt (z. B. PaCo ofgeschalt), kréien d'Eltere no enger astellbarer Zuel vun Deeg eng Push-Nofriicht (Standard 7, pro Apparat), an eng weider, soubal hie erëm do ass. Steet de PC am Netz vum Server, erkennt den optionale Wächter am Heemnetz schonn no 15 Minutten, datt de PC ageschalt ass, PaCo awer schwéigt. |
| Reegel-Datei beaarbechten | De Dossier `C:\ProgramData\PaCo` ass nëmme fir SYSTEM/Administratoren liesbar. D'Reegelen si zousätzlech **vum Server signéiert** (ECDSA P-256); manipuléiert oder friem Reegelen ginn ofgeleent. |
| Apparat-Daten kopéieren | `device.bin` ass mat DPAPI un dëse PC gebonnen verschlësselt. |
| Internet trennen | D'Reegelen gëllen **offline** weider. D'Zäit gëtt lokal gezielt a spéider no gemellt. Offline gëtt et **keng** zousätzlech Zäit, ausser iwwer e Fräischaltcode vun den Elteren. |
| Auer / Zäitzon verstellen | Standardkonten däerfen d'Auer net stellen. D'Zäitzon gëtt ignoréiert (et gëllt d'Zäitzon vun der Famill). Zréckgestallte Aueren ginn gemellt; online gëtt d'Serverzäit benotzt. |
| Falsche Server (DNS-/hosts-Umleedung, eegen Proxy, „Platzhalter-Server“ mat méi Zäit) | D'Verbindung ass TLS mat normaler Zertifikatsprüfung; d'Serveradress läit geschützt an `C:\ProgramData\PaCo`, d'hosts-Datei ass nëmme fir Admins änderbar. Zousätzlech gëllt: Reegelen, Zousatzzäit an Updates si mam beim Koppelen gespäicherte **Server-Schlëssel signéiert**, an och d'**Serverzäit** zielt nëmme signéiert, gebonnen un Apparat an eng Zoufallszuel (Nonce) vun der jeeweilege Ufro – e falsche Server kann weder Reegelen nach Zäit fälschen oder al Äntwerte widderhuelen. Onsignéiert Zäit gëtt verworf an den Eltere gemellt. |
| Fräischaltcode raten | 100.000 Méiglechkeeten, no 5 Feeler-Versich exponentiell Spär bis 60 min. Codes gëllen nëmme fir ee Kand, een Dag an eemol. |
| Sperrbildschirm ëmginn (Alt+Tab, Win-Tast, Task-Manager) | De Sperrbildschirm leeft op engem **eegene Windows-Desktop**. D'Programmer vum Kand sinn do net erreechbar, an e Wächter schalt direkt zréck. |
| Sessiouns-Agent sabotéieren | Wann de Sperrbildschirm net ugewise ka ginn, gëtt d'Kand **ofgemellt** (fail closed). |
| Ofgesécherte Modus (z. B. Shift + Neistart → Problembehandlung → Startastellungen, geet ouni Admin-Passwuert) | De Dienst ass fir den ofgesécherte Modus (mat an ouni Netz) registréiert a spär do genee sou – an der Test-VM gepréift. Den Eltere gëtt gemellt, datt de PC am ofgesécherte Modus gestart gouf. |
| System-Wierkzeiger (Registry-Editor, Eingabeforderung, PowerShell, Skript-Hosts, winget) | Windows-Benutzer-Richtlinnen am Kont vum Kand (wéi am Gruppenrichtlinien-Editor): `DisableRegistryTools`, `DisableCMD` (Batchdateien lafen weider), PowerShell-Skripte aus, Windows Script Host aus, dozou `DisallowRun` mat alle gespaarte Programmer – Windows verweigeret de Start mat enger Meldung. Wat trotzdeem start, beendegt PaCo. All Wierkzeeg ass op der Websäit eenzel spär- an erëm fräigebbar; déi passend Richtlinn follegt automatesch. D'Schlëssele sinn fir d'Kand nëmme liesbar; PaCo läscht genee seng Wäerter erëm, wann de Kont kee Kannerkont méi ass oder PaCo deinstalléiert gëtt. |
| Apps selwer installéieren (Microsoft Store, winget) | De Store an winget si standardméisseg gespaart (op der Websäit pro Kand ofschaltbar). D'Windows-Richtlinn „Store deaktivéieren“ wierkt nëmme an Enterprise/Education, dofir spär PaCo d'Store-App selwer. |
| Gespaart Programm ëmbenennen | Zousätzlech gëtt den Original-Dateinumm aus de Versiounsinformatioune vun der Exe gepréift. |
| Anere Browser / Inkognito | Browser-Richtlinnen fir Edge, Chrome a Firefox (Spärlëschten, SafeSearch, keen InPrivate). Aner Browser kënnen gespaart ginn. D'Registry-Schlëssele sinn fir d'Kand nëmme liesbar. |
| Méi Konten / Benotzerwiessel | All Sessioun gëtt eenzel iwwerwaacht. Nei Windows-Konten erschéngen op der Websäit. |

## Sécherheetsprüfung (November 2026)

E Pentest vum Server (Websäit, Konten, Familljen-Trennung, Apparat-Schnittstell) an eng Härtungs-Prüfung vum
Windows-Client hunn keng kritesch Lücken erginn; Familljen-Trennung, CSRF-Schutz, XSS-Schutz a Sécherheets-Header hunn
alle Tests standgehalen. Behuewe goufen u. a.:

- Native Bibliothéike vum Client ginn am geschützte `C:\ProgramData\PaCo\bundle` ausgepackt anstatt am fir all
  beschreiwbare `C:\Windows\Temp` (virdrun wier en DLL-Ënnerschoben an e SYSTEM-Prozess méiglech gewiescht).
- Spär-Bildschierm op engem Desktop mat engem zoufällege Numm, nëmme fir Zougang vum SYSTEM; de Service verlaangt eng Bestätegung,
  soss gëtt d'Kind ofgemellt. Wann d'Verbindung wärend der Spär ofbrécht, gëtt och ofgemellt.
- Dateibann: gëtt bei der Érstinstallatioun nei ugeluecht a bei all Start bereinegt (fremd Besëtzer, eegen
  Rechter, Verknëppungen). Updates: keng Folleg vun Verknëppungen, limitéiert Gréisst, Datei bis zum Start gespaart.
- Signéiert Dokumenter hunn en Typ (Reegelen, Update, Zäit) a kënnen net géintenee getosch ginn.
- Fräischalt-Codes: Schlëssel pro Kind anstatt pro Famill; e PC kritt nëmmen d'Schlëssele vu senge Kanner.
- Server: Virlage vun Apparater ginn nëmme als bekannt Texter mat einfache Plazhalter akzeptéiert (virdrun konnten se
  Säite lahmleeën), Quantitéitslimitatioun an Opbewarungsfristen fir Apparat-Daten, Authenticator-Codes nëmmen eemol gülteg,
  Sessiounen serverseitig (Ofmellen beendegt se wierklech), keng Réckschlëss op existéierend Konten, Push un d'Famill,
  wann de Server-Betreiber jiddwer een invitéiert oder en Zougangslink erstallt, Apparat-Authentifizéierung virum Liese vun Daten.
- Regelméisseg: CodeQL-Analyse a Kontroll op verwundbar Paketen (GitHub Actions, wöchentlech), Dependabot.

Och ëmgesat (November 2026):

- **Verëffentlechungssignatur** mat engem Offline-Schlëssel (nëmmen um Entwéckler-PC); de Server iwwerhëlt nëmme signéiert Verëffentlechungen.
- **Verschlësselecht Geheimnisser**: 2FA-Schlësselen, Noutfall-Coden, Familljeschlësselen a Signaturschlësselen leien nëmmen
  verschlësselet vir; de Schlësselbëndel ass mam Master-Schlëssel aus `.env` verschlësselet (net am Dateordner).
  Passwieder sinn esouwisou nëmmen als net ëmkéierbare Hash gespäichert – och de Server-Betreiber kann se net liesen.
- **Erneit Passwort-Ufro** virun neie Noutfall-Coden oder dem Nei-Arrangéieren vun der Authenticator-App.
- De Super-Admin kann **nëmmen d'Passwuert**, **nëmmen d'2FA** oder **béides** zrécksetzen. E Passwuert-Link mécht
  de Kont ni eleng op (d'2FA bleift néideg); d'Famill kritt jeeweils eng Push-Nofriicht.
- **Verschlësselet näitlech Sécherungskopie** op en zweet NAS (kuckt docs/operations.md).

## Bekannte Grenzen

- **Physischen Zougrëff mat Admin- oder BIOS-Kenntnesser** (Booten vun USB, BIOS-Uhr virstellen) kann all
  Softwareléisung ëmgoen. Dofir gehéieren e BIOS-Passwuert an e geheime Admin-Passwuert dozou.
- **Lernzäit** erkennt Lern-Apps um Programmnumm an un der Programm-Beschreiwung, Lern-Websäiten un der Adresszeil vum
  Browser. Wier d'Programm-Beschreiwung vun engem Spill gezielt ëmschreiwen, kéint et als Lern-App tarnen.
- **Lernmodus**: PaCo schléisst nëmme Programmer mat Fënster, déi zum Kannerkont gehéieren, souwéi bekannt Musik- an
  Hörbuch-Player am Infobereich a beim Start eemol all Browser. En onbekannte Player, deen ouni Fënster am
  Hannergrond weiderspillt, géif net erkannt ginn. Firefox iwwerhëlt „nëmm Lernsäiten“ eréischt no engem Neistart (de PaCo
  beim Start vum Lernmodus ausléist). Eenzel Säiten erkennt PaCo un der Adresszeil; wiesselt eng Säite intern op
  aner Inhalter (z. B. en anert YouTube-Video), gëtt den Tab zougemaach.
- **Méi PCs offline gläichzäiteg**: All PC kennt d'Benotzung vun deenen aneren nëmme bis zum leschte Kontakt.
- **Webfilter** wierken an Edge, Chrome a Firefox. Fir e netzwierkweite Filter (all Geräter, och Handys) kann een
  zousätzlech en DNS-Filter wéi AdGuard Home bedreiwen.
- **Bewosst net gespaart**, fir datt de PC benotzbar bleift: Task-Manager, Astellungen/Systemsteuerung, Ausfieren-Dialog a Programmer am Benotzerordner (AppLocker/Softwareaschränkung géif Spiller wéi Roblox, Minecraft oder Discord blockéieren). E Kand kann mam Task-Manager nëmmen eegen Programmer ofschléissen, net PaCo.
- D'Installatiounsprogramm ass net code-signéiert, dofir weist Windows SmartScreen eng Warnung.

## Mellt eng Sécherheetslück

Wann ech gelift net ëffentlech als Issue, mee direkt un de Betriiber vum Repository.

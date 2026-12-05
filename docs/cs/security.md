<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Bezpečnostní koncept

PaCo předpokládá dva protivníky: **útočníky z internetu** (server je veřejně dostupný) a
**dítě u počítače** (standardní účet Windows, technicky zvídavé, fyzický přístup k PC).

## Server

| Opatření | Implementace |
|---|---|
| Přenos | Pouze HTTPS (vlastní Kestrel-TLS s certifikátem Let's Encrypt, automatické načtení při obnově), HSTS |
| Přihlášení | ASP.NET Core Identity, PBKDF2 hashe hesel, heslo ≥ 12 znaků |
| 2FA | TOTP (RFC 6238, např. Google Authenticator), **povinné** pro všechny účty, 8 záchranných kódů |
| Brute-force | Blokování účtu po 5 neúspěšných pokusech (15 min), omezení rychlosti IP na přihlašovacích stránkách a API zařízení |
| Účty | Žádná samostatná registrace. Účty vznikají pouze přes CLI (super-admin) nebo pozvánkovým odkazem (7 dní, jednorázově). |
| Relace | Cookies `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; Anti-Forgery-Token pro všechny formuláře; „odhlásit se všude“ |
| Oddělení tenantů | Globální filtr dotazů EF-Core na `FamilyId` pro **každou** tabulku rodiny (výchozí: nic není viditelné), navíc ochrana proti zápisu v `SaveChanges`, s testy |
| Ochrana prohlížeče | Přísná Content-Security-Policy (žádné inline skripty), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Zařízení | Vlastní náhodný token pro každé zařízení (256 bitů), ukládá se pouze SHA-256 hash. Kód pro párování je jednorázový, platný 24 h. |
| Kontejner | Běží jako non-root, souborový systém jen pro čtení, `no-new-privileges`, všechny Capabilities odstraněny |

## Alerty, snímky obrazovky, push notifikace

| Téma | Implementace |
|---|---|
| Šetření daty | Klíčová slova se kontrolují **na PC**. Na server putují pouze nálezy s výřezem max. 300 znaků, nikdy celé chaty. Neexistuje žádný keylogger. |
| Snímky obrazovky | Pouze na explicitní kliknutí rodičů. Jsou uloženy **zašifrované** pomocí ASP.NET Data Protection mimo `wwwroot` a po 7 dnech smazány. Získání probíhá pouze přes přihlášenou stránku s filtrem rodiny: Cizí nebo uhodnuté ID vrátí „nenalezeno“. |
| ID | Náhodné GUID (122 bitů). I známé ID neumožňuje přístup (filtr rodiny, otestováno). |
| Nahrávání | Zařízení mohou nahrávat pouze na otevřené požadavky vlastní rodiny pro vlastní dítě, pouze JPEG, max. 6 MB. |
| Push | Vlastní ntfy server: anonymně pouze čtení, odesílání pouze s tokenem PaCo. Téma pro každou rodinu je tajné (128 bitů) a lze jej rotovat. Budicí zvonění iPhone přes ntfy.sh neobsahují žádný obsah. |

## PC dětí

| Útok ze strany dítěte | Protiopatření |
|---|---|
| Ukončení programu (Správce úloh) | Služba a agent relace běží jako **SYSTEM**; standardní účet je nemůže ukončit. Služba se po pádu automaticky restartuje. |
| Zastavení / odinstalace služby | Vyžaduje práva správce. Při odinstalaci jsou rodiče informováni. Pokud se PC vůbec nepřihlásí (např. PaCo vypnuté), obdrží rodiče po nastavitelném počtu dní push zprávu (výchozí 7, na zařízení) a další, jakmile je PC zpět. Pokud je PC v síti serveru, volitelný hlídač v domácí síti zjistí již po 15 minutách, že je PC zapnutý, ale PaCo mlčí. |
| Úprava souboru pravidel | Složka `C:\ProgramData\PaCo` je čitelná pouze pro SYSTEM/správce. Pravidla jsou navíc **podpsána serverem** (ECDSA P-256); manipulovaná nebo cizí pravidla jsou zamítnuta. |
| Kopírování dat zařízení | `device.bin` je šifrován pomocí DPAPI a vázán na tento PC. |
| Odpojení od internetu | Pravidla platí i **offline**. Čas se počítá lokálně a později se odesílá zpětně. Offline není k dispozici **žádný** dodatečný čas, kromě kódu pro odblokování od rodičů. |
| Nastavení hodin / časového pásma | Standardní účty nemohou nastavovat hodiny. Časové pásmo je ignorováno (platí časové pásmo rodiny). Posunuté hodiny dozadu jsou hlášeny; online se používá serverový čas. |
| Špatný server (přesměrování DNS/hosts, vlastní proxy, „server na náhradní místo“ s více časem) | Připojení je TLS s běžnou kontrolou certifikátu; adresa serveru je chráněna v `C:\ProgramData\PaCo`, soubor hosts lze měnit pouze jako správce. Navíc platí: Pravidla, dodatečný čas a aktualizace jsou **podpsány klíčem serveru** uloženým při párování, a také **serverový čas** se bere v úvahu pouze pokud je podepsán, vázán na zařízení a náhodné číslo (nonce) daného požadavku – špatný server nemůže zfalšovat pravidla ani čas ani opakovat staré odpovědi. Nepodepsaný čas je zahojen a hlášen rodičům. |
| Hádaní kódu pro odblokování | 100 000 možností, po 5 chybných pokusech exponenciální blokování až do 60 min. Kódy platí pouze pro jedno dítě, jeden den a jednou. |
| Obcházení zamykací obrazovky (Alt+Tab, klávesa Win, Správce úloh) | Zamykací obrazovka běží na **vlastní ploše Windows**. Programy dítěte tam nejsou dostupné a hlídač okamžitě přepne zpět. |
| Sabotáž agenta relace | Pokud nelze zobrazit zamykací obrazovku, je dítě **odhlášeno** (fail closed). |
| Nouzový režim (např. Shift + Restart → Odstranění problémů → Nastavení spouštění, funguje bez hesla správce) | Služba je registrována pro nouzový režim (s i bez sítě) a blokuje stejně – ověřeno v testovací VM. Rodičům je hlášeno, že PC byl spuštěn v nouzovém režimu. |
| Systémové nástroje (Editor registru, Příkazový řádek, PowerShell, Host skriptů, winget) | Zásady uživatele Windows v účtu dítěte (jako v Editoru skupinových zásad): `DisableRegistryTools`, `DisableCMD` (dávkové soubory běží dále), skripty PowerShell vypnuty, Windows Script Host vypnut, plus `DisallowRun` se všemi blokovanými programy – Windows odmítne spuštění s hlášením. Co přesto spustí, PaCo ukončí. Každý nástroj lze na webu jednotlivě blokovat a znovu odblokovat; příslušná zásada následuje automaticky. Klíče jsou pro dítě pouze čitelné; PaCo přesně odstraní své hodnoty, pokud účet přestane být dětským účtem nebo je PaCo odinstalováno. |
| Instalace aplikací (Microsoft Store, winget) | Store a winget jsou ve výchozím nastavení blokovány (na webu lze vypnout pro každé dítě). Zásada Windows „Deaktivovat Store“ funguje pouze v edicích Enterprise/Education, proto PaCo blokuje aplikaci Store sám. |
| Přejmenování blokovaného programu | Kromě toho je ověřován původní název souboru z informačních verzí Exe. |
| Jiný prohlížeč / inkognito | Zásady prohlížeče pro Edge, Chrome a Firefox (seznamy blokování, SafeSearch, žádné InPrivate). Lze blokovat i jiné prohlížeče. Klíče registru jsou pro dítě pouze čitelné. |
| Více účtů / přepínání uživatelů | Každá relace je monitorována samostatně. Nové účty Windows se objeví na webu. |

## Bezpečnostní kontrola (listopad 2026)

Pentest serveru (web, účty, oddělení rodin, rozhraní zařízení) a kontrola zpevnění klientské aplikace pro Windows neodhalily žádné kritické mezery; oddělení rodin, ochrana CSRF, ochrana XSS a bezpečnostní hlavičky vydržely všechny testy. Opraveno mj.:

- Nativní knihovny klienta jsou rozbalovány do chráněné složky `C:\ProgramData\PaCo\bundle` místo do pro všechny
  zapisovatelné složky `C:\Windows\Temp` (dříve bylo možné napojit DLL do procesu SYSTEM).
- Zamykací obrazovka na desktopu s náhodným názvem, přístupná pouze pro SYSTEM; služba vyžaduje potvrzení,
  jinak je uživatel odhlášen. Pokud se během zablokování přeruší spojení, dojde také k odhlášení.
- Datová složka: při první instalaci se vytvoří nově a při každém spuštění se vyčistí (cizí vlastníci, vlastní
  oprávnění, odkazy). Aktualizace: nedochází k následování odkazů, omezená velikost, soubor je do spuštění zamčen.
- Podepsané dokumenty mají typ (pravidla, aktualizace, čas) a nelze je mezi sebou vyměňovat.
- Kódy pro odblokování: klíč pro každé dítě místo pro celou rodinu; jeden PC získá pouze klíče svých dětí.
- Server: šablony zařízení jsou přijímány pouze jako známé texty s jednoduchými zástupnými symboly (dříve mohly
  vyřadit stránky), omezení počtu a doby uchování dat zařízení, autentizační kódy platné pouze jednou,
  relace na straně serveru (odhlášení je skutečně ukončí), žádné závěry o existujících účtech, push oznámení rodině,
  pokud provozovatel serveru někoho pozve nebo vytvoří odkaz pro přístup, ověření zařízení před čtením dat.
- Pravidelně: analýza CodeQL a kontrola zranitelných balíčků (GitHub Actions, týdně), Dependabot.

Rovněž implementováno (listopad 2026):

- **Podpis vydání** pomocí offline klíče (pouze na PC vývojáře); server přebírá pouze podepsaná vydání.
- **Šifrovaná tajemství**: klíče 2FA, záchranné kódy, rodinné klíče a podpisové klíče jsou uloženy pouze
  šifrovaně; svazek klíčů je šifrován hlavním klíčem z `.env` (není v datové složce).
  Hesla jsou tak jako tak uložena pouze jako nevratný hash – ani provozovatel serveru je nemůže přečíst.
- **Opakované zadání hesla** před novými záchrannými kódy nebo znovu nastavením aplikace Authenticator.
- Super-admin může resetovat **pouze heslo**, **pouze 2FA** nebo **obojí**. Odkaz na heslo nikdy samo o sobě
  účet neotevře (2FA zůstává nutná); rodina vždy obdrží push oznámení.
- **Šifrovaná noční záloha** na druhé NAS (viz docs/operations.md).

## Známé limity

- **Fyzický přístup s administrátorskými nebo BIOS znalostmi** (bootování z USB, nastavení hodin v BIOSu) může
  obejít jakékoli softwarové řešení. Proto jsou nutná hesla pro BIOS a tajné administrátorské heslo.
- **Doba učení** rozpoznává aplikace pro učení podle názvu programu a popisu programu, webové stránky pro učení
  podle adresního řádku prohlížeče. Kdo cíleně přepíše popis hry, může ji maskovat jako aplikaci pro učení.
- **Režim učení**: PaCo uzavírá pouze programy s oknem, které patří dětskému účtu, plus známé hudební a
  audioknihovní přehrávače v oznamovací oblasti a při spuštění jednou všechny prohlížeče. Neznámý přehrávač,
  který hraje na pozadí bez okna, by nebyl rozpoznán. Firefox přebíře „pouze stránky pro učení“ až po restartu
  (který PaCo spustí při zahájení režimu učení). Jednotlivé stránky PaCo rozpoznává podle adresního řádku;
  pokud stránka interně přepne na jiný obsah (např. jiné video na YouTube), karta se uzavře.
- **Více PC offline současně**: Každý PC zná využití ostatních pouze do posledního kontaktu.
- **Webový filtr** funguje v Edge, Chrome a Firefox. Pro síťový filtr (všechna zařízení, včetně mobilů) lze
  navíc provozovat DNS filtr jako AdGuard Home.
- **Záměrně nezablokováno**, aby byl PC použitelný: Správce úloh, Nastavení/Ovládací panely, dialog Spustit a programy
  v uživatelské složce (AppLocker/omezení softwaru by blokoval hry jako Roblox, Minecraft nebo Discord). Dítě může
  ve Správci úloh ukončit pouze vlastní programy, ne PaCo.
- Instalační program není podepsán kódem, proto Windows SmartScreen zobrazí varování.

## Nahlásit bezpečnostní chybu

Nenahlašujte veřejně jako Issue, ale přímo provozovateli repozitáře.

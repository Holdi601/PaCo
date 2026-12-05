<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Öryggisáætlun

PaCo gerir ráð fyrir tveimur óvinum: **ráðamönnum frá internetinu** (þjónninn er almennt aðgengilegur) og
**barninu við tölvuna** (staðlað Windows-reikningur, tæknifrjótt forvitnið, eðlilegur aðgangur að tölvunni).

## Þjónn

| Aðgerð | Útfærsla |
|---|---|
| Flutningur | Aðeins HTTPS (eigin Kestrel-TLS með Let's Encrypt vottorði, sjálfvirk endurhleðsla við endurnýjun), HSTS |
| Innskráning | ASP.NET Core Identity, PBKDF2 lykilorðs-hash, lykilorð ≥ 12 stafir |
| 2FA | TOTP (RFC 6238, t.d. Google Authenticator), **skylda** fyrir alla reikninga, 8 neyðarkóðar |
| Brute-Force | Reikningslæsing eftir 5 mistök (15 mín.), IP-hraðatakmörkun á innskráningarsíðum og tækja-API |
| Reikningar | Engin sjálfskráning. Reikningar verða til aðeins í gegnum CLI (ofurstjórnandi) eða boðstengil (7 dagar, einu sinni). |
| Setur | Smákökur `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; Anti-Forgery Token fyrir öll form; „skrá út alls staðar“ |
| Aðskilnaður leigjenda | Global EF-Core fyrirspurnarsía á `FamilyId` fyrir **hverja** fjölskyldutöflu (sjálfgefið: ekkert sýnilegt), auk skrifvörn í `SaveChanges`, með prófunum |
| Vafaravörn | Strang Content-Security-Policy (engin innbyggð skript), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Tæki | Eigin handahófskenndur token fyrir hvert tæki (256 bit), aðeins SHA-256 hash er geymt. Tengikóði einu sinni, gildir í 24 klst. |
| Container | Keyrir sem non-root, read-only skráakerfi, `no-new-privileges`, öll Capabilities fjarlægð |

## Viðvaranir, skjámyndir, Push

| Málaflokkur | Útfærsla |
|---|---|
| Gagnasparnaður | Lykilorð eru athuguð **á tölvunni**. Til þjónsins fara aðeins niðurstöður með hámark 300 stafa útdrætti, aldrei allir spjallfundi. Enginn keylogger er til staðar. |
| Skjámyndir | Aðeins við sérstakan smell foreldra. Þær eru **dulkóðaðar** með ASP.NET Data Protection utan `wwwroot` og eytt eftir 7 daga. Sækning fer aðeins fram í gegnum innskráða síðu með fjölskyldusíu: Óþekkt eða giskað ID gefur „fannst ekki“. |
| IDs | Handahófskenndar GUIDs (122 bit). Jafnvel þekkt ID gefur engan aðgang (fjölskyldusía, prófað). |
| Upphleðsla | Tæki geta aðeins hlaðið upp fyrir opin beiðni eigin fjölskyldu fyrir eigið barn, aðeins JPEG, hámark 6 MB. |
| Push | Eigin ntfy-þjónn: nafnlaust aðeins lesa, senda aðeins með token PaCo. Þemað fyrir hverja fjölskyldu er leynilegt (128 bit) og hægt er að endurnýja það. iPhone-vakningar í gegnum ntfy.sh innihalda ekki efni. |

## Tölva barns

| Aukast af barni | Mótvörn |
|---|---|
| Hætta við forrit (Verkefnastjari) | Þjónusta og setuþjónn keyra sem **SYSTEM**; venjulegur notandi getur ekki stöðvað þá. Þjónustan ræsir sjálfkrafa eftir hrun. |
| Stöðva þjónustu / fjarlægja | Krefst kerfisstjórnunarheimilda. Við fjarlægingu fá foreldrar tilkynningu. Ef PCinn tengist ekki við netið í heild (t.d. PaCo slökkt), fá foreldrar ýtitilkynningu eftir stillanlegan fjölda daga (sjálfgefið 7, á tæki), og aðra þegar hann er aftur kominn. Ef PCinn er í netþjónsnetinu, greinir valkvörðurinn heimanetsins strax eftir 15 mínútur að PCinn sé kveiktur en PaCo þegi. |
| Breyta reglaskrá | Mappan `C:\ProgramData\PaCo` er einungis lesanleg fyrir SYSTEM/kerfisstjóra. Reglurnar eru einnig **undirritaðar af netþjóninum** (ECDSA P-256); breyttar eða óviðkomandi reglur eru hafnað. |
| Afrita tækjagögn | `device.bin` er dulkóðað með DPAPI og bundið við þennan PC. |
| Aftengja internet | Reglurnar gilda **offline** áfram. Tíminn er talinn stafrænt og skráður síðar. Offline fæst **engin** aukatími, nema með opnunarkóða foreldra. |
| Breyta klukku / tímabelti | Venjulegir notendur mega ekki stilla klukkuna. Tímabelti er hunsað (tímabelti fjölskyldunnar gildir). Tilbaki stilltar klukkur eru tilkynntar; online er netþjónstíminn notaður. |
| Rangur netþjónn (DNS-/hosts-endurstilling, eigin proxy, „staðgengisnetþjónn“ með meiri tíma) | Tengingin er TLS með venjulegu vottorðsatriði; netþjónsnetfangið er varið í `C:\ProgramData\PaCo`, hosts-skráin er einungis breytileg fyrir kerfisstjóra. Auk þess gildir: Reglur, aukatími og uppfærslur eru **undirritaðar með netþjónslyklinum** sem vistaður var við pörun, og einnig telst **netþjónstíminn** aðeins ef hann er undirritaður, bundinn við tæki og handahófskennda tölu (Nonce) fyrir hverja beiðni – rangur netþjónn getur hvorki fölskað reglur né tíma eða endurtekið gömul svör. Óundirrituður tími er hafnað og foreldrum tilkynnt. |
| Giska á opnunarkóða | 100.000 möguleikar, eftir 5 rangar tilraunir veldisvaxandi læsing í allt að 60 mínútur. Kóðar gilda aðeins fyrir eitt barn, einn dag og einu sinni. |
| Umginga læsiskjá (Alt+Tab, Win-takkinn, Verkefnastjari) | Læsiskjárinn keyrir á **eigin Windows-skrifborði**. Forrit barnsins eru ekki aðgengileg þar, og vörður skiptir strax aftur. |
| Sabotera setuþjón | Ef hægt er að sýna læsiskjáinn, er barninu **skráð út** (fail closed). |
| Öryggishamur (t.d. Shift + Endurræsa → Vandamálsúrræði → Upphafsstillingar, virkar án kerfisstjórnunarlykils) | Þjónustan er skráð fyrir öryggisham (með og án nets) og læsir þar á sama hátt – prófað í prófunar-VM. Foreldrum er tilkynnt að PCinn hafi verið ræstur í öryggisham. |
| Kerfisverkfæri (Registry Editor, Skipanagluggi, PowerShell, Script Hosts, winget) | Windows notendastefnur í reikningi barnsins (eins og í Group Policy Editor): `DisableRegistryTools`, `DisableCMD` (batch skrár keyra áfram), PowerShell skript slökkt, Windows Script Host slökkt, auk `DisallowRun` með öllum læstum forritum – Windows neitar ræsingunni með skilaboðum. Hvað sem keyrir samt, stöðvar PaCo það. Hvert verkfæri er einstakt læsilegt og aftur opnanlegt á vefsíðunni; viðeigandi stefna fylgir sjálfkrafa. Lyklarnir eru einungis lesanlegir fyrir barnið; PaCo fjarlægir nákvæmlega sín gildi aftur ef reikningurinn er ekki lengur barnareikningur eða ef PaCo er fjarlægt. |
| Setja upp forrit sjálf (Microsoft Store, winget) | Store og winget eru læstir sjálfgefið (slökkt á vefsíðunni fyrir hvert barn). Windows stefnan „Slökkva á Store“ virkar aðeins í Enterprise/Education, því læsir PaCo Store-forritið sjálft. |
| Endurnefna læst forrit | Auk þess er upprunalegt skráanafn athugað úr upplýsingum um útgáfu Exe skráarinnar. |
| Annar vafri / Inkognito | Vafrastefnur fyrir Edge, Chrome og Firefox (læstar listur, SafeSearch, ekkert InPrivate). Aðrir vafrar geta verið læstir. Registry lyklarnir eru einungis lesanlegir fyrir barnið. |
| Fleiri reikningar / Notendaskipti | Hver setu er vaktað einstaklega. Nýir Windows-reikningar birtast á vefsíðunni. |

## Öryggisprófun (nóvember 2026)

Pentest á netþjóninum (vefsíða, reikningar, aðskilnaður fjölskyldna, tækjasnið) og herðingarpróf Windows-biðlarans leiddu ekki í ljós neinar alvarlegar veikleikar; aðskilnaður fjölskyldna, CSRF-vörn, XSS-vörn og öryggistákn hildu öllum prófum stand. Eftirfarandi var meðal annars lagað:

- Upprunalegar forritasöfn viðtaksins eru afþjöppuð í verndaða möppuna `C:\ProgramData\PaCo\bundle` í stað þess að vera afþjöppuð í `C:\Windows\Temp`, sem er skrifanlegt fyrir alla
  (áður var hægt að smygla DLL-skrám inn í SYSTEM-ferli).
- Lásaskjár á skjáborði með handahófskenndu nafni, aðeins aðgengilegt fyrir SYSTEM; þjónustan krefst staðfestingar,
  annars er barnið skráð út. Ef tengingin rofnar meðan læsing er virk, er einnig skráð út.
- Gagnamappa: er búin til við fyrstu uppsetningu og hreinsuð við hverja ræsingu (óþekktir eigendur, eigin
  réttindi, tenglar). Uppfærslur: ekki fylgt tenglum, takmörkuð stærð, skrá læst þar til forritið er ræst.
- Undirritað skjöl hafa tegund (reglur, uppfærsla, klukkustund) og eru ekki skiptanleg sín á milli.
- Aflokunarkóðar: lykill fyrir hvert barn í stað fjölskyldu; einn PC fær aðeins lykla sinna barna.
- Þjónn: sniðmát tækja eru aðeins tekin við sem þekktur texti með einföldum frátökum (áður gátu þau
  lamst síður), magntakmarkanir og varðveislutímar fyrir tækjagögn, staðfestingarkóðar eru aðeins gildir einu sinni,
  setur eru á þjónavefnum (útskráning endar þau í raun), engar ályktanir um tilvist reikninga, ýtt er á fjölskylduna
  ef þjónustuveitandinn býður einhvern eða birtir aðgangstengil, auðkenning tækis kröfust fyrir lestur gagna.
- Reglulega: CodeQL-greining og athugun á viðkvæmum pakka (GitHub Actions, vikulega), Dependabot.

Einnig útfært (nóvember 2026):

- **Útgefingundarstaðfesting** með ónettengdum lykli (aðeins á tölvu þróunaraðila); netþjónninn tekur aðeins við staðfestum útgáfum.
- **Dulkóðuð leyndarmál**: 2FA-lyklar, neyðarkóðar, fjölskyldulyklar og undirritunarlyklar eru geymdir eingöngu
  dulkóðaðir; lyklaklaffið er dulkóðað með aðallyklinum úr `.env` (ekki í gögnum möppunni).
  Lykilorð eru samt sem áður geymd eingöngu sem óafturkræft hash – jafnvel netþjónsstjórandinn getur ekki lesið þau.
- **Endurstaðfesting lykilorðs** áður en nýir neyðarkóðar eru gerðir eða auðkenningarforritið er endurstillt.
- Yfirumsjónaraðilinn getur **aðeins endurstillt lykilorðið**, **aðeins 2FA** eða **bæði**. Lykilorðstengill opnar
  aldrei aðganginn einn og sér (2FA er enn nauðsynlegt); fjölskyldan fær ýti-tilkynningu í hvert skipti.
- **Dulkóðuð næturleg öryggisafritun** á annað NAS (sjá docs/operations.md).

## Þekktar takmarkanir

- **Fysiskur aðgangur með admin- eða BIOS-kunnáttu** (t.d. að boota frá USB, stilla BIOS-tímann) getur umgingið hvaða
  hugbúnaðarlausn sem er. Þess vegna ætti að setja BIOS-lykilorð og leynilegt admin-lykilorð.
- **Læritími** þekkir læri-forrit eftir forritsnafni og lýsingu, og læri-vefsíður eftir slóðarstiku
  vafrans. Ef einhver breytir viljandi lýsingu á leik getur hann látið hann líta út fyrir að vera læri-forrit.
- **Lærimáti**: PaCo lokar aðeins forritum með glugga sem tilheyra barnareikningnum, auk þekktum tónlistar- og
  hljóðbókaspilarum í kerfisbakka og einu sinni öllum vöfrum við ræsingu. Óþekktur spilari sem keyrir án glugga í
  bakgrunni yrði ekki greindur. Firefox tekur aðeins við „aðeins lærisíður“ eftir endurræsingu (sem PaCo
  kveikir á þegar lærimáti er ræstur). PaCo greinir einstakar síður eftir slóðarstiku; ef síða skiptir innri um efni
  (t.d. annað YouTube-myndband) er flipinn lokaður.
- **Margar tölvur ónettengdar samtímis**: Hver tölva þekkir notkun hinna aðeins upp að síðasta samskipti.
- **Vefsiar** virka í Edge, Chrome og Firefox. Til að fá netkerfisvíða síu (öll tæki, einnig símar) er hægt að
  keyra DNS-síu eins og AdGuard Home til viðbótar.
- **Vitað ekki lokað**, svo að tölvan haldist notanleg: Task Manager, Stillingar/Stjórnborð, Keyra-gluggi og forrit í
  notendamöppu (AppLocker/Hugbúnaðartakmörkun myndi loka á leiki eins og Roblox, Minecraft eða Discord). Barn getur með
  Task Manager aðeins lokið sínum eigin forritum, ekki PaCo.
- Uppsetningarforritið er ekki kóðaskráð, svo Windows SmartScreen sýnir viðvörun.

## Tilgreina öryggisgalla

Vinsamlegast ekki opinberlega sem Issue, heldur beint til rekstrarara geymslunnar.

<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Coincheap Sábháilteachta

Glacann PaCo le dhá namhaid: **ionsaitheoirí ón idirlíon** (tá an freastalaí inrochtana go poiblí) agus
**an páiste ag an ríomhaire** (cuntas Windows caighdeánach, fiosrach go teicniúil, rochtain fhisiceach ar an ríomhaire).

## Freastalaí

| Beart | Cur i bhfeidhm |
|---|---|
| Iompar | HTTPS amháin (TLS Kestrel féin le deimhniú Let's Encrypt, athlódáil uathoibríoch ag nuachóiriú), HSTS |
| Logáil isteach | ASP.NET Core Identity, PBKDF2-haiseanna pasfhocal, ≥ 12 carachtar sa phasfhocal |
| 2FA | TOTP (RFC 6238, m.sh. Google Authenticator), **riachtanach** do gach cuntas, 8 gcód éigeandála |
| Brútfhórsa | Glasáil cuntais tar éis 5 theip (15 nóiméad), teorainn ráta IP ar leathanaigh logála isteach agus API gléasanna |
| Cuntais | Níl féin-chláradh ann. Cruthaítear cuntais trí CLI (Sár-riarthóir) nó nasc cuireadh (7 lá, uair amháin). |
| Seisiúin | Fianáin `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; Token frith-chur i gcoinne bréagaithe do gach foirm; “logáil amach áit ar bith” |
| Scaradh teaghlaigh | Scagaire ceiste EF-Core domhanda ar `FamilyId` do **gach** tábla teaghlaigh (caighdeán: ní bhíonn aon rud le feiceáil), chomh maith le cosaint scríobhtha i `SaveChanges`, le tástálacha |
| Cosaint brabhsálaí | Polasaí Slábhrú Ábhair docht (gan scriptí inline), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Gléasanna | Token randamach féin do gach gléas (256 bit), ní stóráiltear ach an hais SHA-256. Cód péireála uair amháin, bailí ar feadh 24 uair. |
| Coimeádán | Rith mar neamh-root, córas comhad read-only, `no-new-privileges`, baintear gach cumas de |

## Aláraim, Grianghraif Scáin, Brúigh

| Ábhar | Cur i bhfeidhm |
|---|---|
| Sparántacht sonraí | Seiceáiltear eochairfhocail **ar an ríomhaire**. Ní théann ach buailtí le sliocht uasta 300 carachtar chuig an bhfreastalaí, ní comhráite iomlána riamh. Níl aon keylogger ann. |
| Grianghraif scáin | Ach ar chliceáil sainráite na dtuismitheoirí. Stóráiltear iad **criptithe** le Cosaint Sonraí ASP.NET lasmuigh de `wwwroot` agus scriostar tar éis 7 lá. Déantar an t-aistriú ach trí leathanaigh logáilte isteach le scagaire teaghlaigh: Tugann ID coimhthíoch nó buailte “níl ar fáil”. |
| IDanna | GUIDanna randamacha (122 bit). Ní thugann ID aithnidiúil rochtain fiú (scagaire teaghlaigh, tástáilte). |
| Uaslódáil | Is féidir le gléasanna uaslódáil ach amháin chuig iarratais oscailte a dteaghlaigh féin do pháiste féin, JPEG amháin, uasmhéid 6 MB. |
| Brúigh | Freastalaí ntfy féin: léamh gan ainm amháin, seachadadh le token PaCo amháin. Tá an téama in aghaidh an teaghlaigh rúnda (128 bit) agus is féidir é a rothlú. Níl aon ábhar i bhfógraí iPhone trí ntfy.sh. |

## Ríomhaire na bpáistí

| Ionsaí ag an bpáiste | Frithbheart |
|---|---|
| Clár a dhúnadh (Bainisteoir Tasc) | Rithidh an tseirbhís agus an gníomhaire seisiúin mar **SYSTEM**; ní féidir le cuntas caighdeánach iad a dhúnadh. Ath-thosaíonn an tseirbhís go huathoibríoch tar éis titim.
| Seirbhís a stopadh / a dhíshuiteáil | Teastaíonn cearta riarthóra. Nuair a dhíshuiteáiltear, cuirfear na tuismitheoirí ar an eolas. Mura dtagann PC ar ais ar líne ar chor ar bith (mar shampla, má tá PaCo múchta), gheobhaidh na tuismitheoirí teachtaireacht brú tar éis líon laethanta inbhuanaithe (7 de réir réamhshocraithe, in aghaidh an ghléis), agus ceann eile nuair a bheidh sé ar ais. Má tá an PC i líonra an fhreastalaí, aithníonn an faire roghnach sa bhaighlíonra tar éis 15 nóiméad go bhfuil an PC cumhachtaithe ach go bhfuil PaCo ciúin.
| Comhad rialacha a chur in eagar | Níl an t-eolaire `C:\ProgramData\PaCo` inléite ach ag SYSTEM/riarthóirí. Tá na rialacha **sínithe ag an bhfreastalaí** freisin (ECDSA P-256); diúltaítear rialacha atá manipuláilte nó coimhthíocha.
| Sonraí gléis a chóipeáil | Tá `device.bin` criptaithe agus ceangailte leis an PC seo trí DPAPI.
| Ceangal idirlín a bhriseadh | Bíonn na rialacha i bhfeidhm **as líne** fós. Déantar am a chomhaireamh go háitiúil agus tuairiscítear é níos déanaí. As líne, níl aon **am breise** ann, ach amháin trí chód díghlasála ó na tuismitheoirí.
| Clog / Crios ama a athrú | Ní cheadaítear do chuntais chaighdeánacha an clog a shocrú. Déantar neamhaird den chrios ama (baineann crios ama an teaghlaigh le feidhm). Tuairiscítear cloig atá curtha siar; ar líne, úsáidtear am an fhreastalaí.
| Freastalaí mícheart (athreoraíocht DNS/hosts, seachfhreastalaí féin, “freastalaí spásála” le níos mó ama) | Is TLS é an ceangal le seiceáil deimhnithe gnáth; tá seoladh an fhreastalaí cosanta i `C:\ProgramData\PaCo`, agus ní féidir comhad hosts a athrú ach ag riarthóirí. Chomh maith leis sin: Tá rialacha, am breise agus nuashonruithe **sínithe leis an eochair fhreastalaí** a stóráladh le linn péireála, agus ní bhaineann **am an fhreastalaí** le feidhm ach amháin má tá sé sínithe, ceangailte leis an ngléas agus uimhir randamach (Nonce) iarratais faoi leith – ní féidir le freastalaí mícheart rialacha ná am a fhalsú, ná freagraí sean a athdhéanamh. Diúltaítear am gan síniú agus cuirfear na tuismitheoirí ar an eolas.
| Cód díghlasála a thuar | 100.000 rogha, glas easpónantúil suas le 60 nóiméad tar éis 5 theip. Níl códanna bailí ach do pháiste amháin, lá amháin agus uair amháin.
| Scáileán glais a sheachaint (Alt+Tab, eochair Win, Bainisteoir Tasc) | Rithidh an scáileán glais ar **deasc Windows féin**. Níl cláir an pháiste inrochtana ann, agus athraíonn faire ar ais láithreach.
| Gníomhaire seisiúin a mhilleadh | Mura féidir an scáileán glais a thaispeáint, **dhílogáiltear** an páiste (fail closed).
| Mód sábháilteachta (mar shampla, Shift + Atosaigh → Réiteach Fhadhbanna → Socruithe Tosaithe, oibríonn sé gan pasfhocal riarthóra) | Tá an tseirbhís cláraithe don mhód sábháilteachta (le agus gan líonra) agus glasann sé sa mhód sin freisin – dearbhaithe i VM tástála. Cuirfear na tuismitheoirí ar an eolas gur tosaíodh an PC sa mhód sábháilteachta.
| Uirlisí córais (Eagarthóir Clártha, Ordúchán, PowerShell, Óstáin Scripteanna, winget) | Polasaí úsáideora Windows sa chuntas pháiste (mar atá in Eagarthóir Polasaí Grúpa): `DisableRegistryTools`, `DisableCMD` (leanann comhaid Batch ar aghaidh), scripteanna PowerShell as, Óstach Scripteanna Windows as, chomh maith le `DisallowRun` le gach clár glasáilte – diúltaíonn Windows an tosú le teachtaireacht. Má thosaíonn rud éigin fós, stopann PaCo é. Is féidir gach uirlis a ghlasáil agus a dhíghlasáil ar leith ar an suíomh gréasáin; leanann an polasaí cuí go huathoibríoch. Tá na heochracha inléite ag an bpáiste amháin; baineann PaCo a chuid luachanna go díreach má níl an cuntas ina chuntas pháiste a thuilleadh nó má dhíshuiteáiltear PaCo.
| Apps a shuiteáil féin (Microsoft Store, winget) | Tá an Store agus winget glasáilte de réir réamhshocraithe (is féidir iad a chasadh as ar an suíomh gréasáin in aghaidh an pháiste). Níl polasaí Windows “Store a dhíchumasú” éifeachtach ach i Enterprise/Education, mar sin glasann PaCo app Store féin.
| Clár glasáilte a athainmnigh | Seiceáiltear ainm comhaid bunaidh ó fhaisnéis leagan an Exe chomh maith.
| Brabhsálaí eile / Mód incognito | Polasaí brabhsálaí do Edge, Chrome agus Firefox (liostaí glasála, SafeSearch, gan InPrivate). Is féidir brabhsálaithe eile a ghlasáil. Tá na heochracha clártha inléite ag an bpáiste amháin.
| Cuntais iolracha / Athrú úsáideora | Monatóireacht ar gach seisiún ar leith. Feictear cuntais Windows nua ar an suíomh gréasáin.

## Seiceáil Slándála (Samhain 2026)

Thug pentest ar an bhfreastalaí (an láithreán gréasáin, cuntais, scaradh teaghlaigh, comhéadan gléis) agus seiceáil dochtúireachta ar an gcliant Windows gan aon bhearna chriticiúil; d’fhan scaradh teaghlaigh, cosaint CSRF, cosaint XSS agus ceannairí slándála slán in aghaidh na dtástálacha go léir. Ceartaíodh i measc eile:

- Déanann leabharlanna dúchasacha an chliaint a dhíphacáil sa chomhadán cosanta `C:\ProgramData\PaCo\bundle` in ionad sa chomhadán atá scríofa ag gach duine `C:\Windows\Temp` (bheadh sé indéanta DLL a chur isteach i bpróiseas SYSTEM roimhe seo).
- Scáileán glasála ar dheasc le hainm randamach, inrochtana ag SYSTEM amháin; éilíonn an tseirbhís deimhniú, mura bhfaightear é dílogtar an páiste. Má bhriseann an nasc le linn na glasa, dílogtar an páiste freisin.
- Comhadán sonraí: cruthaítear é arís ag an gcéad suiteáil agus glanfar é gach uair a thosaíonn sé (úinéirí coimhthíocha, ceadanna féin, nascanna). Nuashonruithe: gan leanúint nascanna, méid teoranta, comhad glasáilte go dtí an tús.
- Tá cineál ag doiciméid shínithe (rialacha, nuashonrú, am) agus ní féidir iad a mhalartú eatarthu.
- Códanna díghlasála: eochair in aghaidh an pháiste seachas in aghaidh an teaghlaigh; faigheann PC amháin eochracha a chuid páistí.
- Freastalaí: glactar le teimpléid ghléasanna mar théacsanna aitheanta le háiteoirí simplí amháin (roimhe seo d’fhéadfaidís leathanaigh a dhíchumasú), teorainneacha méide agus tréimhsí coimeádta do shonraí gléasanna, códanna fíordheimhnitheora bailí uair amháin amháin, seisiúin ar thaobh an fhreastalaí (cuireann logáil amach deireadh leo go cinnte), gan chonclúidí a tharraingt faoi chuntais atá ann, brúigh chuig an teaghlach má thugann oibreoir an fhreastalaí cuireadh do dhuine nó má chruthaíonn nasc rochtana, fíordheimhniú gléas sula léitear sonraí.
- Go rialta: anailís CodeQL agus seiceáil le haghaidh pacáistí leochaileacha (GitHub Actions, go seachtainiúil), Dependabot.

Curtha i bhfeidhm freisin (Samhain 2026):

- **Síniú scaoilte** le heochair as líne (ar an ríomhaire forbartha amháin); glacann an freastalaí le scaoilte shínithe amháin.
- **Rúndachtaí criptithe**: tá eochracha 2FA, códanna éigeandála, eochracha teaghlaigh agus eochracha sínithe stóráilte criptithe amháin; tá an slabhra eochrach criptithe leis an eochair mháistir ó `.env` (ní sa chomhadán sonraí). Stóráiltear pasfhocail mar hash neamh-inbhuanaithe i gcónaí – ní féidir le hoibreoir an fhreastalaí iad a léamh.
- **Fiafraí pasfhocal arís** sula gcruthaítear códanna éigeandála nua nó sula bhfoirmhínítear an aip fíordheimhnitheora arís.
- Is féidir leis an riarthóir sár-**an pasfhocal amháin**, **an 2FA amháin** nó **an dá rud** a athshocrú. Ní osclaíonn nasc pasfhocail an cuntas ina aonar riamh (fanann an 2FA riachtanach); faigheann an teaghlach teachtaireacht brúigh gach uair.
- **Cúltacaíocht oíche criptithe** ar NAS eile (féach docs/operations.md).

## Teorainneacha Aithnidiúla

- Is féidir le **rochtana fhisiceach le heolas riarthóra nó BIOS** (tosú ó USB, athshocrú clog BIOS) aon réiteach bogearraí a shárú. Mar sin, ba cheart pasfhocal BIOS agus pasfhocal riarthóra rúnda a bheith i bhfeidhm.
- Aithníonn **am staidéir** aipeanna staidéir de réir ainm an phróg agus cur síos na próige, agus leathanaigh gréasáin staidéir de réir an bharra seoltaí den bhrabhsálaí. D’fhéadfadh duine cur síos próige cluiche a athrú go saineolach chun é a cheilt mar aip staidéir.
- **Mód staidéir**: dúnann PaCo próisis le fuinneoga amháin a bhaineann leis an gcuntas páiste, chomh maith le seinnteoirí ceoil agus leabhair fhuaime aitheanta sa tráidire córais agus gach brabhsálaí uair amháin ag an tosú. Ní aithnífí seinnteoir anaithnid atá ag seinn sa chúlra gan fhuinneog. Glacann Firefox le “leathanaigh staidéir amháin” tar éis atosaithe (cuireann PaCo é sin ar bun ag tosú an mhóid staidéir). Aithníonn PaCo leathanaigh aonair de réir an bharra seoltaí; má athraíonn leathanach ábhair go hinneachd eile go hinmheánach (m.sh. físeán YouTube eile), dúnfar an táb.
- **Ríomhairí iolracha as líne ag an am céanna**: tá eolas ag gach ríomhaire ar úsáid na gcinn eile go dtí an teagmháil dheireanach amháin.
- Oibríonn **scagairí gréasáin** in Edge, Chrome agus Firefox. Le haghaidh scagaire líonra iomlán (gach gléas, fón póca san áireamh), is féidir scagaire DNS mar AdGuard Home a chur ar bun freisin.
- **Glasáilte go dheimhnithe**, chun an PC a choinneáil in úsáid: Bainisteoir Tascanna, Socruithe/Painéal Rialaithe, dialóg Rith agus cláir sa chomhadán úsáideora (d’fhéadfadh AppLocker/Srian Bogearraí cluichí mar Roblox, Minecraft nó Discord a bhlocáil). Ní féidir le páiste ach a chuid próiseanna féin a dhúnadh leis an mBainisteoir Tascanna, ní PaCo.
- Níl an t-instealladóir códshínithe, mar sin taispeánann Windows SmartScreen rabhadh.

## Tuairisc leochaileacht sábháilteachta

Ná tuairiscigh go poiblí mar cheist (issue), ach díreach chuig oibreoir an stórais.

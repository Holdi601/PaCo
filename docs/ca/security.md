<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Concepte de seguretat

PaCo assumeix dos adversaris: **atacant des d'Internet** (el servidor és accessible públicament) i
**el nen/a a l'ordinador** (compte estàndard de Windows, curiositat tècnica, accés físic a l'ordinador).

## Servidor

| Mesura | Implementació |
|---|---|
| Transport | Només HTTPS (TLS Kestrel propi amb certificat Let's Encrypt, recàrrega automàtica en renovar-lo), HSTS |
| Autenticació | ASP.NET Core Identity, hashes de contrasenya PBKDF2, contrasenya ≥ 12 caràcters |
| 2FA | TOTP (RFC 6238, p. ex. Google Authenticator), **obligatori** per a tots els comptes, 8 codis d'emergència |
| Força bruta | Bloqueig del compte després de 5 intents fallits (15 min), limitació de taxa per IP a les pàgines d'inici de sessió i l'API de dispositius |
| Comptes | No hi ha autoregistre. Els comptes es creen només mitjançant CLI (superadministrador) o enllaç d'invitació (7 dies, un sol ús). |
| Sessions | Galetes `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; token anti-falsificació per a tots els formularis; «tancar sessió a tot arreu» |
| Separació de clients | Filtre global de consulta EF Core sobre `FamilyId` per a **cada** taula familiar (per defecte: no es veu res), a més de protecció d'escriptura a `SaveChanges`, amb proves |
| Protecció del navegador | Política estricta de seguretat de contingut (sense scripts en línia), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Dispositius | Token aleatori propi per dispositiu (256 bits), només es desa el hash SHA-256. Codi d'emparellament d'un sol ús, vàlid 24 h. |
| Contenidor | S'executa com a no-root, sistema de fitxers de només lectura, `no-new-privileges`, totes les capacitats eliminades |

## Alarmes, captures de pantalla, notificacions push

| Tema | Implementació |
|---|---|
| Minimització de dades | Les paraules clau es comproven **a l'ordinador**. Al servidor només van coincidències amb un fragment màxim de 300 caràcters, mai xats sencers. No hi ha cap keylogger. |
| Captures de pantalla | Només en fer clic explícit dels pares/mares. Es desen **xifrades** fora de `wwwroot` mitjançant ASP.NET Data Protection i se suprimiran després de 7 dies. La recuperació es fa només a través d'una pàgina autenticada amb filtre familiar: una ID aliena o endevinada dona «no trobada». |
| IDs | GUIDs aleatoris (122 bits). Fins i tot una ID coneguda no dona accés (filtre familiar, provat). |
| Pujada de fitxers | Els dispositius només poden pujar fitxers per a sol·licituds obertes de la seva pròpia família per a un fill/a propi, només JPEG, màxim 6 MB. |
| Push | Servidor ntfy propi: lectura anònima només, enviament només amb el token de PaCo. El tema per família és secret (128 bits) i es pot rotar. Els despertadors d'iPhone a través de ntfy.sh no contenen contingut. |

## Ordinador dels infants

| Atac per part del nen | Contramedida |
|---|---|
| Tancar el programa (Administrador de tasques) | El servei i l'agent de sessió s'executen com a **SYSTEM**; un compte estàndard no pot tancar-los. El servei es reinicia automàticament després d'un bloqueig. |
| Aturar / desinstal·lar el servei | Requereix drets d'administrador. En una desinstal·lació, els pares són informats. Si un PC no torna a connectar-se (p. ex., PaCo apagat), els pares reben un missatge push després d'un nombre configurable de dies (per defecte 7, per dispositiu), i un altre tan bon punt el PC torna a estar disponible. Si el PC es troba a la xarxa del servidor, el vigilant opcional a la xarxa domèstica detecta en només 15 minuts que el PC està encès però PaCo no emet senyal. |
| Editar el fitxer de regles | La carpeta `C:\ProgramData\PaCo` només és llegible per SYSTEM/administradors. Les regles estan a més **firmades pel servidor** (ECDSA P-256); les regles manipulades o alienes són rebutjades. |
| Copiar dades del dispositiu | `device.bin` està xifrat amb DPAPI vinculat a aquest PC. |
| Desconnectar Internet | Les regles continuen aplicant-se **offline**. El temps es compta localment i s'informa posteriorment. Offline **no** hi ha temps addicional, excepte mitjançant un codi de desbloqueig dels pares. |
| Ajustar el rellotge / la zona horària | Els comptes estàndard no poden ajustar el rellotge. La zona horària s'ignora (s'aplica la zona horària de la família). Els rellotges endarrerits són reportats; online s'utilitza l'hora del servidor. |
| Servidor fals (redirecció DNS/hosts, proxy propi, „servidor fantasma“ amb més temps) | La connexió és TLS amb validació normal de certificats; l'adreça del servidor està protegida a `C:\ProgramData\PaCo`, i el fitxer hosts només és modificable per administradors. A més: les regles, el temps addicional i les actualitzacions estan **firmades amb la clau del servidor** emmagatzemada durant l'emparellament, i fins i tot l'**hora del servidor** només és vàlida si està firmada, vinculada al dispositiu i a un nombre aleatori (nonce) de cada sol·licitud – un servidor fals no pot falsificar regles ni temps, ni repetir respostes antigues. Les hores no firmades són descartades i reportades als pares. |
| Endevinar el codi de desbloqueig | 100.000 possibilitats, bloqueig exponencial fins a 60 minuts després de 5 intents fallits. Els codis només són vàlids per a un nen, un dia i una sola vegada. |
| Evitar la pantalla de bloqueig (Alt+Tab, tecla Win, Administrador de tasques) | La pantalla de bloqueig s'executa en un **escriptori Windows propi**. Els programes del nen no són accessibles allà, i un vigilant torna immediatament a la pantalla de bloqueig. |
| Sabotar l'agent de sessió | Si la pantalla de bloqueig no es pot mostrar, el nen és **desconnectat** (fail closed). |
| Mode segur (p. ex., Shift + Reinici → Solució de problemes → Configuració d'inici, funciona sense contrasenya d'administrador) | El servei està registrat per al mode segur (amb i sense xarxa) i bloqueja igualment – verificat en la VM de proves. Els pares són informats que el PC s'ha iniciat en mode segur. |
| Eines del sistema (Editor del registre, Símbol del sistema, PowerShell, Hosts d'scripts, winget) | Polítiques d'usuari de Windows al compte del nen (com a l'Editor de polítiques de grup): `DisableRegistryTools`, `DisableCMD` (els fitxers batch continuen funcionant), scripts de PowerShell desactivats, Windows Script Host desactivat, més `DisallowRun` amb tots els programes bloquejats – Windows denega l'inici amb un missatge. El que malgrat tot s'inicia, PaCo ho tanca. Cada eina es pot bloquejar i desbloquejar individualment al lloc web; la política corresponent segueix automàticament. Les claus només són llegibles pel nen; PaCo elimina exactament els seus valors quan el compte deixa de ser un compte infantil o quan PaCo es desinstal·la. |
| Instal·lar apps per si mateix (Microsoft Store, winget) | La botiga i winget estan bloquejats per defecte (es poden desactivar per nen al lloc web). La política de Windows „Desactivar la botiga“ només té efecte en Enterprise/Education, per això PaCo bloqueja l'aplicació de la botiga directament. |
| Canviar el nom d'un programa bloquejat | A més, es verifica el nom original del fitxer a partir de la informació de versió de l'exe. |
| Un altre navegador / mode incògnit | Polítiques de navegador per a Edge, Chrome i Firefox (llistes de bloqueig, SafeSearch, sense InPrivate). Altres navegadors es poden bloquejar. Les claus del registre només són llegibles pel nen. |
| Múltiples comptes / canvi d'usuari | Cada sessió és monitoritzada individualment. Els nous comptes de Windows apareixen al lloc web. |

## Revisió de seguretat (novembre 2026)

Una prova de penetració del servidor (lloc web, comptes, separació familiar, interfície de dispositius) i una revisió d'enduriment del client Windows no van revelar cap vulnerabilitat crítica; la separació familiar, la protecció CSRF, la protecció XSS i les capçaleres de seguretat van superar totes les proves. Es van corregir, entre altres:

- Les biblioteques natives del client es descomprimeixen a la carpeta protegida `C:\ProgramData\PaCo\bundle` en lloc de fer-ho a `C:\Windows\Temp`, que és accessible per a tothom
  (abors, era possible injectar DLLs en un procés SYSTEM).
- Pantalla de bloqueig en un escriptori amb nom aleatori, accessible només per a SYSTEM; el servei requereix una confirmació,
  si no, es tanca la sessió del nen. Si la connexió es trenca durant el bloqueig, també es tanca la sessió.
- Carpeta de dades: es crea nova en la primera instal·lació i es neteja a cada inici (propietaris aliens,
  permisos propis, enllaços). Actualitzacions: no seguir enllaços, mida limitada, fitxer bloquejat fins a l'inici.
- Els documents signats tenen un tipus (regles, actualització, hora) i no es poden intercanviar entre ells.
- Codis de desbloqueig: clau per nen en lloc de per família; un PC només rep les claus dels seus nens.
- Servidor: les plantilles dels dispositius només s'accepten com a textos coneguts amb espais reservats simples (abors podien
  bloquejar pàgines), límits de quantitat i períodes de conservació per a dades de dispositius, codis d'autenticador vàlids només una vegada,
  sessions al servidor (tancar sessió les finalitza realment), no es pot deduir l'existència de comptes, notificació push a la família
  quan l'administrador del servidor convida algú o crea un enllaç d'accés, autenticació de dispositius abans de llegir dades.
- Periòdicament: anàlisi CodeQL i comprovació de paquets vulnerables (GitHub Actions, setmanalment), Dependabot.

També implementat (novembre 2026):

- **Signatura de llançaments** amb una clau fora de línia (només a l'ordinador del desenvolupador); el servidor només accepta llançaments signats.
- **Secrets xifrats**: les claus de 2FA, els codis d'emergència, les claus familiars i les claus de signatura es guarden només
  xifrades; el magatzem de claus està xifrat amb la clau mestra del fitxer `.env` (no a la carpeta de dades).
  Les contrasenyes ja es guarden només com a hash irreversible – ni tan sols l'administrador del servidor les pot llegir.
- **Nova sol·licitud de contrasenya** abans de generar nous codis d'emergència o reconfigurar l'aplicació d'autenticador.
- El superadministrador només pot restablir **només la contrasenya**, **només la 2FA** o **ambdues**. Un enllaç de contrasenya mai
  obre el compte sol (la 2FA segueix sent necessària); la família rep una notificació push cada vegada.
- **Còpia de seguretat nocturna xifrada** a un segon NAS (vegeu docs/operations.md).

## Limitacions conegudes

- **Accés físic amb coneixements d'administrador o BIOS** (arrencar des d'USB, avançar el rellotge de la BIOS) pot
  neutralitzar qualsevol solució de programari. Per això cal una contrasenya de BIOS i una contrasenya secreta d'administrador.
- **Temps d'estudi** reconeix aplicacions educatives pel nom del programa i la descripció, pàgines web educatives per la barra
  d'adreces del navegador. Qui modifiqui deliberadament la descripció d'un joc podria disfressar-lo com a app educativa.
- **Mode estudi**: PaCo tanca només programes amb finestra que pertanyen al compte infantil, més reproductors de música i
  audiolibres coneguts a la safata del sistema i, a l'inici, tots els navegadors. Un reproductor desconegut que segueixi reproduint
  en segon pla sense finestra no seria detectat. Firefox aplica "només pàgines educatives" només després d'un reinici (que PaCo
  provoca quan s'inicia el mode estudi). PaCo reconeix pàgines individuals per la barra d'adreces; si una pàgina canvia internament a
  altres continguts (p. ex., un altre vídeo de YouTube), es tanca la pestanya.
- **Varios PCs offline simultàniament**: Cada PC coneix l'ús dels altres només fins a l'últim contacte.
- **Filtre web** funciona a Edge, Chrome i Firefox. Per a un filtre de xarxa complet (tots els dispositius, inclosos mòbils) es pot
  utilitzar addicionalment un filtre DNS com AdGuard Home.
- **Deliberadament no bloquejats**, perquè el PC segueixi sent útil: Gestor de tasques, Configuració/Control Panel, diàleg Executar i programes a la carpeta d'usuari (AppLocker/restricció de programari bloquejaria jocs com Roblox, Minecraft o Discord). Un nen només pot tancar els seus propis programes amb el Gestor de tasques, no PaCo.
- El programa d'instal·lació no està signat amb codi, per això Windows SmartScreen mostra una advertència.

## Informar d'una vulnerabilitat

No ho publiqueu públicament com a issue, sinó directament a l'administrador del repositori.

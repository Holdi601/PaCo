<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Configuració de l'ordinador dels nens (guia per a pares)

Durada: uns 5 minuts. Necessites l'ordinador del nen i el **compte d'administrador** en aquest ordinador.

## Comprovar abans

- **El nen té un compte propi de Windows**, que **no és administrador**. En el programa d'instal·lació pots convertir
  un compte infantil d'administrador en un compte estàndard amb una casella de selecció.
- Coneixes la contrasenya d'un **compte d'administrador** a l'ordinador (p. ex., el teu propi compte). El nen no l'ha de conèixer.
- Recomanat: A la configuració de Windows, elimina les restriccions de Microsoft Family per al nen perquè els
  dos sistemes no interfereixin entre si.

## Instal·lació

1. Inicia sessió a l'ordinador dels nens amb el **compte d'administrador**, no amb el compte del nen.
2. Obre el lloc web de PaCo → **Dispositius** → **Descarregar programa d'instal·lació**.
   El fitxer ja conté l'adreça del servidor i un codi d'enllaç únic (vàlid durant 24 hores).
3. Inicia `PaCo-Setup.exe` i respon **Sí** a la pregunta de Windows «Vols permetre canvis?».
   Si apareix «Windows ha protegit aquest equip»: **Més informació → Executar de totes maneres**.
4. Fes clic a **Connectar**.
5. Per a cada compte de Windows, selecciona a quin nen pertany o «cap nen» per als adults.
6. **Comprovació de seguretat**: PaCo comprova si el compte infantil és un compte estàndard, si els comptes d'administrador tenen contrasenya,
   si l'antivirus, el tallafocs i SmartScreen estan actius, etc. Amb la casella «Aplicar automàticament les correccions recomanades»
   marcada, PaCo soluciona el que pot solucionar per si mateix. **Els punts vermells sense solució automàtica cal resoldre'ls manualment**,
  sobretot posar una contrasenya a cada compte d'administrador.
7. **Instal·lar**. Fet.

Després, al lloc web, configura l'aplicació ntfy a **Notificacions del mòbil** perquè les alertes arribin immediatament al telèfon.

Les regles s'apliquen immediatament a tots els nens connectats i des de la propera connexió a tots els altres.

## Què veu el nen

- Un símbol d'escut a la barra de tasques, a baix a la dreta. Si hi passes el ratolí per sobre, mostra el temps restant.
- Avisos 10, 5 i 1 minut abans que s'esgoti el temps.
- Quan s'esgota el temps, segons la configuració:
  - **Pantalla de bloqueig**: El so es desactiva i apareix una pantalla negra. Només es pot continuar amb un
    codi de desbloqueig dels pares o amb temps addicional a través del lloc web. El nen també es pot tancar la sessió allà.
  - **Tancar sessió**: El so es desactiva i el nen tanca la sessió. Si torna a iniciar sessió, té 60 segons per
    introduir un codi de desbloqueig.

## Codi de desbloqueig

Al lloc web, al perfil del nen: **Codi de desbloqueig → Triar durada → Generar**. Es comunica el codi de 10 dígits al nen,
 p. ex., per telèfon. Només és vàlid avui, només per a aquest nen i només una vegada, i funciona **també sense Internet** a
 l'ordinador. Després de 5 intents incorrectes, l'entrada queda bloquejada durant uns minuts.

## Actualitzar / Eliminar

- **Actualitzar**: Inicia el nou programa d'instal·lació al compte d'administrador i tria **Actualitzar**. Totes
  les configuracions es mantenen.
- **Eliminar**: Primer, al lloc web, tria **Dispositius → Eliminar dispositiu**. Després, a l'ordinador, al compte d'administrador,
  elimina'l des de *Configuració → Aplicacions → PaCo Control Parental → Desinstal·lar*.

## Consells per a més seguretat

- Estableix una **contrasenya de BIOS/UEFI** i desactiva l'inici des d'USB. Si no, un nen amb coneixements tècnics pot
  alterar el rellotge al BIOS o iniciar un altre sistema.
- Cap nen ha de conèixer la contrasenya del compte d'administrador.
- Al lloc web, a **Regles → Internet**, activa l'opció «Bloquejar altres navegadors».

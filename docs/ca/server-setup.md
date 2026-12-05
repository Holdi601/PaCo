<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Configurar el servidor

El servidor de PaCo s'executa com un contenidor Docker en un servidor domèstic/NAS amb Linux. Gestiona HTTPS per si mateix, no cal
un proxy invers.

> **Més fàcil:** Per a Windows (Docker Desktop) i Linux hi ha una imatge preparada i un script de configuració que configura
> l'adreça DuckDNS, el certificat Let's Encrypt, l'alliberament de port UPnP, les notificacions push i el primer accés automàticament:
> [deploy/easy](easy-setup.md) (com a `PaCo-Server-Einfach.zip` en cada versió). Aquesta guia és la
> configuració manual, p. ex., amb un certificat propi.

## Requisits

- Servidor Linux amb Docker i Docker Compose
- Una adreça des de la qual el servidor sigui accessible des d'Internet, p. ex., DynDNS com DuckDNS
- Un certificat TLS vàlid per a aquesta adreça en fitxers PEM (cadena de certificats i clau privada), p. ex., de
  Let's Encrypt mitjançant `acme.sh` amb repte DNS
- Un port TCP lliure, redirigit al servidor des del router (per defecte: `8790`)

> Un certificat és vàlid per al **nom**, no per al port. Si ja tens un certificat per al teu domini, p. ex., per a un altre
> servei, PaCo pot utilitzar els mateixos fitxers en mode **només lectura**.

## 1. Obtenir el codi i configurar-lo

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Variable | Significat |
|---|---|
| `PACO_PUBLIC_URL` | Adreça des de la qual els PCs dels nens accedeixen al servidor, p. ex., `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Port a l'amfitrió (redirecció del router a aquest port) |
| `PACO_TLS_DIR` | Carpeta amb els fitxers PEM (es munta en mode només lectura) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Noms dels fitxers de la cadena de certificats i la clau dins d'aquesta carpeta |
| `PACO_DATA_DIR` | Carpeta de dades (base de dades, claus de signatura). **Fes còpies de seguretat!** |
| `PACO_UID` / `PACO_GID` | Usuari propietari de la carpeta de dades i que pot llegir els fitxers TLS (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Clau mestra** (`openssl rand -base64 32`). Xifra tots els secrets emmagatzemats (2FA, codis d'emergència, claus familiars, claus de signatura). Deliberadament **no** es troba a la carpeta de dades – així una còpia de la carpeta de dades sola no té valor. Guarda-la també al gestor de contrasenyes. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Iniciar

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

La compilació triga uns minuts la primera vegada. Compila el servidor **i** l'instal·lador per a Windows.

En el primer inici, el servidor genera la **clau de signatura** `policy-signing-key.pem` a la carpeta de dades. Tots els PCs dels nens
confien exactament en aquesta clau. Si es perd, cal vincular tots els dispositius novament, per això ha d'estar inclosa
en la còpia de seguretat (vegeu [Operacions](operations.md)).

## Notificacions push (ntfy)

La pila Compose inicia a més un servidor [ntfy](https://ntfy.sh) propi (contenidor `paco-ntfy`). Només cal fer-ho una vegada:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Els usuaris anònims només poden **llegir**, l'enviament es fa només amb el token de PaCo. Cada família rep un tema secret i aleatori.
Els pares configuren l'aplicació mitjançant les **notificacions del mòbil** al lloc web (instruccions amb codi QR).

## Opcional: Vigilant a la xarxa domèstica

Si els PCs dels nens estan (almenys de vegades) a la **mateixa xarxa que el servidor**, un petit contenidor addicional
(`paco-lan-watch`) pot informar quan un PC està encès allà, però PaCo no en té constància – per exemple perquè s'ha apagat
o s'ha iniciat un altre sistema operatiu. Els pares reben una notificació push després de 15 minuts
(es pot desactivar per dispositiu). Per a PCs en altres xarxes, el vigilant no serveix de res – per a això hi ha l'avís
després d'uns dies sense contacte.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Com funciona: El vigilant consulta cada minut mitjançant ARP quines adreces de maquinari (MAC) responen a la xarxa – ARP
el respon qualsevol dispositiu encès, fins i tot darrere del tallafocs de Windows. Per això s'executa a la xarxa de l'amfitrió amb el
permís únic `NET_RAW` i només envia la llista d'adreces (amb token) a PaCo. PaCo les compara amb les adreces que informen els seus propis PCs
i no emmagatzema res sobre altres dispositius. Abans de la suspensió, el PC es desconnecta breument perquè una targeta de xarxa que continua
responent durant el son no provoqui una falsa alarma. Amb `PaCo__LanSilentMinutes` es pot canviar el temps d'espera.

## 3. Router

Redirigeix els ports TCP `PACO_PORT` (lloc web, per defecte 8790) i `PACO_NTFY_PORT` (push, per defecte 8792) al servidor. Prova des de fora,
p. ex., des del mòbil sense Wi-Fi:
`https://<adreça>:8790` ha de mostrar la pàgina d'inici de sessió, amb un cadenat vàlid.

## 4. Crear el superadministrador

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

La sortida conté una **contrasenya provisional**. En el primer inici de sessió has de:

1. definir una contrasenya pròpia (mínim 12 caràcters) i
2. configurar una aplicació d'autenticador (Google Authenticator, Microsoft Authenticator, Aegis …) i anotar els codis d'emergència.

Has perdut l'accés? `admin-reset` restableix la contrasenya i el 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Convidar pares

**Administració → Convidar pares**: Introduïu el nom, el correu electrònic i la família (nova o existent) i envieu l'enllaç generat,
p. ex., mitjançant un missatger instantani. L'enllaç és vàlid durant 7 dies i funciona només una vegada. Així els pares defineixen la seva
contrasenya i configuren el 2FA.

## Actualitzacions

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Els canvis a la base de dades s'apliquen automàticament en iniciar. Actualitzeu els PCs dels nens executant el nou
instal·lador al PC i seleccionant **Actualitzar** (vegeu [PC dels nens](client-install.md)).

<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Configurar el servidor

El servidor de PaCo se ejecuta como un contenedor Docker en un servidor doméstico/NAS con Linux. Él mismo habla HTTPS, por lo que no es necesario un proxy inverso.

> **Es más fácil:** Para Windows (Docker Desktop) y Linux hay una imagen lista para usar y un script de configuración que configura automáticamente la dirección de DuckDNS, el certificado de Let's Encrypt, la reenvío de puertos UPnP, las notificaciones push y el primer acceso:
> [deploy/easy](easy-setup.md) (como `PaCo-Server-Einfach.zip` en cada release). Las instrucciones aquí describen el método manual, por ejemplo, con tu propio certificado.

## Requisitos previos

- Servidor Linux con Docker y Docker Compose
- Una dirección a la que el servidor sea accesible desde Internet, p. ej., DynDNS como DuckDNS
- Un certificado TLS válido para esta dirección en formato PEM (cadena de certificados y clave privada), p. ej., de Let's Encrypt mediante `acme.sh` con desafío DNS
- Un puerto TCP libre, reenviado al servidor desde el router (predeterminado: `8790`)

> Un certificado es válido para el **nombre**, no para el puerto. Si ya tienes un certificado para tu dominio, p. ej., para otro servicio, PaCo puede usar los mismos archivos con permisos de **solo lectura**.

## 1. Obtener el código y configurarlo

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Variable | Significado |
|---|---|
| `PACO_PUBLIC_URL` | Dirección a la que los PC de los niños acceden al servidor, p. ej., `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | Puerto en el host (reenvío del router a este puerto) |
| `PACO_TLS_DIR` | Carpeta con los archivos PEM (se monta como solo lectura) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Nombres de archivo de la cadena de certificados y la clave en esta carpeta |
| `PACO_DATA_DIR` | Carpeta de datos (base de datos, claves de firma). **¡Haz una copia de seguridad!** |
| `PACO_UID` / `PACO_GID` | Usuario al que pertenece la carpeta de datos y que puede leer los archivos TLS (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Clave maestra** (`openssl rand -base64 32`). Cifra todos los secretos almacenados (2FA, códigos de emergencia, claves familiares, claves de firma). Deliberadamente **no** está en la carpeta de datos; así, una copia de seguridad de la carpeta de datos sola no sirve de nada. Guárdala además en un gestor de contraseñas. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Iniciar

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

La compilación tarda unos minutos la primera vez. Compila el servidor **y** el instalador para Windows.

En el primer inicio, el servidor genera la **clave de firma** `policy-signing-key.pem` en la carpeta de datos. Todos los PC de los niños confían exactamente en esta clave. Si se pierde, todos los dispositivos deberán volver a vincularse, por lo que debe incluirse en la copia de seguridad (consulta [Operación](operations.md)).

## Notificaciones push (ntfy)

El stack de Compose inicia además un servidor [ntfy](https://ntfy.sh) propio (contenedor `paco-ntfy`). Una sola vez:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Los usuarios anónimos solo pueden **leer**; el envío se realiza únicamente con el token de PaCo. Cada familia obtiene un tema secreto y aleatorio. Los padres configuran la aplicación mediante **Notificaciones en el móvil** en el sitio web (instrucciones con código QR).

## Opcional: Vigilante en la red doméstica

Si los PC de los niños están (al menos a veces) en la **misma red que el servidor**, un pequeño contenedor adicional (`paco-lan-watch`) puede informar si un PC está encendido allí pero PaCo no tiene conocimiento de ello, por ejemplo, porque se apagó o se inició otro sistema operativo. Los padres recibirán entonces una notificación push tras 15 minutos (se puede desactivar por dispositivo). Para PCs en otras redes, el vigilante no sirve de nada; para eso existe la advertencia tras varios días sin contacto.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Cómo funciona: El vigilante consulta cada minuto mediante ARP qué direcciones de hardware (MAC) responden en la red. Cualquier dispositivo encendido responde a ARP, incluso detrás del firewall de Windows. Por ello, se ejecuta en la red del host con el único permiso `NET_RAW` y solo envía la lista de direcciones (con token) a PaCo. PaCo las compara con las direcciones que informan sus propios PCs y no guarda nada sobre otros dispositivos. Antes de entrar en suspensión, el PC se desconecta brevemente para evitar falsas alarmas si una tarjeta de red sigue respondiendo durante el sueño. Con `PaCo__LanSilentMinutes` puedes cambiar el tiempo de espera.

## 3. Router

Reenvía los puertos TCP `PACO_PORT` (sitio web, predeterminado 8790) y `PACO_NTFY_PORT` (push, predeterminado 8792) al servidor. Prueba desde el exterior, p. ej., desde el móvil sin Wi-Fi:
`https://<adresse>:8790` debe mostrar la página de inicio de sesión, con un símbolo de candado válido.

## 4. Crear superadministrador

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

La salida contiene una **contraseña provisional**. En el primer inicio de sesión debes:

1. establecer tu propia contraseña (mínimo 12 caracteres) y
2. configurar una aplicación de autenticación (Google Authenticator, Microsoft Authenticator, Aegis…) y anotar los códigos de emergencia.

¿Perdiste el acceso? `admin-reset` restablece la contraseña y la 2FA:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Invitar a los padres

**Administración → Invitar padres**: introduce el nombre, correo electrónico y familia (nueva o existente) y envía el enlace generado, p. ej., mediante un mensajero. El enlace es válido durante 7 días y solo funciona una vez. Así, los padres establecen su contraseña y configuran la 2FA.

## Actualizaciones

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Los cambios en la base de datos se aplican automáticamente al iniciar. Actualizas los PC de los niños iniciando el nuevo instalador en el PC y eligiendo **Actualizar** (consulta [PC del niño](client-install.md)).

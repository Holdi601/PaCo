<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – configuración sencilla

Para padres sin conocimientos técnicos: el servidor se ejecuta en un PC o un pequeño servidor doméstico que esté encendido siempre que sea posible
(PC con Windows, equipo Linux, Raspberry Pi 4/5, NAS con Docker). Un script solicita todo lo necesario. Configura por sí solo la dirección, el certificado,
la apertura de puertos y las notificaciones push.

## Qué necesitas

- **Docker**: en Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), en Linux Docker con Compose
- **Una cuenta gratuita de DuckDNS**: [duckdns.org](https://www.duckdns.org), registro p. ej. con Google o GitHub.
  Allí creas un nombre, p. ej. `familie-mueller-paco`, y copias el **Token**.
  - **¿Ya tienes DuckDNS para Home Assistant?** Entonces usa el mismo Token y crea simplemente un *segundo* nombre para
    PaCo (hasta 5 nombres son gratuitos). Home Assistant seguirá funcionando sin cambios.
- **Un router con UPnP**, o bien habilitas manualmente dos puertos (ver abajo).

## Configuración

1. Guarda esta carpeta en algún lugar permanente, p. ej. `C:\PaCo-Server` o `~/paco-server`.
2. Inicia:
   - **Windows**: doble clic en **`setup.cmd`**
   - **Linux**: `sh setup.sh`
3. Introduce el nombre de DuckDNS, el Token y tu dirección de correo electrónico. Tras 2–5 minutos, el script muestra la dirección de la página de PaCo
   y tu contraseña provisional.
4. **Importante:** copia el contenido del archivo `.env` a tu gestor de contraseñas. Contiene la clave maestra.

Después, inicia sesión en la página de PaCo, crea los perfiles de los niños e instala PaCo en sus PCs.

## Router

El script habilita los puertos **8790** (PaCo) y **8792** (Push) mediante UPnP. Si esto no funciona:

- **FRITZ!Box**: activa *Red doméstica → Red → Ajustes de red →* “Transmitir información de estado a través de UPnP”,
  y en *Internet → Reglas de acceso →* establece para el PC del servidor “Permitir reglas de acceso independientes para este dispositivo”.
  O bien crea manualmente dos reglas de acceso (TCP 8790 y 8792) para este PC allí.
- **Otros routers**: busca en el manual “UPnP” o “Redirección de puertos”.
- Si el script informa **“no hay IPv4 pública propia”** (DS-Lite/CGNAT, p. ej. en algunas conexiones por cable y fibra óptica),
  no se puede acceder al servidor desde el exterior. Solicita una dirección IPv4 pública a tu proveedor; esto suele ser gratuito.

## Información útil

- **Actualizaciones**: vuelve a iniciar `setup.cmd` o `setup.sh`. Se descargará la nueva imagen, los ajustes se conservan.
- **El PC del servidor debería permanecer encendido.** Si está apagado, en los PCs de los niños siguen vigentes las últimas reglas conocidas.
  Los cambios y avisos solo llegarán cuando vuelva a estar operativo. En Windows, desactiva la hibernación en el plan de energía.
  Docker Desktop se inicia automáticamente tras el inicio de sesión en Windows.
- **Los datos** se encuentran en volúmenes de Docker (`paco-server_paco-data`, etc.), no en esta carpeta. Bórralos solo con `docker compose down -v`.
- **Problemas**: `docker compose logs duckdns` muestra la dirección y el certificado, `docker compose logs paco` muestra el servidor.

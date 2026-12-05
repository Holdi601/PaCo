<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Concepto de seguridad

PaCo parte de dos tipos de adversarios: **atacantes desde Internet** (el servidor es accesible públicamente) y
**el niño en el PC** (cuenta estándar de Windows, curiosidad técnica, acceso físico al PC).

## Servidor

| Medida | Implementación |
|---|---|
| Transporte | Solo HTTPS (Kestrel-TLS propio con certificado Let's Encrypt, recarga automática al renovarse), HSTS |
| Inicio de sesión | ASP.NET Core Identity, hashes de contraseña PBKDF2, contraseña ≥ 12 caracteres |
| 2FA | TOTP (RFC 6238, p. ej., Google Authenticator), **obligatorio** para todas las cuentas, 8 códigos de emergencia |
| Fuerza bruta | Bloqueo de cuenta tras 5 intentos fallidos (15 min), límite de tasa por IP en páginas de inicio de sesión y API de dispositivos |
| Cuentas | No hay autoinscripción. Las cuentas se crean solo mediante CLI (superadministrador) o enlace de invitación (7 días, un solo uso). |
| Sesiones | Cookies `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict`; token anti-falsificación para todos los formularios; «cerrar sesión en todas partes» |
| Separación de inquilinos | Filtro global de consultas EF-Core sobre `FamilyId` para **cada** tabla de familia (por defecto: nada visible), además protección contra escritura en `SaveChanges`, con pruebas |
| Protección del navegador | Content-Security-Policy estricta (sin scripts en línea), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Dispositivos | Token aleatorio propio por dispositivo (256 bits), solo se almacena el hash SHA-256. Código de vinculación de un solo uso, válido durante 24 h. |
| Contenedor | Se ejecuta como no root, sistema de archivos de solo lectura, `no-new-privileges`, todas las capacidades eliminadas |

## Alertas, capturas de pantalla, notificaciones push

| Tema | Implementación |
|---|---|
| Minimización de datos | Las palabras clave se verifican **en el PC**. Al servidor solo van coincidencias con un fragmento máximo de 300 caracteres, nunca chats completos. No hay keylogger. |
| Capturas de pantalla | Solo mediante clic expreso de los padres. Se guardan **cifradas** fuera de `wwwroot` usando ASP.NET Data Protection y se eliminan tras 7 días. La recuperación solo funciona a través de una página autenticada con filtro por familia: una ID ajena o adivinada devuelve «no encontrada». |
| IDs | GUID aleatorios (122 bits). Incluso una ID conocida no otorga acceso (filtro por familia, probado). |
| Subida | Los dispositivos solo pueden subir archivos para solicitudes abiertas de su propia familia y para un niño propio, solo JPEG, máx. 6 MB. |
| Push | Servidor ntfy propio: lectura anónima permitida, envío solo con el token de PaCo. El tema por familia es secreto (128 bits) y puede rotarse. Las notificaciones push de iPhone a través de ntfy.sh no contienen contenido. |

## PC de los niños

| Ataque del niño | Contramedida |
|---|---|
| Terminar el programa (Administrador de tareas) | El servicio y el agente de sesión se ejecutan como **SYSTEM**; una cuenta estándar no puede terminarlos. El servicio se reinicia automáticamente tras un fallo. |
| Detener / desinstalar el servicio | Requiere derechos de administrador. Al desinstalar, se informa a los padres. Si un PC no se conecta en absoluto (p. ej., PaCo apagado), los padres reciben una notificación push tras un número configurable de días (por defecto 7, por dispositivo), y otra cuando vuelve a estar disponible. Si el PC está en la red del servidor, el guardián opcional de la red doméstica detecta ya a los 15 minutos que el PC está encendido pero PaCo no responde. |
| Editar el archivo de reglas | La carpeta `C:\ProgramData\PaCo` solo es legible por SYSTEM/administradores. Las reglas están además **firmadas por el servidor** (ECDSA P-256); las reglas manipuladas o ajenas se rechazan. |
| Copiar datos del dispositivo | `device.bin` está cifrado con DPAPI vinculado a este PC. |
| Desconectar de Internet | Las reglas siguen vigentes **sin conexión**. El tiempo se cuenta localmente y se informa después. Sin conexión **no** hay tiempo adicional, salvo mediante un código de desbloqueo de los padres. |
| Ajustar el reloj / zona horaria | Las cuentas estándar no pueden ajustar el reloj. La zona horaria se ignora (rige la zona horaria de la familia). Los relojes retrasados se notifican; en línea se usa la hora del servidor. |
| Servidor falso (redirección DNS/hosts, proxy propio, «servidor simulacro» con más tiempo) | La conexión es TLS con verificación normal de certificados; la dirección del servidor está protegida en `C:\ProgramData\PaCo`, y el archivo hosts solo puede modificarse por administradores. Además: las reglas, el tiempo adicional y las actualizaciones están **firmadas con la clave del servidor** guardada al vincular, y también la **hora del servidor** solo es válida si está firmada, vinculada al dispositivo y a un número aleatorio (nonce) de cada solicitud – un servidor falso no puede falsificar reglas ni tiempo, ni repetir respuestas antiguas. El tiempo sin firmar se descarta y se notifica a los padres. |
| Adivinar el código de desbloqueo | 100.000 posibilidades, tras 5 intentos fallidos bloqueo exponencial hasta 60 min. Los códigos solo son válidos para un niño, un día y una vez. |
| Saltar la pantalla de bloqueo (Alt+Tab, tecla Win, Administrador de tareas) | La pantalla de bloqueo se ejecuta en un **escritorio Windows propio**. Los programas del niño no son accesibles allí, y un guardián cambia inmediatamente de vuelta. |
| Sabotear el agente de sesión | Si la pantalla de bloqueo no puede mostrarse, el niño es **desconectado** (fail closed). |
| Modo seguro (p. ej., Mayús + Reiniciar → Solución de problemas → Opciones de inicio, funciona sin contraseña de administrador) | El servicio está registrado para el modo seguro (con y sin red) y bloquea igual – probado en la VM de pruebas. Se notifica a los padres que el PC se inició en modo seguro. |
| Herramientas del sistema (Editor del Registro, Símbolo del sistema, PowerShell, hosts de scripts, winget) | Directivas de usuario de Windows en la cuenta del niño (como en el Editor de directivas de grupo): `DisableRegistryTools`, `DisableCMD` (los archivos batch siguen funcionando), scripts de PowerShell desactivados, Windows Script Host desactivado, además `DisallowRun` con todos los programas bloqueados – Windows deniega el inicio con un mensaje. Lo que aun así se inicie, PaCo lo termina. Cada herramienta puede bloquearse y desbloquearse individualmente en la web; la directiva correspondiente se aplica automáticamente. Las claves son solo legibles para el niño; PaCo elimina exactamente sus valores cuando la cuenta deja de ser una cuenta infantil o cuando se desinstala PaCo. |
| Instalar apps por sí mismo (Microsoft Store, winget) | La tienda y winget están bloqueados por defecto (desactivables por niño en la web). La directiva de Windows «Desactivar la Tienda» solo funciona en Enterprise/Education, por eso PaCo bloquea la app de la tienda directamente. |
| Renombrar un programa bloqueado | Además se comprueba el nombre original del archivo desde la información de versión del exe. |
| Otro navegador / incógnito | Directivas de navegador para Edge, Chrome y Firefox (listas de bloqueo, SafeSearch, sin InPrivate). Otros navegadores pueden bloquearse. Las claves del registro son solo legibles para el niño. |
| Varias cuentas / cambio de usuario | Cada sesión se supervisa individualmente. Las nuevas cuentas de Windows aparecen en la web. |

## Prueba de seguridad (noviembre de 2026)

Una prueba de penetración del servidor (web, cuentas, separación familiar, interfaz de dispositivos) y una revisión de endurecimiento del
cliente de Windows no revelaron brechas críticas; la separación familiar, la protección CSRF, la protección XSS y las cabeceras de seguridad resistieron
todas las pruebas. Se corrigieron, entre otros:

- Las bibliotecas nativas del cliente se extraen en la carpeta protegida `C:\ProgramData\PaCo\bundle` en lugar de en `C:\Windows\Temp`, que es escribible por todos (antes era posible inyectar DLLs en un proceso SYSTEM).
- Pantalla de bloqueo en un escritorio con nombre aleatorio, accesible solo para SYSTEM; el servicio exige una confirmación,
  de lo contrario se cierra la sesión del niño. Si la conexión se interrumpe durante el bloqueo, también se cierra la sesión.
- Carpeta de datos: se crea nueva en la instalación inicial y se limpia en cada inicio (propietarios ajenos, permisos propios,
  enlaces simbólicos). Actualizaciones: no seguir enlaces simbólicos, tamaño limitado, archivo bloqueado hasta el inicio.
- Los documentos firmados tienen un tipo (reglas, actualización, hora) y no pueden intercambiarse entre sí.
- Códigos de desbloqueo: clave por niño en lugar de por familia; un PC solo recibe las claves de sus niños.
- Servidor: las plantillas de dispositivos solo se aceptan como textos conocidos con marcadores de posición simples (antes
  podían bloquear páginas), límites de cantidad y plazos de retención para datos de dispositivos, códigos de autenticador válidos solo una vez,
  sesiones gestionadas en el servidor (cerrar sesión las finaliza realmente), no se puede deducir la existencia de cuentas, notificación push a la familia
  cuando el operador del servidor invita a alguien o crea un enlace de acceso, autenticación de dispositivos antes de leer datos.
- Periódicamente: análisis CodeQL y comprobación de paquetes vulnerables (GitHub Actions, semanalmente), Dependabot.

También implementado (noviembre de 2026):

- **Firma de versiones** con una clave offline (solo en el PC del desarrollador); el servidor solo acepta versiones firmadas.
- **Secretos cifrados**: las claves de 2FA, los códigos de emergencia, las claves familiares y las claves de firma se almacenan solo
  cifradas; el llavero está cifrado con la clave maestra de `.env` (no en la carpeta de datos).
  Las contraseñas ya se guardan únicamente como hash irreversible – ni siquiera el operador del servidor puede leerlas.
- **Solicitud de contraseña** antes de generar nuevos códigos de emergencia o reconfigurar la app de autenticación.
- El superadministrador puede restablecer **solo la contraseña**, **solo la 2FA** o **ambas**. Un enlace de contraseña nunca
  abre la cuenta por sí solo (la 2FA sigue siendo necesaria); la familia recibe una notificación push en cada caso.
- **Copia de seguridad nocturna cifrada** en un segundo NAS (ver docs/operations.md).

## Limitaciones conocidas

- **Acceso físico con conocimientos de administrador o BIOS** (arranque desde USB, adelantar el reloj de la BIOS) puede
  anular cualquier solución de software. Por eso se recomienda una contraseña de BIOS y una contraseña de administrador secreta.
- **Tiempo de estudio** detecta apps de estudio por el nombre del programa y su descripción, y sitios web de estudio por la barra de direcciones del
  navegador. Quien modifique deliberadamente la descripción de un juego podría disfrazarlo como app de estudio.
- **Modo de estudio**: PaCo solo cierra programas con ventana que pertenezcan a la cuenta del niño, además de reproductores de música y audiolibros conocidos en el área de notificación
  y todos los navegadores al inicio. Un reproductor desconocido que siga reproduciendo en segundo plano sin ventana
  no sería detectado. Firefox aplica "solo sitios de estudio" tras reiniciar (PaCo lo provoca al iniciar el modo de estudio). PaCo identifica páginas individuales por la barra de direcciones; si una página cambia internamente a
  otros contenidos (p. ej., otro vídeo de YouTube), se cierra la pestaña.
- **Varios PCs sin conexión simultáneamente**: Cada PC solo conoce el uso de los demás hasta su última conexión.
- **Filtro web** funciona en Edge, Chrome y Firefox. Para un filtro a nivel de red (todos los dispositivos, incluidos móviles) se puede
  usar además un filtro DNS como AdGuard Home.
- **Deliberadamente no bloqueado**, para mantener el PC utilizable: Administrador de tareas, Configuración/Panel de control, cuadro Ejecutar y programas en la carpeta de usuario (AppLocker/restricción de software bloquearía juegos como Roblox, Minecraft o Discord). Un niño solo puede cerrar sus propios programas con el Administrador de tareas, no PaCo.
- El instalador no está firmado digitalmente, por lo que Windows SmartScreen muestra una advertencia.

## Informar de una vulnerabilidad

Por favor, no la informes públicamente como un issue, sino directamente al operador del repositorio.

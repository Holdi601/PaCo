<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Configurar el PC de los niños (guía para padres)

Duración: aprox. 5 minutos. Necesitas el PC del niño y la **cuenta de administrador** en ese PC.

## Comprobaciones previas

- **El niño tiene su propia cuenta de Windows**, que **no es de administrador**. En el instalador puedes convertir una
  cuenta infantil de administrador en una cuenta estándar marcando una casilla.
- Conoces la contraseña de una **cuenta de administrador** en el PC (p. ej., tu propia cuenta). El niño no debe conocerla.
- Recomendado: En los ajustes de Windows, elimina las restricciones de Microsoft Family para el niño, para que ambos
  sistemas no interfieran entre sí.

## Instalación

1. Inicia sesión en el PC del niño con la **cuenta de administrador**, no con la cuenta del niño.
2. Abre la web de PaCo → **Dispositivos** → **Descargar instalador**.
   El archivo ya contiene la dirección del servidor y un código de vinculación único (válido durante 24 horas).
3. Ejecuta `PaCo-Setup.exe` y responde **Sí** a la pregunta de Windows «¿Permitir cambios?».
   Si aparece «Windows ha protegido este equipo»: **Más información → Ejecutar de todos modos**.
4. Haz clic en **Conectar**.
5. Para cada cuenta de Windows, selecciona a qué niño pertenece, o elige «ningún niño» para adultos.
6. **Comprobación de seguridad**: PaCo verifica si la cuenta del niño es estándar, si las cuentas de administrador tienen
   contraseña, si el antivirus, el firewall y SmartScreen están activos, etc. Marcando la casilla «Aplicar automáticamente
   las correcciones recomendadas», PaCo soluciona lo que puede por sí mismo. **Los puntos rojos sin solución automática,
  resuélvelos tú mismo**, especialmente una contraseña para cada cuenta de administrador.
7. **Instalar**. Listo.

Después, en la web, configura la aplicación ntfy en **Notificaciones móviles** para que las alertas lleguen inmediatamente al móvil.

Las reglas se aplican inmediatamente a todos los niños conectados y, desde el siguiente inicio de sesión, a todos los demás.

## Lo que ve el niño

- Un icono de escudo en la bandeja del sistema (abajo a la derecha). Al pasar el ratón por encima, muestra el tiempo restante.
- Avisos 10, 5 y 1 minuto antes de que finalice el tiempo.
- Al agotarse el tiempo, según la configuración:
  - **Pantalla de bloqueo**: Se silencia el sonido y aparece una pantalla negra. Solo se puede continuar con un
    código de desbloqueo de los padres o con tiempo adicional desde la web. El niño también puede cerrar sesión allí.
  - **Cerrar sesión**: Se silencia el sonido y se cierra la sesión del niño. Si vuelve a iniciar sesión, tiene 60 segundos para
    introducir un código de desbloqueo.

## Código de desbloqueo

En la web, en el perfil del niño: **Código de desbloqueo → Elegir duración → Generar**. Se le dice al niño el código de 10 dígitos,
por ejemplo, por teléfono. Solo es válido para hoy, solo para este niño y solo una vez, y funciona **incluso sin internet** en
el PC. Tras 5 intentos fallidos, la entrada se bloquea durante unos minutos.

## Actualizar / Eliminar

- **Actualizar**: Ejecuta el nuevo instalador con la cuenta de administrador y selecciona **Actualizar**. Todas las
  configuraciones se conservan.
- **Eliminar**: Primero, en la web, selecciona **Dispositivos → Eliminar dispositivo**. Después, en el PC, con la cuenta de administrador,
  ve a *Configuración → Aplicaciones → PaCo Control Parental → Desinstalar*.

## Consejos para mayor seguridad

- Establece una **contraseña de BIOS/UEFI** y desactiva el arranque desde USB. De lo contrario, un niño con conocimientos técnicos podría
  cambiar la hora en la BIOS o iniciar otro sistema.
- Ningún niño debe conocer la contraseña de la cuenta de administrador.
- En la web, en **Reglas → Internet**, activa la opción «Bloquear otros navegadores».

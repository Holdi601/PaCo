<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Operaciones, solución de problemas y copias de seguridad

## Registros

**Servidor**

```bash
docker logs --tail 200 -f paco
```

Se registran los inicios de sesión (también los fallidos, con la IP), los bloqueos de cuentas, las invitaciones, los emparejamientos y los errores.
Los registros rotan automáticamente (5 × 10 MB).

**PC del niño**

`C:\ProgramData\PaCo\paco.log` (solo legible como administrador, rota a los 2 MB). Contiene, entre otros:

- Inicio del servicio y versión, sesiones de niños detectadas, inicio y conexión del agente
- Cada bloqueo, desbloqueo, cierre de sesión y advertencia con el motivo
- Errores de sincronización (servidor no accesible…)
- Reglas aceptadas o rechazadas

Los eventos importantes (bloqueado, desconectado, código incorrecto, reloj alterado, error del agente) se notifican además al servidor.
Aparecen en la página web bajo **Estadísticas** del niño y como advertencia en el **Resumen**.

**En la página web:**

- **Dispositivos → 📋 Registro** (padres): todos los eventos del PC, filtrables por *posibles intentos de evasión*
  (reloj alterado, código incorrecto, programa bloqueado iniciado, modo seguro, uso sin Internet,
  cierre del programa de sesión…) y por *errores técnicos*. Con **„Obtener registro de diagnóstico“** el PC sube las últimas
  entradas de su `paco.log` (guardadas cifradas, se conservan las 3 últimas).
- **Administración → 🩺 Estado de los dispositivos** (superadministrador): versión, último contacto y errores técnicos de todos los dispositivos, sin
  datos de los niños.

Los errores del cliente se notifican automáticamente al servidor, como máximo 20 por hora y dispositivo.

Estado del servicio en el PC (PowerShell como administrador):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Problemas frecuentes

| Problema | Causa / Solución |
|---|---|
| Dispositivo «sin conexión» en la página web | El PC está apagado o no tiene Internet. Busca «Error de sincronización» en el registro. Las reglas siguen vigentes igualmente. |
| «+15 min» no funciona | El PC está sin conexión. En su lugar, dale al niño un **código de desbloqueo**. |
| No se supervisa al niño | Página web → Dispositivos: ¿Está la cuenta de Windows asignada al niño? |
| Advertencia «Derechos de administrador» | Convierte la cuenta del niño en una cuenta estándar (Configuración → Cuentas → Familia y otros usuarios). |
| Código de emparejamiento no válido | Es válido durante 24 h y solo se puede usar una vez. Descarga un nuevo instalador desde la página web. |
| Advertencia de SmartScreen durante la instalación | El programa no está firmado: *Más información → Ejecutar de todos modos*. |

## Actualizaciones del cliente

1. **Publicar una nueva versión** (desarrollador): incrementa `<Version>` en `Directory.Build.props`, haz commit,
   crea la etiqueta y envía (`git tag v1.2.0 && git push --tags`). GitHub Actions prueba, compila `PaCo-Setup.exe` y
   lo publica junto con la suma de verificación SHA-256 como versión (release).
   Después, en el PC del desarrollador **firmar**: `dotnet run tools/release/sign.cs -- release 1.2.0`. La clave
   privada solo está ahí (cifrada para el usuario de Windows); el servidor solo acepta versiones firmadas –
   una cuenta de GitHub comprometida por sí sola no puede instalar software en los PCs de los niños.
2. **Obtenerla en el servidor** (superadministrador): *Administración → Buscar actualizaciones en GitHub*. El servidor descarga la
   versión, verifica la suma de verificación y ofrece la versión a partir de ese momento, también para nuevas instalaciones.
3. **Distribuir**: *Administración → Actualizar todos los dispositivos* o por dispositivo desde los padres en
   *Dispositivos → Instalar actualización*.

Seguridad: Los PCs de los niños descargan actualizaciones **solo desde tu servidor**. Cada actualización viene con un manifiesto
(versión, SHA-256, tamaño) que el servidor firma con su clave de firma. El PC verifica la firma y la suma de verificación,
reemplaza el programa de forma atómica y reinicia el servicio. Si la nueva versión no se inicia, se restaura automáticamente
la anterior.

## Copia de seguridad

`deploy/backup/backup.sh` realiza cada noche una copia de seguridad **completa de la instalación** cifrada en un recurso compartido SMB
(por ejemplo, un segundo NAS): el directorio de PaCo incl. `deploy/.env` (todas las credenciales y la clave maestra), el
directorio de datos (base de datos – copiada de forma consistente durante la ejecución –, llavero, clave de firma cifrada,
capturas de pantalla) y los datos de ntfy.

- Cifrado: AES-256 (GPG, simétrico) con la **clave de copia de seguridad** `~/.paco-backup-key`. Esta clave
  **nunca** se copia al recurso compartido. **Guárdala en el gestor de contraseñas** – sin ella no se puede restaurar ninguna copia de seguridad.
  Incluso un recurso compartido abierto para invitados solo leería datos ilegibles con esto.
- Configuración en `~/.paco-backup.conf`, por ejemplo, `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- La transferencia SMB se realiza en una pequeña imagen Docker (`deploy/backup/Dockerfile`), no se instala nada en el host.
- Programación mediante `crontab -e`: `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Restaurar

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

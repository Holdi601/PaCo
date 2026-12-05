<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Desarrollo

## Requisitos previos

- .NET SDK 10 (consulta `global.json`)
- Windows para el cliente. El servidor también funciona en Linux y macOS.

## Compilar y probar

```bash
dotnet build PaCo.slnx
dotnet test
```

Las pruebas incluyen:

- **Núcleo**: Reglas de tiempo (cuota, ventanas de tiempo, tiempo adicional, códigos), códigos de desbloqueo (manipulación, día/niño incorrectos),
  verificación de firma, bloqueo por fuerza bruta
- **Servidor/API**: Vinculación (código de un solo uso), asignación de cuentas, sincronización con verificación de firma, rechazo de niños ajenos y
  tokens incorrectos, **separación de inquilinos**
- **Interfaz web de extremo a extremo**: Inicio de sesión de administrador con TOTP → invitación → contraseña + 2FA → crear niño → reglas →
  tiempo adicional, código de desbloqueo, bloqueo → todas las páginas. Además, un bloqueo de cuenta tras intentos fallidos.

Para el cliente de Windows hay además una prueba en VM (instalación, paso del tiempo, bloqueo, cierre de sesión), consulta
`tests/e2e-vm/` (pendiente).

## Iniciar el servidor localmente

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Los datos se guardan en `src/PaCo.Server/paco-data/` (ignorado por git).

## Cliente

Un único `PaCo.exe` con varios roles:

| Llamada | Rol |
|---|---|
| `PaCo.exe` | Asistente de instalación (doble clic, solicita derechos de administrador) |
| `PaCo.exe --service` | Servicio de Windows (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Agente de sesión, iniciado por el servicio como SYSTEM en la sesión del niño |
| `PaCo.exe --uninstall` | Desinstalación |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Instalación desatendida |

Publicar como archivo único autónomo (incluye el tiempo de ejecución .NET):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

La compilación con Docker lo hace automáticamente y coloca el archivo como `PaCo-Setup.exe` en la imagen del servidor. Al descargar,
adjunta la dirección del servidor y el código de vinculación al archivo (`SetupPayload`).

## Traducciones

El idioma fuente es el alemán. El texto alemán es a la vez la clave (como en gettext):

- Sitio web: `@T("…")` / `@F("… {0}", x)` en Razor, `Ui.T` / `Ui.F` en C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Cliente: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Textos comunes (eventos, comprobación de seguridad, categorías de alarma, oferta de ayuda): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Palabras clave de alarma por idioma: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Las tablas de etiquetas están entre `// i18n-keys:start <katalog>` y `// i18n-keys:end`.

El cliente guarda los eventos con plantilla y argumentos (`LocText`) para que el sitio web los muestre en el idioma del
padre correspondiente. Los mensajes push se envían en el idioma elegido por la mayoría de los padres de la familia.

Tras modificar o añadir textos:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` falla si un idioma no traduce un texto, los marcadores `{0}` difieren o las listas de claves están
desactualizadas. Un nuevo idioma se añade a `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Migraciones de base de datos

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Secretos y Git

Tras clonar, activa una vez el guardián de secretos:

```bash
git config core.hooksPath .githooks
```

El hook `.githooks/pre-commit` bloquea los commits con:

- Bases de datos, claves, certificados, archivos `.env`, archivos Exe
- Patrones típicos de secretos (claves privadas, tokens de GitHub/AWS, token DuckDNS, asignaciones de contraseña)
- Los **valores** de variables de entorno cuyos nombres están en `.git/secret-envvars.txt` (p. ej., contraseñas del servidor)
- Patrones personales de `.git/secret-patterns.txt` (tu dominio, nombre, IP doméstica …)

Ambos archivos `.git/…` solo existen localmente y nunca se suben a git.

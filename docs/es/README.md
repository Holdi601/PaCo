<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Control parental para Windows, autoalojado

**➡ Sitio web del proyecto con imágenes y guía de configuración: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo limita el **tiempo de pantalla** de los niños en PCs con Windows, filtra **sitios web y programas** y muestra a los padres
**en directo** quién está usando el PC y durante cuánto tiempo. El servidor se ejecuta en tu propio servidor doméstico (Docker). No hay nube ni suscripción, y los datos de los niños no salen de tu red.

> Nacido como sustituto de Microsoft Family Safety, que a nosotros dejó de aplicar los límites de tiempo una y otra vez tras unas semanas.

## Funciones

**Für Eltern (Weboberfläche, auch am Handy)**
- Übersicht pro Kind: heute genutzt, Restzeit, *ist gerade am PC*, aktuelles Programm, Status je Gerät (online/offline)
- Ein Tipp für **+15 / +30 / +60 Minuten** oder „heute unbegrenzt“. Ist der PC online, wirkt das nach wenigen Sekunden.
- **Jetzt sperren** (einzeln oder alle Kinder)
- **Freischaltcodes** (z. B. „30 Minuten“). Sie funktionieren auch, wenn der Kinder-PC **offline** ist, und gelten nur
  für dieses Kind, nur heute und nur einmal.
- Wochenplan: Minuten pro Tag und erlaubter Zeitraum (z. B. 14:00–19:00), mit Kopieren auf andere Tage
- Mehrere PCs: Tageszeit für alle PCs zusammen oder pro PC; einzelne PCs (z. B. Schul-Laptop) ohne Zeitlimit
- **Zeitlimits für Apps, Webseiten und Kategorien** (z. B. „Spiele 60 Min“, „Videos 30 Min“) – gezählt wird nur, was im
  Vordergrund ist; danach werden Programme geschlossen und Webseiten bis Mitternacht gesperrt
- **Lernzeit**: Lern-Apps und Lern-Webseiten im Vordergrund verbrauchen keine PC-Zeit
- **Lernmodus** (optional): Ist die Zeit aufgebraucht, bleiben Lern-Apps, Lern-Webseiten und **Hilfsmittel** (z. B.
  Taschenrechner) nutzbar – auch **einzelne Seiten oder Videos** (z. B. genau ein YouTube-Video, sonst kein YouTube).
  Alles andere wird geschlossen, eingebettete fremde Seiten bleiben gesperrt, Musik im Hintergrund hört auf.
- **Übungen gegen Zusatzzeit** (Deutsch und Mathe, Grundschule nach KMK-Standards): jede Aufgabe neu erzeugt, z. B.
  Leseverständnis mit immer neuen Geschichten; Schwierigkeit 1–10 fest oder automatisch; X Minuten pro gelöster Übung;
  optional „erst üben, dann PC-Zeit“; Statistik, welche Fragearten schwerfallen
  Andere Sprachen: Lese- und Matheaufgaben werden mit einer kostenlosen KI (lokal mit Ollama oder DeepL Free)
  übersetzt und geprüft – `python tools/exercises/build_bank.py --lang fr`; Oberflächentexte genauso mit
  `python tools/i18n/ai_translate.py`; alles zusammen rund um die Uhr: `python tools/ai/run_all.py`
- Bei Zeitablauf wahlweise **Sperrbildschirm** oder **sofortiges Abmelden**, jeweils vorher Ton aus; Warnung 5 und 1 Minute vorher
- Gesperrte Programme, gesperrte Webseiten (mit Vorlagen), SafeSearch, YouTube-Jugendschutz, kein privates Surfen,
  andere Browser sperren
- Statistik: 14-Tage-Verlauf, Programme pro Tag, Ereignisse (gesperrt, abgemeldet, falscher Code …)
- Warnungen: Kinderkonto mit Admin-Rechten, Gerät lange offline, Uhr verstellt, Deinstallation
- **Alarme**: Stichwörter (Suizid, Drogen, Gewalt, sexuelle Inhalte, Mobbing, Grooming, Extremismus, eigene) in
  Suchen, Fenstertiteln und Chats werden **lokal** erkannt. Gemeldet wird nur der Treffer mit kurzem Ausschnitt,
  **sofort als Push aufs Handy** über ein selbst gehostetes [ntfy](https://ntfy.sh). Bei Suizid-Stichwörtern sieht das
  Kind ein Hilfsangebot.
- **Bildschirmfoto auf Knopfdruck**: verschlüsselt gespeichert, nur für die eigene Familie sichtbar, nach 7 Tagen gelöscht.
  Das Kind wird optional informiert.
- **Familie**: Eltern laden weitere Elternteile in ihre Familie ein.
- **Sicherheits-Check** des Kinder-PCs (beim Einrichten und täglich): Standardkonto, Admin-Passwort, UAC,
  Virenschutz, Firewall, SmartScreen, Gastkonto, Auto-Login. Wo möglich mit automatischer Korrektur.
- **Auto-Update** der PCs auf Knopfdruck. Updates kommen nur über den eigenen Server und nur signiert.
- **Standort** pro Gerät (aus / auf Anforderung / alle 15 Minuten) über den Windows-Ortungsdienst, mit Karte
  (OpenStreetMap) und IP-Verlauf. Funktioniert auch am Anmeldebildschirm, z. B. bei Diebstahl. Speicherung 30 Tage.

- **39 idiomas**: todos los idiomas oficiales de la UE, otros idiomas europeos (entre ellos, noruego, islandés, ucraniano,
  turco, serbio) además del chino (simplificado y tradicional/de Taiwán), japonés y coreano. Cada
  progenitor elige su idioma en el sitio web. Para cada niño se puede configurar el idioma en el PC (pantalla de bloqueo,
  avisos). Las palabras clave de alerta están disponibles en todos los idiomas, y la oferta de ayuda incluye los números de emergencia del país.

**Para el administrador del servidor (superadministrador)**
- Crear familias e invitar a los padres mediante un **enlace de invitación** (válido durante 7 días, de un solo uso). No hay registro abierto.
- Bloquear cuentas, restablecer el acceso (contraseña olvidada / móvil perdido), gestionar familias
- El administrador **no** ve datos de los menores. Cada familia solo ve a sus propios hijos y dispositivos.

**En el PC del niño**
- Un único instalador con la .NET Runtime integrada. No requiere instalación previa (Windows 10/11, x64).
- Descarga el programa desde la web, ejecútalo en la cuenta de administrador y marca las cuentas de los niños. Listo.
- Avisos 10 / 5 / 1 minuto antes de que termine el tiempo; tiempo restante en el área de notificación

## Estructura

```
 Eltern (Browser) ──HTTPS + Login + 2FA──▶  PaCo-Server (ASP.NET Core, SQLite, Docker)
                                              │  signiert Regeln (ECDSA P-256)
 Kinder-PC                                    │
 ┌──────────────────────────────┐   HTTPS     │
 │ PaCo-Dienst (LocalSystem)    │◀───────────▶┘  Geräte-Token, alle 15–30 s
 │  • Zeit zählen & durchsetzen │
 │  • Regeln signiert gecacht   │  → funktioniert offline weiter
 │  • Browser-/App-Sperren      │
 ├──────────────────────────────┤
 │ Sitzungs-Agent (SYSTEM, in   │  Sperrbildschirm auf eigenem Desktop,
 │ der Kinder-Sitzung)          │  Ton aus, Warnungen, Programm-Statistik
 └──────────────────────────────┘
```

| Carpeta | Contenido |
|---|---|
| `src/PaCo.Shared` | Núcleo común: reglas, lógica de tiempo, firmas, códigos de desbloqueo |
| `src/PaCo.Server` | Servidor web, interfaz para padres, API de dispositivos |
| `src/PaCo.Client` | Windows: instalador, servicio, agente de sesión (un único `PaCo.exe`) |
| `tests/PaCo.Tests` | Pruebas unitarias, de API y de extremo a extremo de la interfaz web |
| `deploy/` | Dockerfile, docker-compose, configuración de ejemplo |
| `docs/` | Guías y concepto de seguridad |

## Documentación

- [Configurar el servidor](server-setup.md): Docker, certificado HTTPS, router, primer administrador
- [Configurar el PC de los niños](client-install.md): Guía para padres
- [Seguridad](security.md): Protección contra manipulaciones, límites, modelo de amenazas
- [Operación](operations.md): Registros, resolución de errores, copias de seguridad, actualizaciones
- [Desarrollo](development.md): Compilación, pruebas, detalles de la arquitectura

## Inicio rápido (Servidor)

**Sin conocimientos técnicos:** Descomprime `PaCo-Server-Einfach.zip` del último release y ejecuta `setup.cmd` (Windows con
Docker Desktop) o `setup.sh` (Linux). Se configura automáticamente una imagen lista para usar, DuckDNS, el certificado y la apertura de puertos mediante UPnP ([Guía](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Después abre `https://<tu-direccion>:8790`, inicia sesión con la contraseña provisional que se muestra, establece tu propia
contraseña y configura la aplicación de autenticación.

## Privacidad

- Todos los datos se almacenan en tu propio servidor (archivo SQLite en la carpeta de datos).
- Se guardan los tiempos de uso por programa, eventos y reglas, **sin** capturas de pantalla ni **sin**
  pulsaciones de teclado.
- El repositorio no contiene **ninguna** credencial, clave ni dato de usuario. Un hook pre-commit lo impide
  (consulta [docs/development.md](development.md)).

<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Desenvolupament

## Requisits

- .NET SDK 10 (vegeu `global.json`)
- Windows per al client. El servidor també funciona a Linux i macOS.

## Compilar i provar

```bash
dotnet build PaCo.slnx
dotnet test
```

Les proves inclouen:

- **Nucli**: regles de temps (quota, finestres horàries, temps addicional, codis), codis de desbloqueig (manipulació, dia/infant incorrectes),
  verificació de signatures, bloqueig per força bruta
- **Servidor/API**: vinculación (codi d'un sol ús), assignació de comptes, sincronització amb verificació de signatures, rebuig d'infants aliens i
  tokens incorrectes, **separació de clients**
- **Interfície web de punta a punta**: inici de sessió d'administrador amb TOTP → invitació → contrasenya + 2FA → crear infant → regles →
  temps addicional, codi de desbloqueig, bloqueig → totes les pàgines. Això inclou un bloqueig de compte després d'intents fallits.

Per al client de Windows hi ha una prova addicional en VM (instal·lació, pas del temps, bloqueig, tancament de sessió), vegeu
`tests/e2e-vm/` (pendent).

## Iniciar el servidor localment

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Les dades es guarden a `src/PaCo.Server/paco-data/` (ignorades per git).

## Client

Un únic `PaCo.exe` amb diversos rols:

| Invocació | Rol |
|---|---|
| `PaCo.exe` | Assistent d'instal·lació (doble clic, sol·licita permisos d'administrador) |
| `PaCo.exe --service` | Servei de Windows (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Agent de sessió, iniciat pel servei com a SYSTEM a la sessió dels infants |
| `PaCo.exe --uninstall` | Desinstal·lació |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Instal·lació desatesa |

Publicar com a fitxer únic autònom (inclou el temps d'execució de .NET):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

La compilació amb Docker ho fa automàticament i posa el fitxer com a `PaCo-Setup.exe` a la imatge del servidor. En descarregar-lo,
el servidor adjunta l'adreça del servidor i el codi de vinculación al fitxer (`SetupPayload`).

## Traduccions

L'idioma font és l'alemany. El text en alemany és també la clau (com a gettext):

- Lloc web: `@T("…")` / `@F("… {0}", x)` a Razor, `Ui.T` / `Ui.F` a C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Client: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Textos compartits (esdeveniments, comprovació de seguretat, categories d'alertes, oferta d'ajuda): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Paraules clau d'alertes per idioma: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Les taules d'etiquetes es troben entre `// i18n-keys:start <katalog>` i `// i18n-keys:end`.

El client emmagatzema els esdeveniments amb la plantilla i els arguments (`LocText`) perquè el lloc web els mostri en l'idioma del
pare o mare corresponent. Els missatges push s'envien en l'idioma que han triat la majoria dels pares de la família.

Després de modificar o afegir textos:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` falla si un idioma no tradueix un text, els marcadors `{0}` difereixen o les llistes de claus estan
desactualitzades. Un nou idioma s'afegeix a `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Migracions de base de dades

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Secrets i Git

Després de clonar el repositori, activeu una vegada el guardià de secrets:

```bash
git config core.hooksPath .githooks
```

El ganxo `.githooks/pre-commit` bloqueja els commits que contenen:

- Bases de dades, claus, certificats, fitxers `.env`, fitxers Exe
- patrons típics de secrets (claus privades, tokens de GitHub/AWS, token DuckDNS, assignacions de contrasenyes)
- els **valors** de variables d'entorn els noms dels quals figuren a `.git/secret-envvars.txt` (p. ex., contrasenyes del servidor)
- patrons personals de `.git/secret-patterns.txt` (domini propi, nom, IP domèstica …)

Ambdós fitxers `.git/…` es troben només localment i mai no es committen.

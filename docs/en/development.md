<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Development

## Prerequisites

- .NET SDK 10 (see `global.json`)
- Windows for the client. The server also runs on Linux and macOS.

## Building and testing

```bash
dotnet build PaCo.slnx
dotnet test
```

The tests cover:

- **Core**: Time rules (quota, time windows, extra time, codes), unlock codes (tampering, wrong day/child),
  signature verification, brute-force lockout
- **Server/API**: Pairing (one-time code), account mapping, sync with signature verification, rejection of foreign children and
  invalid tokens, **tenant isolation**
- **End-to-end web interface**: Admin login with TOTP → invitation → password + 2FA → create child → rules →
  extra time, unlock code, lockout → all pages. Plus account lockout after failed attempts.

For the Windows client there is additionally a VM test (installation, time expiry, lockout, sign-out), see
`tests/e2e-vm/` (to follow).

## Starting the server locally

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

The data ends up in `src/PaCo.Server/paco-data/` (git-ignored).

## Client

A single `PaCo.exe` with multiple roles:

| Invocation | Role |
|---|---|
| `PaCo.exe` | Installation wizard (double-click, requests admin rights) |
| `PaCo.exe --service` | Windows service (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Session agent, started by the service as SYSTEM in the child's session |
| `PaCo.exe --uninstall` | Uninstallation |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | unattended installation |

Publish as a standalone single file (includes the .NET runtime):

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

The Docker build does this automatically and places the file as `PaCo-Setup.exe` in the server image. On download
the server appends the server address and pairing code to the file (`SetupPayload`).

## Translations

Source language is German. The German text is also the key (as with gettext):

- Website: `@T("…")` / `@F("… {0}", x)` in Razor, `Ui.T` / `Ui.F` in C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Client: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Shared texts (events, security check, alarm categories, help offer): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Alarm keywords per language: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Tables of labels are between `// i18n-keys:start <catalog>` and `// i18n-keys:end`.

The client stores events with template and arguments (`LocText`) so that the website displays them in the language of
the respective parent. Push messages go out in the language chosen by most parents in the family.

After changing or adding texts:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` fails if a language has an untranslated text, placeholders `{0}` differ, or the key lists are outdated. A new language is added to `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Database migrations

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Secrets and Git

After cloning, enable the secret guard once:

```bash
git config core.hooksPath .githooks
```

The hook `.githooks/pre-commit` blocks commits containing:

- Databases, keys, certificates, `.env` files, Exe files
- typical secret patterns (private keys, GitHub-/AWS tokens, DuckDNS token, password assignments)
- the **values** of environment variables whose names are listed in `.git/secret-envvars.txt` (e.g. server passwords)
- personal patterns from `.git/secret-patterns.txt` (own domain, name, home IP …)

Both `.git/…` files exist only locally and are never committed.

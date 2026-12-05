<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# Développement

## Prérequis

- .NET SDK 10 (voir `global.json`)
- Windows pour le client. Le serveur fonctionne également sous Linux et macOS.

## Compilation et tests

```bash
dotnet build PaCo.slnx
dotnet test
```

Les tests couvrent :

- **Cœur** : règles temporelles (quota, fenêtres horaires, temps supplémentaire, codes), codes de déverrouillage (manipulation, mauvais jour/enfant),
  vérification de signature, blocage anti-brute-force
- **Serveur/API** : appariement (code à usage unique), association des comptes, synchronisation avec vérification de signature, rejet des enfants étrangers et
  jetons incorrects, **isolation des locataires**
- **Interface web de bout en bout** : connexion admin avec TOTP → invitation → mot de passe + 2FA → création d'enfant → règles →
  temps supplémentaire, code de déverrouillage, verrouillage → toutes les pages. Inclut également un verrouillage du compte après plusieurs tentatives échouées.

Pour le client Windows, il existe en plus un test VM (installation, expiration du temps, verrouillage, désinscription), voir
`tests/e2e-vm/` (à venir).

## Démarrage local du serveur

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

Les données sont stockées dans `src/PaCo.Server/paco-data/` (ignoré par git).

## Client

Un seul fichier `PaCo.exe` avec plusieurs rôles :

| Invocation | Rôle |
|---|---|
| `PaCo.exe` | Assistant d'installation (double-clic, demande les droits admin) |
| `PaCo.exe --service` | Service Windows (LocalSystem) |
| `PaCo.exe --agent <pipe>` | Agent de session, lancé par le service en tant que SYSTEM dans la session enfant |
| `PaCo.exe --uninstall` | Désinstallation |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | Installation non supervisée |

Publication en fichier autonome unique (inclut le runtime .NET) :

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Le build Docker le fait automatiquement et place le fichier sous le nom `PaCo-Setup.exe` dans l'image du serveur. Lors du téléchargement,
le serveur ajoute l'adresse du serveur et le code d'appariement au fichier (`SetupPayload`).

## Traductions

La langue source est l'allemand. Le texte allemand sert également de clé (comme avec gettext) :

- Site web : `@T("…")` / `@F("… {0}", x)` dans Razor, `Ui.T` / `Ui.F` en C# → `src/PaCo.Server/I18n/server.{lang}.json`
- Client : `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- Textes communs (événements, vérification de sécurité, catégories d'alerte, offre d'aide) : `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- Mots-clés d'alerte par langue : `src/PaCo.Shared/I18n/keywords.{lang}.json`
- Les tableaux de libellés se trouvent entre `// i18n-keys:start <katalog>` et `// i18n-keys:end`.

Le client enregistre les événements avec le modèle et les arguments (`LocText`), afin que le site web puisse les afficher dans la langue du
parent concerné. Les notifications push sont envoyées dans la langue choisie par la majorité des parents de la famille.

Après modification ou ajout de textes :

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` échoue si une langue ne traduit pas un texte, si les espaces réservés `{0}` diffèrent ou si les listes de clés
ne sont pas à jour. Une nouvelle langue doit être ajoutée dans `Languages.All` (`src/PaCo.Shared/I18n/Languages.cs`).

## Migrations de base de données

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## Secrets et Git

Après le clonage, activez une fois le gardien des secrets :

```bash
git config core.hooksPath .githooks
```

Le hook `.githooks/pre-commit` bloque les commits contenant :

- Bases de données, clés, certificats, fichiers `.env`, fichiers Exe
- Motifs typiques de secrets (clés privées, jetons GitHub/AWS, jeton DuckDNS, affectations de mots de passe)
- Les **valeurs** des variables d'environnement dont les noms figurent dans `.git/secret-envvars.txt` (par ex. mots de passe du serveur)
- Motifs personnels issus de `.git/secret-patterns.txt` (domaine personnel, nom, IP domestique …)

Les deux fichiers `.git/…` ne sont présents que localement et ne sont jamais commités.

<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Protection parentale pour Windows, auto-hébergée

**➡ Site web du projet avec images et guide d'installation : https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo limite le **temps d'écran** des enfants sur les PC Windows, filtre les **sites web et programmes** et affiche aux parents
en **direct** qui est actuellement connecté et depuis combien de temps. Le serveur tourne sur votre propre serveur domestique (Docker). Il n'y a pas de cloud ni
d'abonnement, et les données des enfants ne quittent jamais votre réseau local.

> Né comme une alternative à Microsoft Family Safety, qui chez nous a cessé d'appliquer les limites de temps après quelques semaines.

## Fonctionnalités

**Pour les parents (interface web, également sur mobile)**
- Vue d'ensemble par enfant : temps utilisé aujourd'hui, temps restant, *est actuellement connecté*, programme actuel, statut par appareil (en ligne/hors ligne)
- Un bouton pour **+15 / +30 / +60 minutes** ou « illimité aujourd'hui ». Si le PC est en ligne, cela prend effet en quelques secondes.
- **Bloquer maintenant** (individuellement ou tous les enfants)
- **Codes de déverrouillage** (par ex. « 30 minutes »). Ils fonctionnent même si le PC enfant est **hors ligne**, et ne sont valables que
  pour cet enfant, uniquement aujourd'hui et une seule fois.
- Planning hebdomadaire : minutes par jour et plage horaire autorisée (par ex. 14:00–19:00), avec copie vers d'autres jours
- Plusieurs PC : temps quotidien pour tous les PC cumulés ou par PC ; certains PC (par ex. ordinateur portable scolaire) sans limite de temps
- **Limites de temps pour les applications, sites web et catégories** (par ex. « Jeux 60 min », « Vidéos 30 min ») – seul ce qui est au premier plan est compté ; ensuite les programmes sont fermés et les sites web bloqués jusqu'à minuit
- **Temps d'apprentissage** : les applications et sites web éducatifs au premier plan ne consomment pas le temps PC
- **Mode apprentissage** (optionnel) : Une fois le temps écoulé, les applications éducatives, les sites web éducatifs et les **outils d'aide** (par ex.
  calculatrice) restent utilisables – y compris **des pages ou vidéos spécifiques** (par ex. exactement une vidéo YouTube, sinon pas de YouTube).
  Tout le reste est fermé, les pages externes intégrées restent bloquées, la musique en arrière-plan s'arrête.
- **Exercices pour gagner du temps supplémentaire** (français et mathématiques, école primaire selon les normes KMK) : chaque exercice est généré à nouveau, par ex.
  compréhension de lecture avec toujours de nouvelles histoires ; difficulté 1–10 fixe ou automatique ; X minutes par exercice réussi ;
  optionnel « d'abord faire des exercices, puis temps PC » ; statistiques sur les types de questions qui posent problème
  Autres langues : Les exercices de lecture et de mathématiques sont traduits et vérifiés avec une IA gratuite (localement avec Ollama ou DeepL Free)
  `python tools/exercises/build_bank.py --lang fr` ; les textes de l'interface de la même manière avec
  `python tools/i18n/ai_translate.py` ; tout ensemble en continu : `python tools/ai/run_all.py`
- À l'expiration du temps, au choix **écran de verrouillage** ou **déconnexion immédiate**, avec coupure du son avant dans les deux cas ; avertissement 5 et 1 minute avant
- Programmes bloqués, sites web bloqués (avec modèles), SafeSearch, protection jeunesse YouTube, pas de navigation privée,
  blocage des autres navigateurs
- Statistiques : historique sur 14 jours, programmes par jour, événements (bloqué, déconnecté, mauvais code …)
- Alertes : compte enfant avec droits administrateur, appareil hors ligne depuis longtemps, horloge modifiée, désinstallation
- **Alertes** : mots-clés (suicide, drogues, violence, contenu sexuel, harcèlement, grooming, extrémisme, personnalisés) dans
  les recherches, titres de fenêtres et chats sont détectés **localement**. Seule la correspondance avec un court extrait est signalée,
  **immédiatement en push sur le mobile** via un [ntfy](https://ntfy.sh) auto-hébergé. En cas de mots-clés liés au suicide, l'enfant
  voit une offre d'aide.
- **Capture d'écran à la demande** : stockée chiffrée, visible uniquement par votre propre famille, supprimée après 7 jours.
  L'enfant est informé en option.
- **Famille** : Les parents invitent d'autres parents dans leur famille.
- **Vérification de sécurité** du PC enfant (lors de l'installation et quotidiennement) : compte standard, mot de passe admin, UAC,
  antivirus, pare-feu, SmartScreen, compte invité, connexion automatique. Avec correction automatique là où c'est possible.
- **Mise à jour automatique** des PC à la demande. Les mises à jour ne passent que par votre propre serveur et sont uniquement signées.
- **Localisation** par appareil (à la demande / toutes les 15 minutes) via le service de localisation Windows, avec carte
  (OpenStreetMap) et historique IP. Fonctionne aussi sur l'écran de connexion, par ex. en cas de vol. Stockage 30 jours.

- **39 langues** : toutes les langues officielles de l'UE, d'autres langues européennes (notamment norvégien, islandais, ukrainien,
  turc, serbe) ainsi que le chinois (simplifié et traditionnel/Taïwan), le japonais et le coréen. Chaque
  parent choisit sa langue sur le site web. Par enfant, la langue peut être réglée sur le PC (écran de verrouillage,
  notifications). Les mots-clés d'alerte existent dans chaque langue, et l'offre d'aide indique les numéros d'urgence du pays.

**Pour l'administrateur du serveur (Super-Admin)**
- Créer des familles, inviter des parents via un **lien d'invitation** (valable 7 jours, usage unique). Il n'y a pas d'inscription ouverte.
- Bloquer des comptes, réinitialiser l'accès (mot de passe oublié / mobile perdu), gérer les familles
- L'admin ne voit **aucune** donnée enfant. Chaque famille ne voit que ses propres enfants et appareils.

**Sur le PC enfant**
- Un seul programme d'installation avec runtime .NET intégré. Aucune préinstallation n'est nécessaire (Windows 10/11, x64).
- Télécharger le programme depuis le site web, le lancer dans le compte admin et cocher les comptes enfants. C'est fait.
- Avertissements 10 / 5 / 1 minute avant l'expiration, temps restant dans la zone de notification

## Structure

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

| Dossier | Contenu |
|---|---|
| `src/PaCo.Shared` | Noyau commun : règles, logique temporelle, signatures, codes de déverrouillage |
| `src/PaCo.Server` | Serveur web, interface parents, API appareils |
| `src/PaCo.Client` | Windows : installateur, service, agent de session (un seul `PaCo.exe`) |
| `tests/PaCo.Tests` | Tests unitaires, API et tests de bout en bout de l'interface web |
| `deploy/` | Dockerfile, docker-compose, configuration exemple |
| `docs/` | Guides et concept de sécurité |

## Documentation

- [Configurer le serveur](server-setup.md) : Docker, certificat HTTPS, routeur, premier admin
- [Configurer l'ordinateur des enfants](client-install.md) : Guide pour les parents
- [Sécurité](security.md) : Protection contre la manipulation, limites, modèle de menace
- [Exploitation](operations.md) : Logs, dépannage, sauvegarde, mises à jour
- [Développement](development.md) : Build, tests, détails de l'architecture

## Démarrage rapide (Serveur)

**Sans connaissances techniques :** Décompressez `PaCo-Server-Einfach.zip` de la dernière version et lancez `setup.cmd` (Windows avec
Docker Desktop) ou `setup.sh` (Linux) – image prête à l'emploi, DuckDNS, certificat et ouverture des ports via UPnP sont configurés
automatiquement ([Guide](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Ensuite, ouvrez `https://<votre-adresse>:8790`, connectez-vous avec le mot de passe temporaire affiché, définissez votre propre mot de passe
et configurez l'application d'authentification.

## Confidentialité des données

- Toutes les données sont stockées sur votre propre serveur (fichier SQLite dans le dossier de données).
- Sont enregistrés les temps d'utilisation par programme, les événements et les règles, **aucune** capture d'écran et **aucune**
  saisie au clavier.
- Le dépôt ne contient **aucun** identifiant, clé ou donnée utilisateur. Un hook Pre-Commit empêche cela
  (voir [docs/development.md](development.md)).

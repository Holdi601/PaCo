<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Configurer le serveur

Le serveur PaCo fonctionne comme un conteneur Docker sur un serveur domestique/NAS sous Linux. Il gère lui-même HTTPS, un reverse-proxy n'est pas nécessaire.

> **Plus simple :** Pour Windows (Docker Desktop) et Linux, il existe une image prête à l'emploi et un script d'installation qui configure automatiquement l'adresse DuckDNS, le certificat Let's Encrypt, la redirection de port UPnP, les notifications push et le premier accès : [deploy/easy](easy-setup.md) (disponible sous `PaCo-Server-Einfach.zip` à chaque release). Le guide ici décrit la méthode manuelle, par exemple avec votre propre certificat.

## Prérequis

- Serveur Linux avec Docker et Docker Compose
- Une adresse permettant d'accéder au serveur depuis Internet, par ex. DynDNS comme DuckDNS
- Un certificat TLS valide pour cette adresse sous forme de fichiers PEM (chaîne de certificats et clé privée), par ex. via Let's Encrypt avec `acme.sh` et un défi DNS
- Un port TCP libre, redirigé vers le serveur depuis le routeur (par défaut : `8790`)

> Un certificat est valide pour le **nom**, pas pour le port. Si tu as déjà un certificat pour ton domaine, par ex. pour un autre service, PaCo peut utiliser les mêmes fichiers en **lecture seule**.

## 1. Récupérer le code et configurer

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Variable | Signification |
|---|---|
| `PACO_PUBLIC_URL` | Adresse à laquelle les PC des enfants atteignent le serveur, par ex. `https://monnom.duckdns.org:8790` |
| `PACO_PORT` | Port sur l'hôte (redirection du routeur vers ce port) |
| `PACO_TLS_DIR` | Dossier contenant les fichiers PEM (monté en lecture seule) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Noms de fichiers de la chaîne de certificats et de la clé dans ce dossier |
| `PACO_DATA_DIR` | Dossier de données (base de données, clés de signature). **À sauvegarder !** |
| `PACO_UID` / `PACO_GID` | Utilisateur propriétaire du dossier de données et autorisé à lire les fichiers TLS (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Clé maître** (`openssl rand -base64 32`). Chiffre tous les secrets stockés (2FA, codes d'urgence, clés familiales, clés de signature). Elle se trouve volontairement **en dehors** du dossier de données – une simple copie du dossier de données est ainsi inutile. Conserve-la également dans un gestionnaire de mots de passe. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Démarrer

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

La compilation prend quelques minutes lors de la première exécution. Elle construit le serveur **et** le programme d'installation Windows.

Au premier démarrage, le serveur génère la **clé de signature** `policy-signing-key.pem` dans le dossier de données. Tous les PC des enfants font confiance à cette clé précise. Si elle est perdue, tous les appareils doivent être appairés à nouveau, c'est pourquoi elle doit figurer dans la sauvegarde (voir [Exploitation](operations.md)).

## Notifications push (ntfy)

La pile Compose démarre également un serveur [ntfy](https://ntfy.sh) dédié (conteneur `paco-ntfy`). Une seule fois :

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Les utilisateurs anonymes ne peuvent que **lire**, l'envoi se fait uniquement avec le jeton de PaCo. Chaque famille reçoit un sujet secret et aléatoire. Les parents configurent l'application via les **Notifications sur mobile** sur le site web (instructions avec code QR).

## Optionnel : Veilleur dans le réseau domestique

Si les PC des enfants se trouvent (au moins parfois) sur le **même réseau que le serveur**, un petit conteneur supplémentaire (`paco-lan-watch`) peut signaler si un PC y est allumé alors que PaCo reste silencieux à son sujet – par exemple parce qu'il a été éteint ou qu'un autre système d'exploitation a démarré. Les parents reçoivent alors une notification push après 15 minutes (désactivable par appareil). Pour les PC sur d'autres réseaux, le veilleur est inutile – c'est là que l'avertissement après quelques jours sans contact intervient.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Fonctionnement : Le veilleur interroge chaque minute via ARP quelles adresses matérielles (MAC) répondent dans le réseau – tout appareil allumé répond à ARP, même derrière le pare-feu Windows. Il tourne donc sur le réseau hôte avec la seule permission `NET_RAW` et n'envoie que la liste des adresses (avec jeton) à PaCo. PaCo compare cette liste aux adresses signalées par ses propres PC et ne conserve rien concernant les autres appareils. Avant la mise en veille, le PC se déconnecte brièvement du réseau pour éviter qu'une carte réseau répondant encore pendant le sommeil ne déclenche une fausse alerte. Le délai d'attente peut être modifié via `PaCo__LanSilentMinutes`.

## 3. Routeur

Redirige les ports TCP `PACO_PORT` (site web, par défaut 8790) et `PACO_NTFY_PORT` (push, par défaut 8792) vers le serveur. Test depuis l'extérieur, par ex. depuis ton téléphone sans Wi-Fi : `https://<adresse>:8790` doit afficher la page de connexion avec un cadenas valide.

## 4. Créer le super-admin

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

La sortie contient un **mot de passe provisoire**. Lors de la première connexion, tu dois :

1. définir ton propre mot de passe (au moins 12 caractères) et
2. configurer une application d'authentification (Google Authenticator, Microsoft Authenticator, Aegis …) et noter les codes d'urgence.

Accès perdu ? `admin-reset` réinitialise le mot de passe et la 2FA :

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Inviter les parents

**Administration → Inviter des parents** : saisis le nom, l'e-mail et la famille (nouvelle ou existante) et envoie le lien généré, par ex. via une messagerie. Le lien est valable 7 jours et ne fonctionne qu'une seule fois. Les parents définissent ainsi leur mot de passe et configurent la 2FA.

## Mises à jour

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Les modifications de la base de données sont appliquées automatiquement au démarrage. Tu mets à jour les PC des enfants en lançant le nouveau programme d'installation sur le PC et en choisissant **Mettre à jour** (voir [PC des enfants](client-install.md)).

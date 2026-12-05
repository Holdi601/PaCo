<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – installation simple

Pour les parents sans connaissances techniques : le serveur tourne sur un PC ou un petit serveur domestique, qui doit rester allumé autant que possible
(PC Windows, ordinateur Linux, Raspberry Pi 4/5, NAS avec Docker). Un script demande tout ce qui est nécessaire. Il configure lui-même l'adresse, le certificat,
l'ouverture des ports et les notifications push.

## Ce dont tu as besoin

- **Docker** : sous Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), sous Linux Docker avec Compose
- **Un compte DuckDNS gratuit** : [duckdns.org](https://www.duckdns.org), inscription par exemple avec Google ou GitHub.
  Tu y crées un nom, par exemple `familie-mueller-paco`, et tu copies le **Token**.
  - **Tu as déjà DuckDNS pour Home Assistant ?** Alors utilise le même Token et crée simplement un *deuxième* nom pour
    PaCo (jusqu'à 5 noms sont gratuits). Home Assistant continue de fonctionner sans changement.
- **Un routeur avec UPnP**, ou tu ouvres deux ports manuellement (voir ci-dessous).

## Installation

1. Dépose ce dossier quelque part de manière permanente, par exemple `C:\PaCo-Server` ou `~/paco-server`.
2. Démarrer :
   - **Windows** : double-clique sur **`setup.cmd`**
   - **Linux** : `sh setup.sh`
3. Saisis le nom DuckDNS, le Token et ton adresse e-mail. Après 2 à 5 minutes, le script affiche l'adresse de la page PaCo
   et ton mot de passe provisoire.
4. **Important :** Copie le contenu du fichier `.env` dans ton gestionnaire de mots de passe. Il contient la clé principale.

Ensuite, tu te connectes sur la page PaCo, tu ajoutes les enfants et tu installes PaCo sur leurs PC.

## Routeur

Le script ouvre les ports **8790** (PaCo) et **8792** (Push) via UPnP. Si cela ne fonctionne pas :

- **FRITZ!Box** : active *Réseau domestique → Réseau → Paramètres réseau →* « Transférer les informations d'état via UPnP »,
  et sous *Internet → Partages →*, autorise « Autoriser les ouvertures de ports autonomes pour cet appareil » pour le PC serveur.
  Ou crée manuellement deux ouvertures de ports (TCP 8790 et 8792) pour ce PC à cet endroit.
- **Autres routeurs** : cherche « UPnP » ou « redirection de ports » dans le manuel.
- Si le script signale **« aucune IPv4 publique propre »** (DS-Lite/CGNAT, par exemple avec certaines connexions câble et fibre),
  le serveur ne peut pas être atteint depuis l'extérieur. Demande une adresse IPv4 publique à ton fournisseur ; c'est souvent gratuit.

## Bon à savoir

- **Mises à jour** : relance `setup.cmd` ou `setup.sh`. La nouvelle image est téléchargée, les paramètres sont conservés.
- **Le PC serveur doit rester allumé.** S'il est éteint, les dernières règles connues s'appliquent toujours sur les PC des enfants.
  Les modifications et les notifications n'arrivent que lorsqu'il fonctionne à nouveau. Sous Windows, désactive la veille prolongée
  dans le plan d'alimentation. Docker Desktop se lance automatiquement après la connexion à Windows.
- **Les données** sont stockées dans des volumes Docker (`paco-server_paco-data` etc.), pas dans ce dossier. Supprime-les uniquement avec `docker compose down -v`.
- **Problèmes** : `docker compose logs duckdns` affiche l'adresse et le certificat, `docker compose logs paco` affiche les logs du serveur.

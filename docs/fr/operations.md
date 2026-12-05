<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# Exploitation, dépannage, sauvegarde

## Journaux

**Serveur**

```bash
docker logs --tail 200 -f paco
```

Les connexions (y compris les échecs, avec l'IP), les blocages de compte, les invitations, les appariements et les erreurs sont enregistrés.
Les journaux effectuent une rotation automatique (5 × 10 Mo).

**PC des enfants**

`C:\ProgramData\PaCo\paco.log` (lisible uniquement par l'administrateur, rotation à 2 Mo). Il contient notamment :

- Démarrage du service et version, sessions enfants détectées, démarrage et connexion de l’agent
- chaque blocage, déverrouillage, déconnexion et alerte avec motif
- erreurs de synchronisation (serveur injoignable …)
- règles héritées ou rejetées

Les événements importants (blocage, déconnexion, code incorrect, modification de l’heure, erreur de l’agent) sont également signalés au serveur.
Ils apparaissent sur le site web sous **Statistiques** de l’enfant et comme un avertissement dans l’**Aperçu**.

**Sur le site web :**

- **Appareils → 📋 Journal** (Parents) : tous les événements du PC, filtrables par *tentatives possibles de contournement*
  (horloge modifiée, code incorrect, programme bloqué lancé, mode sans échec, utilisation sans Internet,
  programme de session terminé …) et par *erreurs techniques*. Avec **« Récupérer le journal de diagnostic »**, le PC téléverse
  les dernières entrées de son `paco.log` (stockées chiffrées, les 3 dernières sont conservées).
- **Administration → 🩺 État des appareils** (Super-admin) : version, dernier contact et erreurs techniques de tous les appareils, sans
  données enfants.

Les erreurs client sont automatiquement signalées au serveur, avec un maximum de 20 par heure et par appareil.

Statut du service sur le PC (PowerShell Admin) :

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Problèmes fréquents

| Problème | Cause / Solution |
|---|---|
| Appareil « hors ligne » sur le site web | PC éteint ou pas d'Internet. Cherchez « Échec de la synchronisation » dans le journal. Les règles s'appliquent quand même. |
| « +15 min » ne fonctionne pas | Le PC est hors ligne. Donnez plutôt un **code de déverrouillage** à l'enfant. |
| L'enfant n'est pas surveillé | Site web → Appareils : Le compte Windows est-il associé à l'enfant ? |
| Avertissement « droits d'administrateur » | Convertissez le compte enfant en compte standard (Paramètres → Comptes → Famille et autres utilisateurs). |
| Code de couplage invalide | Il est valide pendant 24 h et utilisable une seule fois. Téléchargez un nouveau programme d'installation sur le site web. |
| Avertissement SmartScreen lors de l'installation | Le programme n'est pas signé : *Plus d'informations → Exécuter quand même*. |

## Mises à jour du client

1. **Publier une nouvelle version** (développeur) : augmenter `<Version>` dans `Directory.Build.props`, committer,
   créer un tag et pousser (`git tag v1.2.0 && git push --tags`). GitHub Actions teste, construit `PaCo-Setup.exe` et
   le dépose avec la somme de contrôle SHA-256 en tant que Release.
   Ensuite, sur le PC du développeur, **signer** : `dotnet run tools/release/sign.cs -- release 1.2.0`. La clé privée
   ne se trouve que là (chiffrée pour l'utilisateur Windows) ; le serveur n'accepte que les Releases signées –
   un compte GitHub compromis seul ne peut pas installer de logiciels sur les PC des enfants.
2. **Récupérer sur le serveur** (super-admin) : *Administration → Rechercher des mises à jour sur GitHub*. Le serveur télécharge la
   Release, vérifie la somme de contrôle et propose la version dès maintenant, y compris pour les nouvelles installations.
3. **Déployer** : *Administration → Mettre à jour tous les appareils* ou par appareil via les parents sous
   *Appareils → Installer la mise à jour*.

Sécurité : les PC des enfants téléchargent les mises à jour **uniquement depuis ton serveur**. Chaque mise à jour est accompagnée d’un manifeste
(version, SHA-256, taille), que le serveur signe avec sa clé de signature. Le PC vérifie la signature et la somme de contrôle,
remplace le programme de manière atomique et redémarre le service. Si la nouvelle version ne démarre pas, la version
précédente est automatiquement restaurée.

## Sauvegarde

`deploy/backup/backup.sh` sauvegarde chaque nuit l'**installation complète** chiffrée sur un partage SMB
(p. ex. un second NAS) : le répertoire PaCo incluant `deploy/.env` (tous les identifiants et la clé maître), le
dossier de données (base de données – copiée de manière cohérente à chaud –, trousseau de clés, clé de signature chiffrée,
captures d'écran) et les données ntfy.

- Chiffrement : AES-256 (GPG, symétrique) avec la **clé de sauvegarde** `~/.paco-backup-key`. Cette clé
  n'est **jamais** copiée sur le partage. **Conservez-la dans un gestionnaire de mots de passe** – sans elle, aucune sauvegarde ne peut être restaurée. Même un partage invité ouvert ne lira que des données illisibles.
- Paramètres dans `~/.paco-backup.conf`, par ex. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Backup`, `KEEP_DAYS=14`.
- Le transfert SMB s'effectue dans une petite image Docker (`deploy/backup/Dockerfile`), rien n'est installé sur l'hôte.
- Planification via `crontab -e` : `30 3 * * * /home/<user>/paco/deploy/backup/backup.sh >> /home/<user>/paco-backup.log 2>&1`

## Restauration

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```

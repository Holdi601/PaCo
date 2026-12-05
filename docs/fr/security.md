<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Concept de sécurité

PaCo suppose deux adversaires : **les attaquants depuis Internet** (le serveur est accessible publiquement) et
**l'enfant sur le PC** (compte Windows standard, curieux techniquement, accès physique au PC).

## Serveur

| Mesure | Mise en œuvre |
|---|---|
| Transport | HTTPS uniquement (Kestrel TLS avec certificat Let's Encrypt, rechargement automatique lors du renouvellement), HSTS |
| Connexion | ASP.NET Core Identity, hachages de mots de passe PBKDF2, mot de passe ≥ 12 caractères |
| 2FA | TOTP (RFC 6238, par ex. Google Authenticator), **obligatoire** pour tous les comptes, 8 codes d'urgence |
| Force brute | Verrouillage du compte après 5 tentatives échouées (15 min), limitation de débit IP sur les pages de connexion et l'API des appareils |
| Comptes | Pas d'auto-inscription. Les comptes sont créés uniquement via CLI (super-admin) ou lien d'invitation (7 jours, usage unique). |
| Sessions | Cookies `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict` ; jeton anti-falsification pour tous les formulaires ; « déconnexion partout » |
| Séparation des locataires | Filtre de requête EF Core global sur `FamilyId` pour **chaque** table familiale (par défaut : rien n'est visible), protection en écriture supplémentaire dans `SaveChanges`, avec tests |
| Protection du navigateur | Politique de sécurité de contenu stricte (pas de scripts inline), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Appareils | Jeton aléatoire propre par appareil (256 bits), seul le hachage SHA-256 est stocké. Code d'appairage à usage unique, valide 24 h. |
| Conteneur | Exécution en tant que non-root, système de fichiers en lecture seule, `no-new-privileges`, toutes les capacités supprimées |

## Alertes, captures d'écran, notifications push

| Sujet | Mise en œuvre |
|---|---|
| Sobriété des données | Les mots-clés sont vérifiés **sur le PC**. Seules les correspondances avec un extrait de max. 300 caractères sont envoyées au serveur, jamais les chats entiers. Il n'y a pas d'enregistreur de frappe. |
| Captures d'écran | Uniquement sur clic explicite des parents. Elles sont **chiffrées** via ASP.NET Data Protection et stockées en dehors de `wwwroot`, puis supprimées après 7 jours. La récupération se fait uniquement via une page authentifiée avec filtre familial : un ID inconnu ou deviné renvoie « introuvable ». |
| IDs | GUID aléatoires (122 bits). Même un ID connu ne donne pas accès (filtre familial, testé). |
| Téléversement | Les appareils ne peuvent téléverser que vers les demandes ouvertes de leur propre famille pour un enfant qui leur appartient, uniquement en JPEG, max. 6 Mo. |
| Push | Serveur ntfy dédié : lecture anonyme uniquement, envoi uniquement avec le jeton de PaCo. Le sujet par famille est secret (128 bits) et peut être renouvelé. Les réveils iPhone via ntfy.sh ne contiennent aucun contenu. |

## PC des enfants

| Attaque par l'enfant | Contre-mesure |
|---|---|
| Terminer le programme (Gestionnaire des tâches) | Le service et l'agent de session s'exécutent en tant que **SYSTEM** ; un compte standard ne peut pas les terminer. Le service redémarre automatiquement après un plantage. |
| Arrêter / désinstaller le service | Nécessite des droits d'administrateur. Lors d'une désinstallation, les parents sont informés. Si un PC ne se connecte plus du tout (par ex., PaCo désactivé), les parents reçoivent une notification push après un nombre de jours réglable (7 par défaut, par appareil), et une autre dès qu'il est de nouveau présent. Si le PC est sur le réseau du serveur, le gardien optionnel du réseau domestique détecte déjà après 15 minutes que le PC est allumé mais que PaCo reste silencieux. |
| Modifier le fichier de règles | Le dossier `C:\ProgramData\PaCo` n'est accessible en lecture que pour SYSTEM/les administrateurs. Les règles sont en outre **signées par le serveur** (ECDSA P-256) ; les règles manipulées ou étrangères sont rejetées. |
| Copier les données de l'appareil | `device.bin` est chiffré avec DPAPI et lié à ce PC. |
| Couper Internet | Les règles s'appliquent toujours **hors ligne**. Le temps est compté localement et signalé plus tard. Hors ligne, il n'y a **pas** de temps supplémentaire, sauf via un code de déverrouillage des parents. |
| Modifier l'horloge / le fuseau horaire | Les comptes standard ne peuvent pas régler l'horloge. Le fuseau horaire est ignoré (le fuseau horaire de la famille s'applique). Les horloges retardées sont signalées ; en ligne, c'est l'heure du serveur qui est utilisée. |
| Serveur incorrect (redirection DNS/hosts, proxy personnel, « serveur fantôme » avec plus de temps) | La connexion utilise TLS avec une vérification normale des certificats ; l'adresse du serveur est protégée dans `C:\ProgramData\PaCo`, et le fichier hosts n'est modifiable que par les administrateurs. De plus : les règles, le temps supplémentaire et les mises à jour sont **signés avec la clé du serveur** enregistrée lors de l'appairage, et même l'**heure du serveur** n'est prise en compte que si elle est signée, liée à l'appareil et à un nombre aléatoire (nonce) de la requête respective – un faux serveur ne peut ni falsifier les règles ni le temps, ni répéter d'anciennes réponses. Les heures non signées sont rejetées et signalées aux parents. |
| Deviner le code de déverrouillage | 100 000 possibilités, après 5 tentatives échouées, blocage exponentiel jusqu'à 60 min. Les codes ne s'appliquent qu'à un enfant, pour une journée et une seule fois. |
| Contourner l'écran de verrouillage (Alt+Tab, touche Windows, Gestionnaire des tâches) | L'écran de verrouillage s'exécute sur un **bureau Windows dédié**. Les programmes de l'enfant ne sont pas accessibles depuis cet écran, et un gardien bascule immédiatement en arrière. |
| Saboter l'agent de session | Si l'écran de verrouillage ne peut pas être affiché, l'enfant est **déconnecté** (fail closed). |
| Mode sans échec (par ex., Maj + Redémarrer → Résolution des problèmes → Options de démarrage, possible sans mot de passe admin) | Le service est enregistré pour le mode sans échec (avec et sans réseau) et bloque de la même manière – vérifié dans une VM de test. Les parents sont informés que le PC a démarré en mode sans échec. |
| Outils système (Éditeur du Registre, Invite de commandes, PowerShell, hôtes de scripts, winget) | Stratégies utilisateur Windows sur le compte de l'enfant (comme dans l'éditeur de stratégie de groupe) : `DisableRegistryTools`, `DisableCMD` (les fichiers batch continuent de s'exécuter), scripts PowerShell désactivés, hôte de script Windows désactivé, plus `DisallowRun` avec tous les programmes bloqués – Windows refuse le lancement avec un message. Ce qui démarre quand même est terminé par PaCo. Chaque outil peut être bloqué et débloqué individuellement sur le site web ; la stratégie correspondante suit automatiquement. Les clés sont en lecture seule pour l'enfant ; PaCo supprime exactement ses valeurs lorsque le compte n'est plus un compte enfant ou lorsque PaCo est désinstallé. |
| Installer des apps soi-même (Microsoft Store, winget) | Le Store et winget sont bloqués par défaut (désactivables par enfant sur le site web). La stratégie Windows « Désactiver le Store » ne fonctionne que dans les éditions Enterprise/Education, c'est pourquoi PaCo bloque l'application Store elle-même. |
| Renommer un programme bloqué | Le nom de fichier original est également vérifié à partir des informations de version de l'exécutable. |
| Autre navigateur / Navigation privée | Stratégies de navigateur pour Edge, Chrome et Firefox (listes de blocage, SafeSearch, pas de navigation InPrivate). D'autres navigateurs peuvent être bloqués. Les clés du Registre sont en lecture seule pour l'enfant. |
| Plusieurs comptes / Changement d'utilisateur | Chaque session est surveillée individuellement. Les nouveaux comptes Windows apparaissent sur le site web. |

## Vérification de sécurité (novembre 2026)

Un test d'intrusion du serveur (site web, comptes, séparation des familles, interface appareils) et une vérification de durcissement du client
Windows n'ont révélé aucune faille critique ; la séparation des familles, la protection CSRF, la protection XSS et les en-têtes de sécurité ont résisté
à tous les tests. Les corrections incluent notamment :

- Les bibliothèques natives du client sont décompressées dans le dossier protégé `C:\ProgramData\PaCo\bundle` au lieu du dossier accessible en écriture à tous `C:\Windows\Temp` (auparavant, un détournement de DLL dans un processus SYSTEM était envisageable).
- Écran de verrouillage sur un bureau portant un nom aléatoire, accessible uniquement par SYSTEM ; le service exige une confirmation,
  sinon l'enfant est déconnecté. Si la connexion est interrompue pendant le verrouillage, la déconnexion a également lieu.
- Dossier de données : créé lors de la première installation et nettoyé à chaque démarrage (propriétaires étrangers,
  droits propres, liens symboliques). Mises à jour : pas de suivi des liens symboliques, taille limitée, fichier verrouillé jusqu'au démarrage.
- Les documents signés ont un type (règles, mise à jour, heure) et ne peuvent pas être échangés entre eux.
- Codes de déverrouillage : clé par enfant au lieu de par famille ; un PC ne reçoit que les clés de ses enfants.
- Serveur : les modèles d'appareils ne sont acceptés que sous forme de textes connus avec des espaces réservés simples (auparavant, ils pouvaient
  rendre les pages inutilisables), limitation des quantités et délais de conservation pour les données des appareils, codes d'authentification utilisables une seule fois,
  sessions gérées côté serveur (la déconnexion les termine réellement), aucune information sur l'existence de comptes, notification push envoyée à la famille
  lorsque l'opérateur du serveur invite quelqu'un ou crée un lien d'accès, authentification des appareils avant la lecture des données.
- Régulièrement : analyse CodeQL et vérification des paquets vulnérables (GitHub Actions, hebdomadaire), Dependabot.

Également implémenté (novembre 2026) :

- **Signature de version** avec une clé hors ligne (uniquement sur le PC du développeur) ; le serveur n'accepte que les versions signées.
- **Secrets chiffrés** : clés 2FA, codes d'urgence, clés familiales et clés de signature ne sont stockées que
  sous forme chiffrée ; le trousseau est chiffré avec la clé maîtresse issue du fichier `.env` (pas dans le dossier de données).
  Les mots de passe sont de toute façon stockés uniquement sous forme de hachage non réversible – même l'opérateur du serveur ne peut pas les lire.
- **Nouvelle demande de mot de passe** avant la génération de nouveaux codes d'urgence ou la reconfiguration de l'application d'authentification.
- Le super-administrateur peut réinitialiser **uniquement le mot de passe**, **uniquement la 2FA** ou **les deux**. Un lien de mot de passe n'ouvre
  jamais le compte seul (la 2FA reste nécessaire) ; la famille reçoit une notification push à chaque fois.
- **Sauvegarde nocturne chiffrée** sur un second NAS (voir docs/operations.md).

## Limites connues

- **Un accès physique avec des connaissances en administration ou en BIOS** (démarrage via USB, avancer l'horloge du BIOS) peut contourner toute
  solution logicielle. C'est pourquoi un mot de passe BIOS et un mot de passe administrateur secret sont nécessaires.
- **Temps d'apprentissage** : PaCo identifie les applications d'apprentissage par le nom du programme et la description du programme, et les sites web d'apprentissage par la barre d'adresse du
  navigateur. Si quelqu'un modifie intentionnellement la description d'un jeu pour la faire passer pour une application d'apprentissage, il pourrait le déguiser.
- **Mode apprentissage** : PaCo ne ferme que les programmes avec fenêtre appartenant au compte enfant, ainsi que les lecteurs de musique et de livres audio connus dans la zone de notification
  et tous les navigateurs au démarrage. Un lecteur inconnu qui continue à jouer en arrière-plan sans fenêtre
  ne serait pas détecté. Firefox applique « uniquement des pages d'apprentissage » seulement après un redémarrage (que PaCo
  déclenche au début du mode apprentissage). PaCo identifie les pages individuelles par la barre d'adresse ; si une page change
  de contenu en interne (par exemple, une autre vidéo YouTube), l'onglet est fermé.
- **Plusieurs PC hors ligne simultanément** : chaque PC ne connaît l'utilisation des autres que jusqu'à leur dernier contact.
- **Filtre web** fonctionne dans Edge, Chrome et Firefox. Pour un filtre réseau global (tous les appareils, y compris les téléphones), on peut
  utiliser en plus un filtre DNS comme AdGuard Home.
- **Volontairement non bloqué**, pour que le PC reste utilisable : Gestionnaire des tâches, Paramètres/Panneau de configuration, boîte de dialogue Exécuter et programmes dans le dossier utilisateur (AppLocker/Restriction logicielle bloquerait des jeux comme Roblox, Minecraft ou Discord). Un enfant ne peut fermer avec le Gestionnaire des tâches que ses propres programmes, pas PaCo.
- Le programme d'installation n'est pas signé par code, c'est pourquoi Windows SmartScreen affiche un avertissement.

## Signaler une faille de sécurité

Merci de ne pas la signaler publiquement comme issue, mais directement à l'opérateur du dépôt.

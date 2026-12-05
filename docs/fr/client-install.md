<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Configurer le PC de l'enfant (guide pour les parents)

Durée : environ 5 minutes. Tu as besoin du PC de l'enfant et du **compte administrateur** sur ce PC.

## Vérifications préalables

- **L'enfant possède un compte Windows personnel**, qui n'est **pas un compte administrateur**. Dans le programme d'installation, tu peux convertir un compte enfant administrateur en compte standard en cochant une case.
- Tu connais le mot de passe d'un **compte administrateur** sur le PC (par exemple ton propre compte). L'enfant ne doit pas le connaître.
- Recommandé : Dans les paramètres Windows, supprimer les restrictions Microsoft Family pour l'enfant afin que les deux systèmes n'entrent pas en conflit.

## Installation

1. Sur le PC de l'enfant, connecte-toi avec le **compte administrateur**, et non avec le compte de l'enfant.
2. Ouvre le site web PaCo → **Appareils** → **Télécharger le programme d'installation**.
   Le fichier contient déjà l'adresse du serveur et un code d'appairage à usage unique (valable 24 heures).
3. Lance `PaCo-Setup.exe` et réponds **Oui** à la question Windows « Autoriser les modifications ? ».
   Si le message « L'ordinateur a été protégé par Windows » apparaît : **Plus d'informations → Exécuter quand même**.
4. Clique sur **Connecter**.
5. Pour chaque compte Windows, sélectionne à quel enfant il appartient, ou « aucun enfant » pour les adultes.
6. **Vérification de sécurité** : PaCo vérifie si le compte enfant est un compte standard, si les comptes administrateurs ont un mot de passe,
   si l'antivirus, le pare-feu et SmartScreen sont actifs, etc. En cochant « Appliquer automatiquement les corrections recommandées »,
   PaCo corrige ce qu'il peut corriger lui-même. **Les points rouges sans correction automatique doivent être traités manuellement**,
   notamment définir un mot de passe pour chaque compte administrateur.
7. **Installer**. Terminé.

Ensuite, sur le site web sous **Notifications par téléphone**, configure l'application ntfy afin que les alertes arrivent immédiatement sur ton mobile.

Les règles s'appliquent immédiatement à tous les enfants connectés et dès la prochaine connexion pour tous les autres.

## Ce que voit l'enfant

- Une icône de bouclier dans la zone de notification en bas à droite. En passant la souris dessus, il affiche le temps restant.
- Des rappels 10, 5 et 1 minute avant l'expiration.
- À l'expiration du temps, selon le paramétrage :
  - **Écran de verrouillage** : Le son est coupé et un écran noir apparaît. La poursuite n'est possible qu'avec un
    code de déverrouillage des parents ou avec du temps supplémentaire via le site web. L'enfant peut également se déconnecter là.
  - **Déconnexion** : Le son est coupé et l'enfant est déconnecté. S'il se reconnecte, il a 60 secondes pour
    saisir un code de déverrouillage.

## Code de déverrouillage

Sur le site web, pour l'enfant concerné : **Code de déverrouillage → Choisir la durée → Générer**. On donne le code à 10 chiffres à l'enfant,
par exemple par téléphone. Il n'est valable que pour aujourd'hui, que pour cet enfant et qu'une seule fois, et il fonctionne **même sans Internet** sur
le PC. Après 5 saisies incorrectes, la saisie est bloquée pendant quelques minutes.

## Mettre à jour / Supprimer

- **Mettre à jour** : Lance le nouveau programme d'installation avec le compte administrateur et choisis **Mettre à jour**. Tous les
  paramètres sont conservés.
- **Supprimer** : D'abord, sur le site web, choisis **Appareils → Supprimer l'appareil**. Ensuite, sur le PC avec le compte administrateur,
  supprime-le via *Paramètres → Applications → PaCo Contrôle parental → Désinstaller*.

## Conseils pour plus de sécurité

- Définis un **mot de passe BIOS/UEFI** et désactive le démarrage depuis USB. Sinon, un enfant techniquement averti pourrait
  régler l'horloge dans le BIOS ou démarrer un autre système.
- Aucun enfant ne connaît le mot de passe du compte administrateur.
- Sur le site web sous **Règles → Internet**, active l'option « Bloquer les autres navigateurs ».

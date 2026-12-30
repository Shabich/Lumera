# À faire par toi

Rien ici ne bloque le reste : le jeu avance en attendant.

## Jeu par Internet (Epic) : ce qu'il te reste à faire

Le portail est bien réglé : connexion, salons, recherche et paquets ont répondu sans erreur sur ce Mac.
Rien à changer là-bas.

1. **Essayer avec un ami sur un autre ordinateur** (impossible à faire seul sur un Mac) :
   - chacun ouvre « Amis » et copie son **code ami** ; chacun ajoute le code de l'autre ;
   - l'un ouvre sa partie (pause, « Ouvrir aux amis »), puis « Amis », « Inviter » ;
   - l'autre, depuis l'accueil, « Jouer avec des amis », « Rejoindre ».
   - essayer aussi la recherche : chacun copie son **pseudo#tag** (écran « Amis »), l'autre le colle
     dans « Chercher un ami ». Il faut la même nouvelle version des deux côtés.
   - à trois ou plus : vérifier que la partie continue bien quand l'hôte quitte. Le changement d'hôte
     pour mauvaise connexion n'a été essayé qu'avec des retards simulés : s'il se déclenche sans raison,
     ou pas du tout avec un hôte à la peine, me le dire.
2. Sur Mac, si une fenêtre demande l'accès au **trousseau** pour Lumera (ou Godot), choisir
   « Toujours autoriser ». Le jeu reste figé tant qu'on n'a pas répondu. Elle peut revenir après une mise à jour.
3. Ne jamais mettre `config/epic.json` dans le dépôt. Les clés sont désormais **dans le jeu téléchargé**
   (ta décision du 30/12) : quelqu'un de motivé peut les en extraire. Il ne peut pas entrer dans tes mondes
   pour autant, mais il pourrait utiliser ton quota Epic. Si ça arrive : créer un nouveau client dans le
   portail, remplacer les valeurs, publier une version, puis supprimer l'ancien client.
4. Pour publier sans Epic : mettre `LumeraEpicInReleases` à `false` dans `Directory.Build.props`.

## À décider quand tu veux
- Ajouter une licence au dépôt (voir `DECISIONS.md`).

## Sauvegarder la clé de signature (important)

Les mises à jour sont signées avec le fichier `~/.lumera/release-key.pem`, qui n'est **que sur ce Mac**.
Copie-le en lieu sûr (clé USB, gestionnaire de mots de passe). Ne l'envoie à personne et ne le mets pas
dans le dépôt. S'il est perdu, il faudra réinstaller le jeu à la main chez tout le monde.

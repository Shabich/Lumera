# Décisions

- **Godot 4.7.2 (.NET)** plutôt que 4.8, sortie il y a quelques semaines : la 4.7 a déjà reçu deux correctifs.
- **Logique séparée de Godot** (`Lumera.Core`) : on peut la tester sans ouvrir le jeu.
- **Génération en nombres entiers** : pas de calculs à virgule dans le terrain, pour obtenir
  exactement le même monde sur Mac, Windows et Linux.
- **Textures dessinées par le code** : originales, reproductibles, sans fichier sous licence.
- **Galerie en .NET**, liée uniquement à `127.0.0.1`.
- **Réseau en TCP** : plus simple et fiable. La couche (`Lumera.Core/Net`) pourra être remplacée
  par Epic à l'étape 7.
- **Code d'invitation** pour les parties par adresse IP, en attendant la liste d'amis :
  sans lui, n'importe qui sur le réseau pourrait entrer.
- **Fusion par date de chunk** : sur un même chunk, la version la plus récente remplace l'autre
  entièrement (les blocs ne sont pas mélangés). La version remplacée reste dans la copie de secours.
- **L'hôte arbitre la fusion** : il compare les dates, envoie ses chunks plus récents et réclame
  ceux de l'invité.
- **Objets et fusion** : à l'étape 6, les coffres et inventaires devront être conçus pour ne pas
  pouvoir se dupliquer (un chunk remplacé ne doit pas rendre un objet déjà pris).
- **Signature des mises à jour** : créée avec la mise à jour automatique (étape 11).
- **Pas de licence pour l'instant** : sans licence, le code public reste « tous droits réservés ».
  À toi de choisir si tu veux en ajouter une.

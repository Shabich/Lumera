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
- **L'invité ne sauvegarde rien** tant que la fusion n'existe pas, pour ne jamais écraser un monde.
- **Signature des mises à jour** : créée avec la mise à jour automatique (étape 11).
- **Pas de licence pour l'instant** : sans licence, le code public reste « tous droits réservés ».
  À toi de choisir si tu veux en ajouter une.

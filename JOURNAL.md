# Journal

## 2026-12-28
- Lecture de la demande, création du projet et du dépôt.
- Godot installé sur le Mac est la version standard (sans C#) : installation de la version .NET 4.7.2 autorisée.
- Fait : cœur testé, jeu jouable en solo, sauvegarde, galerie, exports des trois systèmes.
- macOS : l'export doit être signé avec `codesign` (`codesign/codesign=3`), sinon l'app est tuée au lancement.
- Problème ouvert : une capture sur une douzaine n'a affiché que 681 sections au lieu de 2591
  (juste après un rechargement). Non reproduit ensuite en 10 essais. La ligne RESULTAT donne
  désormais le rayon, pour aider à le retrouver.
- Non testé : souris et clavier en conditions réelles, Windows, Linux, PC modeste.
- Suite : étape 4 (multijoueur local puis IP), puis 5 (fusion) ; vérifier le problème d'affichage.

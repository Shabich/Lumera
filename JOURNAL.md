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

## 2026-12-28, suite (0.1.0)
- Étape 4 : hôte et invités, code d'invitation, vérification des demandes, silhouettes.
- Testé : 24 tests (dont réseau en boucle locale) ; deux instances du jeu sur ce Mac, construction
  dans les deux sens ; monde créé en 0.0.1 rouvert en 0.1.0.
- Non testé : deux ordinateurs différents, Internet, 8 joueurs, coupure brutale, fenêtre pare-feu.
- Manque dans la galerie : la silhouette du veilleur.
- Suite : étape 5 (fusion des mondes), dont la copie du monde chez l'invité.

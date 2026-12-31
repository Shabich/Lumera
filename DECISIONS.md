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
- **Objets et fusion** : un carnet note, carré par carré, ce que tu as récolté (+) ou posé (-) hors
  connexion. Si la version d'un ami remplace le carré, le carnet est rejoué à l'envers. Les coffres
  devront utiliser le même carnet.
  *Limite connue* : avec trois copies différentes, une fois un carré partagé avec un ami, une
  troisième version plus récente peut encore faire réapparaître un bloc déjà récolté.
- **Filons ajoutés en 0.3.0** : le terrain pas encore modifié change sous terre ; les carrés déjà
  modifiés sont conservés tels quels.
- **Une plante qui pousse ne change pas la date du carré** : sinon un potager l'emporterait, à la
  fusion, sur ce qu'un ami a construit au même endroit.
- **La faim seule ne tue pas**, et on ne perd jamais son sac.
- **Le vol (touche F)** reste en attendant les montures.
- **Coffres** : contenu rangé avec le carré (format de sauvegarde 2, ancien monde copié avant
  conversion). Chez un invité, seul l'hôte sort les objets. Un coffre plein ne se casse pas.
- **Identité** : paire de clés (ECDSA P-256) créée au premier lancement ; l'hôte et l'invité prouvent
  chacun la leur. Le code d'invitation ne sert qu'à l'entrée dans la bande.
- **Export d'identité** (.lumid) : AES-GCM, mot de passe de 8 caractères au moins ; l'import met
  l'ancien contenu de côté au lieu de l'effacer.
- **La liaison n'est pas chiffrée** tant qu'on joue en direct par adresse IP.
- **Lumière** : seules la lanterne et le four éclairent (les plantes et minerais brillent sans éclairer,
  pour rester fluide). Le jour, rien ne s'assombrit sous terre pour l'instant.
- **Carte** : propre à chaque joueur, jamais fusionnée.
- **Animaux sauvages** : ils apparaissent autour des joueurs et ne sont pas enregistrés ; à plusieurs,
  seul l'hôte les fait vivre. Les animaux d'élevage, eux, devront être enregistrés.
- **Modèles et animations** décrits une seule fois (Lumera.Core), lus par le jeu et par la galerie.
- **Élevage** : animals.json, un identifiant par animal ; à la fusion, la nouvelle la plus récente
  gagne. Le lit demande du duvet (et non plus du blé).
- **Compagnon** rangé avec l'identité (companion.json), pas avec un monde : aucun doublon possible à
  la fusion. L'animal sauvage reste dans le monde après le lien (chacun peut lier le sien).
- **Épreuve** : un équilibre à tenir 7 s ; tomber ne fait pas mal.
- **Montures sauvages** provisoirement dans les clairières, en attendant leurs biomes.
- **Dons** rangés avec l'identité, comme le compagnon. La sève n'est pas enregistrée.
- **Autels** placés par la génération : ils apparaissent dans le terrain pas encore modifié.
- **Mises à jour** : liste des fichiers signée (ECDSA P-256), clé publique dans le jeu, clé privée
  dans `~/.lumera`. Une version n'est installée que si elle est signée, plus récente, et que le numéro
  signé est celui annoncé.
- **Nouveaux biomes** : ils apparaissent dans les chunks jamais modifiés, y compris des mondes existants.
  Les chunks modifiés sont enregistrés en entier et ne bougent pas. L'empreinte de référence du terrain
  a été mise à jour en 0.14.0.
- **Échanges** : des « recettes » propres à chaque métier, faites dans le sac de chacun. Pas de stock ni de
  monnaie ; les lanternes perdues sont en nombre limité.
- **Orque** : ne quitte jamais l'eau ; son « air partagé » fait tenir huit fois plus longtemps plutôt que
  sans limite. **Basilic** : la pétrification ne touche que les rôdeurs, pas les animaux paisibles.
- **Pluie** : par tranches de 5 minutes tirées au sort selon le monde et l'horloge ; l'hôte la décide et
  l'annonce. Elle n'a pour l'instant aucun effet sur les cultures.
- **Dragons** (demande : une affiche des familles de dragons) : silhouettes reprises — fée-dragon aux ailes
  de papillon, drake sans ailes, basilic hérissé, orque des mers en monstre à voilure — redessinées en
  pavés. L'affiche elle-même n'est pas dans le dépôt. Le grand dragon rouge devient la première créature
  légendaire.
- **Lacs Miroirs** : l'effet miroir est un reflet de la couleur du ciel selon l'angle (sur toute l'eau du
  monde) et non une vraie réflexion, trop coûteuse pour un Mac ou un PC modeste.
- **Grottes sombres** : la lumière du ciel s'éteint sous le sol d'origine du terrain, pas sous les toits ni les
  arbres. Simple et rapide ; un puits creusé par le joueur est donc sombre lui aussi.
- **Lave et cristaux** brillent sans éclairer autour, pour la fluidité.
- **Rôdeurs** : l'hôte les fait vivre ; chaque joueur calcule ses propres blessures.
- **Départ en clairière** : pas de canyon à moins de 320 blocs de l'origine.
- **Terrain rehaussé** : un joueur enterré par un nouveau relief remonte à l'air libre au chargement.
- **Lanternes pendantes** : elles brillent sans éclairer autour, pour garder la fluidité en jungle.
- **L'hôte ne vérifie pas le sac des invités** : la bande d'amis se fait confiance.
- **Signature des mises à jour** : créée avec la mise à jour automatique (étape 11).
- **Pas de licence pour l'instant** : sans licence, le code public reste « tous droits réservés ».
  À toi de choisir si tu veux en ajouter une.
- **Style des créatures** (validé par toi sur la fée-dragon) : des volumes droits sur lesquels on peint
  des textures en pixels (32 par bloc), et des voiles plates découpées pour les ailes et les nageoires
  (`Model.cs`). Ni formes courbes, ni amas de petits cubes.
- **Genoux et coudes** : les bêtes à longues pattes ont trois articulations ; le pied posé recule à la
  vitesse de la marche, pour ne pas patiner (`Gait.cs`).
- **La fée-dragon est une vouivre** : deux pattes arrière, les ailes servent de pattes avant.
- **L'orque devient le « Dragon des lagons »** : elle ressemblait à un brochet.
- **Sans dents** : tu les as fait retirer à la fée-dragon ; les autres dragons suivent la même règle.
- **Dragon carmin** : refait dans le même style, deux fois plus grand qu'un drake. Ton avis est attendu.

## Clés Epic dans les versions téléchargeables (30/12)

Décidé par le propriétaire du projet, après explication du risque : les clés Epic sont incluses **dans le jeu
téléchargeable** (nécessaire pour jouer par Internet), jamais dans le code du dépôt. Si elles sont détournées :
supprimer le client sur le portail Epic, en créer un autre et publier une nouvelle version.

- Dépôt protégé (demandé) : `main` ne peut être ni effacée ni réécrite ; les autres passent par une demande à approuver ; les étiquettes `v*` et les fichiers des versions publiées ne changent plus. Pour corriger une version publiée, on en publie une nouvelle.

- Versions (demandé) : en 0.x, on est en développement ; une mise à jour ne garde pas l'ancienne version. À partir de 1.0, chaque version sera essayée avant d'être rendue publique.

- Licence (31/12, demandée) : code visible mais non libre (`LICENSE.md`). On peut copier le dépôt et travailler sur ses branches pour contribuer ; pas de version à part ni de redistribution. `main` : seuls le propriétaire et les personnes désignées dans `.github/CODEOWNERS`. Remplace « pas de licence pour l'instant ».
- Rust (31/12) : pas de réécriture du jeu. Gardé en réserve pour l'optimisation : d'abord mesurer où part le temps, optimiser en C# et dans les shaders, et seulement si un calcul précis reste trop lent, réécrire ce seul morceau en Rust (demander avant de l'installer).

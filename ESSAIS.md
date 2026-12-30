# À essayer ensemble

Cochez, et notez à côté ce qui gêne. Tout le monde doit avoir la même version.

## Se rejoindre
- [ ] L'hôte : menu (Échap) → « Ouvrir aux amis », et donne l'adresse et le code.
- [ ] L'invité : « Rejoindre », adresse et code.
- [ ] On se voit, et les blocs posés ou cassés apparaissent chez les deux.

## À deux
- [ ] Ouvrir le même coffre et prendre chacun quelque chose.
- [ ] Monter sur un grand cerf (clic droit, main vide) ; l'autre le voit partir.
- [ ] Jouer de la flûte à dragon, chacun son tour.
- [ ] Descendre dans un lieu enfoui (petit édicule à quatre colonnes, puis la liane).

## Seul
- [ ] Grappin sur une falaise, bottes en pierre-plume.
- [ ] Une longue chute avec ta fée-dragon pour compagne.
- [ ] La jungle et ses plantes-mâchoires.
- [ ] Un village, les ruines, un nid de dragon sur une grande île.

## Quitter et revenir
- [ ] Quitter, relancer : le sac, les coffres et les constructions sont là.

# Essais automatiques

Le jeu sait s'essayer tout seul : il pose un petit décor en plein ciel, puis joue avec de vrais clics et de
vraies touches, et vérifie le résultat. Il ne touche ni à ta souris, ni à tes réglages, ni à ton compagnon,
et il reste silencieux.

```sh
godot --path game -- --essais=1 --capture=/un/dossier/essai-.png --world=essai-jeu --seed=1 --radius=4
```

`--essais=seau,peche` ne fait que ceux-là. Chaque ligne du journal dit `ESSAI OK` ou `ESSAI KO`.
Il faut compter une quinzaine de minutes pour tout.

## Ce qui a été essayé

| Objet ou bloc | Ce qui a été fait | Résultat |
| --- | --- | --- |
| Seau | prendre et verser eau et lave, grande eau, basalte, pile de seaux | marche |
| Pelles | sentier, creuser plus vite, casser le sentier | corrigé : l'herbe haute gênait |
| Cisailles | couper le feuillage, tondre un pelotin | marche |
| Canne à pêche | lancer, attendre, ferrer, changer d'objet, viser le sol | marche |
| Briquet et feu de camp | allumer, cuire au menu, éteindre, se brûler | marche |
| Rosée | blé, herbe, jeune pousse, planches | marche |
| Longue-vue, boussole, sablier | grossir, lire la ligne d'information | marche |
| Torche, échafaudage | poser, monter, descendre, casser | marche |
| Tonneau, coffre | poser, ouvrir, ranger, reprendre, fermer | marche |
| Panneau, cadre, tableaux | poser, écrire, exposer, changer de toile, casser | marche |
| Gâteau, nourriture (12 sortes) | manger, ne pas manger quand on n'a plus faim | marche |
| Jeunes pousses | planter, arbre | marche |
| Blocs teints | poser enduit, laine, verre, dalle, escalier, tapis | marche |
| Armures, capes, bottes | protection, sac | marche |
| 12 armes | frapper, tirer, munitions, pavois, retour du harpon et du volant | corrigé : le harpon |
| Portes, trappes, volets, portillons, échelle | poser, ouvrir, fermer, passer, grimper | marche |
| Lit, pierre de rappel | dormir, revenir après un évanouissement | marche |
| Four, établi, sac | fabriquer à la souris, déplacer des piles | corrigé : le champ de recherche |
| Autels | offrir, fermer, apprendre un don | marche |
| Culture, filet, grappin, flûte | les gestes habituels | marche |
| Menus et fenêtres | sac, carte, discussion, menu, petites fenêtres | marche |

## Ce qui a été corrigé
- La houe et la pelle travaillent la terre même quand on vise l'herbe ou la fleur posée dessus.
- Dans le sac, pendant une recherche, Échap ferme du premier coup, et la touche du sac ne s'écrit plus
  dans le champ après un clic sur une recette.
- Le harpon lancé dans le vide revient vite (il pouvait partir huit secondes).
- Les objets plats tenus en main (nourriture, seaux, pigments…) sont bien plus petits, dans le coin.
  Les cadres, tableaux et panneaux se voient de face. L'arc bandé ne cache plus le viseur.
- Le conseil des premiers pas ne recouvre plus les messages.
- Les blocs fins (torche, échelle, tapis, cadre, plantes…) se visent sur leur vraie forme : on peut viser
  derrière eux, et le cadre de visée épouse ce qu'on vise.

## Ce qui reste à voir
- Non essayé ici : le jeu à deux, les montures et compagnons, les échanges avec les habitants, les navires,
  les sons à l'oreille (les essais sont muets).

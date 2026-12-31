# Bestiaire : ce que fait chaque créature

Fait le 30/12, espèce par espèce ; boss ajoutés le 31/12.

## Tableau de complétude (toutes les créatures modélisées)

**Boss** : voir la partie « Les boss et leurs antres ». Le golem-montagne est traité à part.
Le **Veilleur** n'est pas une créature sauvage : c'est toi et tes amis.
Les robes (fée-dragon, Kitsa, Nélis…) se répartissent d'après le numéro de la bête.

**Comment c'est mesuré** (`tests/Lumera.Tests/CompletenessTests.cs` et une simulation à part) : « Vue en 1 min » est la
chance de la croiser pendant une minute passée dans son meilleur coin, dans un monde neuf / un monde d'avant.
C'est une simulation avec un joueur immobile : en jeu, les chiffres peuvent différer.

- Voix : un cri à elle, en quatre variantes. Douleur et mort : un son par famille, plus aigu ou grave selon la taille.
- Animations : repos, déplacement et fuite pour toutes ; une pose d'attaque pour celles qui attaquent.
- La galerie montre pour chacune : vie, dégâts, vitesse, lieu, moment, comportement, butin.

| Créature | Vue en 1 min, monde neuf / ancien | Voix propre | Douleur et mort | Repos, déplacement, fuite, attaque | Vie | Dégâts/s | Lieu | Moment |
|---|---|---|---|---|---|---|---|---|
| Cerf-lanterne | 100 % / 83 % | oui | oui (Bete) | oui (pas d'attaque) | 6 | — | prés | jour et nuit |
| Pelotin | 83 % / 83 % | oui | oui (Menue) | oui (pas d'attaque) | 3 | — | prés | jour et nuit |
| Veilleur | joueur | oui | oui (Personne) | oui (pas d'attaque) | 8 | — | c'est toi, et tes amis | jour et nuit |
| Fée-dragon | 50 % / 50 % | oui | oui (Reptile) | oui | 9 | 1,5 | prés, jungle et pics (rare) ; la flûte à dragon l'appelle | jour et nuit |
| Drake des parois | 83 % / 58 % | oui | oui (Reptile) | oui | 10 | 3 | prés, jungle et pics (rare) | jour et nuit |
| Balancin | 100 % / 100 % | oui | oui (Menue) | oui (pas d'attaque) | 3 | — | mousse de la jungle | jour et nuit |
| Fouisseur d'ambre | 100 % / 100 % | oui | oui (Menue) | oui (pas d'attaque) | 3 | — | sable des canyons | jour et nuit |
| Rôdeur d'ombre | 100 % / 100 % | oui | oui (Bete) | oui | 4 | 2,5 | sous terre ; en surface la nuit | jour et nuit |
| Kitsa | 100 % / 100 % | oui | oui (Personne) | oui (pas d'attaque) | 8 | — | villages dans les arbres, navires marchands | jour et nuit |
| Orque des lagons | 100 % / 100 % | oui | oui (Aquatique) | oui | 14 | 3 | au large | jour et nuit |
| Basilic | 50 % / 61 % | oui | oui (Reptile) | oui | 12 | 1 | canyons d'ambre | jour et nuit |
| Cabri de brume | 100 % / 100 % | oui | oui (Bete) | oui | 4 | 1 | herbe des pics de brume | jour et nuit |
| Dragon carmin | 56 % / 67 % | oui | oui (Reptile) | oui | 30 | 4 | ciel des pics de brume (très rare) | jour et nuit |
| Carpe-lune | 100 % / 100 % | oui | oui (Aquatique) | oui (pas d'attaque) | 1 | — | lacs, en banc | jour et nuit |
| Nélis | 100 % / 100 % | oui | oui (Personne) | oui (pas d'attaque) | 8 | — | villages lacustres, bateaux de pêche | jour et nuit |
| Méduse de vent | 100 % / 100 % | oui | oui (Aquatique) | oui | 3 | 0,8 | en l'air, au-dessus des prés, de la jungle et de l'eau | jour et nuit |
| Tortue-jardin | 56 % / 58 % | oui | oui (Bete) | oui (pas d'attaque) | 14 | — | prés (rare) | jour et nuit |
| Golem de mousse | 67 % / 33 % | oui | oui (Pierre) | oui | 20 | 3 | jungle (rare) | jour et nuit |
| Baleine céleste | 100 % / 83 % | oui | oui (Grande) | oui (pas d'attaque) | 40 | — | très haut dans le ciel (rare) | jour et nuit |
| Colosse d'ombre | 39 % / 33 % | oui | oui (Grande) | oui | 18 | 5 | grandes salles sous terre (rare) | jour et nuit |
| Étincelle des récifs | 100 % / 100 % | oui | oui (Aquatique) | oui (pas d'attaque) | 1 | — | mer | jour et nuit |
| Hippocampe de verre | 100 % / 100 % | oui | oui (Aquatique) | oui (pas d'attaque) | 2 | — | mer | jour et nuit |
| Plumet des nuages | 100 % / 100 % | oui | oui (Oiseau) | oui (pas d'attaque) | 1 | — | haut dans le ciel, près des îles | jour et nuit |
| Orune | 100 % / 100 % | oui | oui (Personne) | oui (pas d'attaque) | 14 | — | villages des vallées | jour et nuit |
| Aïran | 100 % / 100 % | oui | oui (Personne) | oui (pas d'attaque) | 8 | — | villages du ciel | jour et nuit |
| Aiguillette d'argent | 100 % / 100 % | oui | oui (Aquatique) | oui (pas d'attaque) | 1 | — | mer profonde | jour et nuit |
| Requin-marteau | 100 % / 100 % | oui | oui (Aquatique) | oui | 9 | 4 | mer profonde | jour et nuit |
| Crabe corail | 100 % / 100 % | oui | oui (Insecte) | oui (pas d'attaque) | 3 | — | fond de la mer et des lacs | jour et nuit |
| Mousseron | 83 % / 83 % | oui | oui (Menue) | oui (pas d'attaque) | 2 | — | prés | jour et nuit |
| Renard-braise | 67 % / 67 % | oui | oui (Bete) | oui (pas d'attaque) | 3 | — | prés | jour et nuit |
| Hibou-écorce | 83 % / 78 % | oui | oui (Oiseau) | oui (pas d'attaque) | 2 | — | prés | jour et nuit |
| Lièvre-pissenlit | 83 % / 83 % | oui | oui (Menue) | oui (pas d'attaque) | 2 | — | prés | jour et nuit |
| Ours-ruche | 50 % / 67 % | oui | oui (Grande) | oui | 12 | 3 | prés (rare) | jour et nuit |
| Cerf-cerisier | 58 % / 83 % | oui | oui (Bete) | oui | 7 | 3,5 | prés | jour et nuit |
| Écureuil-planeur | 92 % / 83 % | oui | oui (Menue) | oui (pas d'attaque) | 2 | — | prés | jour et nuit |
| Papillon-vitrail | 100 % / 56 % | oui | oui (Insecte) | oui (pas d'attaque) | 1 | — | prés | jour et nuit |
| Panthère-liane | 100 % / 100 % | oui | oui (Bete) | oui | 6 | 2,8 | jungle | jour et nuit, ne chasse que la nuit |
| Paresseux-jardin | 100 % / 100 % | oui | oui (Bete) | oui (pas d'attaque) | 6 | — | jungle | jour et nuit |
| Grenouille-cloche | 100 % / 100 % | oui | oui (Menue) | oui (pas d'attaque) | 2 | — | jungle | jour et nuit |
| Toucan-lanterne | 100 % / 100 % | oui | oui (Oiseau) | oui (pas d'attaque) | 2 | — | jungle | jour et nuit |
| Serpent-arc à plumes | 78 % / 100 % | oui | oui (Reptile) | oui | 6 | 2 | jungle | jour et nuit |
| Gorille de pierre moussue | 67 % / 89 % | oui | oui (Grande) | oui | 12 | 1,6 | jungle (rare) | jour et nuit |
| Lézard-cristal | 83 % / 78 % | oui | oui (Reptile) | oui (pas d'attaque) | 3 | — | canyons d'ambre | jour et nuit |
| Scorpion d'ambre | 72 % / 83 % | oui | oui (Insecte) | oui | 5 | 1,2 | canyons d'ambre | jour et nuit |
| Vautour-voile | 83 % / 89 % | oui | oui (Oiseau) | oui (pas d'attaque) | 3 | — | canyons d'ambre | jour et nuit |
| Bélier-roc | 83 % / 78 % | oui | oui (Bete) | oui | 7 | 3 | canyons d'ambre | jour et nuit |
| Ver des sables | 72 % / 67 % | oui | oui (Insecte) | oui | 7 | 3 | canyons d'ambre | jour et nuit |
| Fennec-écho | 78 % / 78 % | oui | oui (Menue) | oui (pas d'attaque) | 3 | — | canyons d'ambre | jour et nuit |
| Yéti doux | 33 % / 56 % | oui | oui (Grande) | oui | 12 | 1,5 | pics de brume (rare) | jour et nuit |
| Chèvre-nuage | 94 % / 94 % | oui | oui (Bete) | oui | 4 | 1,5 | pics de brume | jour et nuit |
| Aigle-tonnerre | 94 % / 94 % | oui | oui (Oiseau) | oui | 8 | 3 | pics de brume | jour et nuit |
| Loup de givre | 89 % / 94 % | oui | oui (Bete) | oui | 4 | 2 | pics de brume | jour et nuit, ne chasse que la nuit |
| Salamandre de brume | 94 % / 94 % | oui | oui (Reptile) | oui | 3 | 1 | pics de brume | jour et nuit |
| Cygne-lune | 83 % / 100 % | oui | oui (Oiseau) | oui | 3 | 2 | lacs | jour et nuit |
| Loutre-perle | 100 % / 100 % | oui | oui (Menue) | oui (pas d'attaque) | 3 | — | lacs | jour et nuit |
| Libellule géante | 100 % / 100 % | oui | oui (Insecte) | oui (pas d'attaque) | 1 | — | lacs | jour et nuit |
| Axolotl royal | 100 % / 100 % | oui | oui (Menue) | oui (pas d'attaque) | 2 | — | lacs | jour et nuit |
| Héron-roseau | 100 % / 100 % | oui | oui (Oiseau) | oui (pas d'attaque) | 3 | — | lacs | jour et nuit |
| Raie-manteau | 83 % / 100 % | oui | oui (Aquatique) | oui | 8 | 1,5 | mer | jour et nuit |
| Pieuvre des récifs | 83 % / 83 % | oui | oui (Aquatique) | oui | 5 | 0,5 | mer | jour et nuit |
| Murène-ruban | 100 % / 100 % | oui | oui (Aquatique) | oui | 4 | 3 | mer | jour et nuit |
| Tortue marine | 83 % / 89 % | oui | oui (Aquatique) | oui (pas d'attaque) | 9 | — | mer | jour et nuit |
| Dauphin-comète | 78 % / 100 % | oui | oui (Aquatique) | oui (pas d'attaque) | 7 | — | mer | jour et nuit |
| Poisson-lanterne des abysses | 100 % / 100 % | oui | oui (Aquatique) | oui | 3 | 0,5 | mer | jour et nuit |
| Homard-forteresse | 50 % / 50 % | oui | oui (Insecte) | oui | 10 | 2 | mer (rare) | jour et nuit |
| Léviathan | dans son antre | oui | oui (Grande) | oui | 90 | 4,5 | son antre : le cercle englouti, au fond de la mer | jour et nuit |
| Raie des nuages | 50 % / 83 % | oui | oui (Grande) | oui | 8 | 1,5 | ciel | jour et nuit |
| Colibri-prisme | 50 % / 83 % | oui | oui (Oiseau) | oui (pas d'attaque) | 1 | — | ciel | jour et nuit |
| Panthère ailée | 58 % / 50 % | oui | oui (Bete) | oui | 10 | 4 | ciel | jour et nuit |
| Ballonneau | 83 % / 67 % | oui | oui (Menue) | oui (pas d'attaque) | 2 | — | ciel | jour et nuit |
| Phénix | 33 % / 22 % | oui | oui (Oiseau) | oui | 16 | 2 | ciel (rare) | jour et nuit |
| Chauve-souris velours | 78 % / 78 % | oui | oui (Menue) | oui | 2 | 1,5 | grottes | jour et nuit |
| Taupe-géode | 72 % / 78 % | oui | oui (Menue) | oui (pas d'attaque) | 3 | — | grottes | jour et nuit |
| Araignée tisse-lumière | 50 % / 78 % | oui | oui (Insecte) | oui | 4 | 0,7 | grottes | jour et nuit |
| Feu-follet | 72 % / 72 % | oui | oui (Esprit) | oui | 2 | 0,5 | grottes | jour et nuit dans les grottes, la nuit dans les prés |
| Tortue-montagne | 33 % / 33 % | oui | oui (Grande) | oui (pas d'attaque) | 24 | — | prés (rare) | jour et nuit |
| Golem-montagne | boss : pas encore | oui | oui (Pierre) | oui (pas d'attaque) | 40 | — | pas encore dans le monde (boss) | — |
| Guivre des cavernes | dans son antre | oui | oui (Reptile) | oui | 80 | 4 | son antre : la fosse de la guivre | jour et nuit |
| Harpie d'orage | dans son antre | oui | oui (Oiseau) | oui | 70 | 3,5 | son antre : l'aire d'orage | jour et nuit |
| Léviathan des nuages | dans son antre | oui | oui (Grande) | oui | 100 | 4 | au-dessus de l'autel des nuées | jour et nuit |
| Hydre des roseaux | dans son antre | oui | oui (Reptile) | oui | 80 | 4 | son antre : le marais de l'hydre | jour et nuit |
| Songecreux | 33 % / 67 % | oui | oui (Esprit) | oui | 14 | 3,5 | en surface, loin des lampes | la nuit seulement |
| Chuchoteur | 50 % / 50 % | oui | oui (Esprit) | oui | 3 | 0,8 | en surface, loin des lampes | la nuit seulement |
| Pantin | 39 % / 50 % | oui | oui (Esprit) | oui | 5 | 2,5 | en surface, loin des lampes | la nuit seulement |
| Mange-rêves | 75 % / 42 % | oui | oui (Esprit) | oui | 9 | 2,5 | en surface, loin des lampes | la nuit seulement |
| Brame-nuit | 56 % / 50 % | oui | oui (Esprit) | oui | 9 | 5 | en surface, loin des lampes | la nuit seulement |
| Main rampante | 67 % / 56 % | oui | oui (Esprit) | oui | 2 | 1 | en surface, loin des lampes | la nuit seulement |
| Écumeur | 100 % / 100 % | oui | oui (Personne) | oui | 5 | 2,5 | navires pirates, loin du départ | jour et nuit |
| Capitaine écumeur | 100 % / 100 % | oui | oui (Personne) | oui | 12 | 2 | navires pirates, loin du départ | jour et nuit |
| Méduse-cathédrale | 67 % / 67 % | oui | oui (Aquatique) | oui (pas d'attaque) | 12 | — | grands fonds : forêts de varech, jardins des fonds, fosses (rare) | jour et nuit |
| Nautile à spirale | 100 % / 100 % | oui | oui (Aquatique) | oui (pas d'attaque) | 5 | — | grands fonds : récifs de corail, forêts de varech, champs de coquilles, jardins des fonds | jour et nuit |
| Dragon de varech | 100 % / 100 % | oui | oui (Aquatique) | oui (pas d'attaque) | 6 | — | grands fonds : récifs de corail, forêts de varech | jour et nuit |
| Bénitier dormeur | 100 % / 100 % | oui | oui (Pierre) | oui | 10 | 2,5 | grands fonds : champs de coquilles | jour et nuit |
| Limace de soie | 92 % / 100 % | oui | oui (Aquatique) | oui (pas d'attaque) | 3 | — | grands fonds : récifs de corail, champs de coquilles, jardins des fonds | jour et nuit |
| Bernard-citadelle | 92 % / 92 % | oui | oui (Insecte) | oui (pas d'attaque) | 18 | — | grands fonds : récifs de corail, champs de coquilles, jardins des fonds | jour et nuit |
| Oursin-astre | 92 % / 92 % | oui | oui (Insecte) | oui | 6 | 1,2 | grands fonds : récifs de corail, champs de coquilles, fosses | jour et nuit |
| Calmar d'encre | 92 % / 83 % | oui | oui (Aquatique) | oui | 7 | 1 | grands fonds : jardins des fonds, fosses | jour et nuit |
| Anguille-foudre | 100 % / 100 % | oui | oui (Aquatique) | oui | 6 | 3 | grands fonds : forêts de varech, fosses | jour et nuit |
| Scaphandre errant | 75 % / 100 % | oui | oui (Pierre) | oui | 14 | 3,2 | grands fonds, près des épaves | jour et nuit |
| Ver des cheminées | 100 % / 67 % | oui | oui (Aquatique) | oui | 8 | 1,6 | grands fonds : fosses | jour et nuit |
| Baudroie-lanterne | 92 % / 100 % | oui | oui (Aquatique) | oui | 10 | 3,4 | grands fonds : fosses | jour et nuit |
| Chapelet des gouffres | 83 % / 83 % | oui | oui (Aquatique) | oui | 8 | 0,8 | grands fonds : jardins des fonds, fosses | jour et nuit |
| Raie-constellation | 92 % / 92 % | oui | oui (Aquatique) | oui (pas d'attaque) | 14 | — | grands fonds : champs de coquilles, jardins des fonds | jour et nuit |
| Lampyre des fonds | 100 % / 100 % | oui | oui (Aquatique) | oui (pas d'attaque) | 1 | — | grands fonds : récifs de corail, forêts de varech, jardins des fonds, fosses | jour et nuit |

## Les boss et leurs antres

Chaque monde a cinq antres, toujours aux mêmes endroits pour une graine, à quelques centaines de blocs du départ.
Ils sont marqués en rose sur la carte (touche M). Les constructions n'apparaissent que dans les **mondes neufs** ;
dans un monde d'avant, le boss est bien là, mais sur le paysage tel quel.

**Comment se passe un combat** : il dort. Approche, il rugit (il se redresse) puis frappe ou lance quelque chose,
et reste un instant sans défense : c'est là qu'il faut frapper. La cible est choisie au rugissement, un pas de côté
suffit. Sous les deux tiers puis sous le tiers de sa vie, il change de phase : plus rapide, et au dernier tiers il
lance trois boules en éventail. Si tu t'éloignes, il rentre et guérit. Vaincu, il revient après 30 minutes.
Il ne casse aucun bloc, et il dort en mode créatif.

| Boss | Antre | Particularité | Récompense assurée |
|---|---|---|---|
| Hydre des roseaux | marais : un îlot entouré de grands troncs, dans un lac | crache du venin ; au dernier tiers, elle se referme lentement | Talisman d'ambre |
| Guivre des cavernes | fosse à gradins, côtes géantes et cristaux | tient ta pioche pour un appel : elle se réveille de deux fois plus loin | Bottes carmines |
| Harpie d'orage | aire de basalte, six aiguilles et un grand nid | tourne en lançant la foudre, puis pique | Cape de cristal |
| Léviathan des nuages | autel pâle à quatre colonnes | orages d'en haut, puis il fond sur toi | Cape carmine |
| Léviathan | cercle de colonnes au fond de la mer | charge dans l'eau, remonte souffler près de la surface | Talisman de lunargent |

Code : `src/Lumera.Core/BossFight.cs` (combats), `src/Lumera.Core/Lairs.cs` (antres), tests `LairTests.cs`.

## Ce qui manque par rapport à la demande d'origine

- **Les quatre légendaires** (une fée-dragon, un drake, un basilic et une orque géants, avec antre, combat, capture
  et monture à plusieurs) : rien n'est fait.
- **Léviathan des nuages « à dos de dragon »** : il se combat à pied ; on peut l'attaquer depuis une monture, sans
  combat aérien prévu exprès.
- **Plantes-mâchoires** : présentes comme plantes qui mordent, pas comme créatures (ni vie, ni butin, ni fiche).

## Ce qui a été vérifié, et comment

- **Tests automatiques, pour toutes les espèces** (`tests/Lumera.Tests/SpeciesTests.cs`) : elle se déplace sans
  s'enfoncer ni rester en l'air, même frappée ; elle peut être vaincue et laisse un butin de sa table ; son cadeau et
  son apprivoisement marchent ; ses tirs partent de sa tête ; son attaque se voit.
- **Apparition** : un monde a été simulé de jour et de nuit dans chaque pays, les grottes, les îles et près des
  navires. Toutes les espèces attendues sont apparues. La fréquence exacte n'a pas été jugée.
- **Images** (seulement quelques espèces) : tirs, poses de mort, géants.
- **Pas vérifié** : en jouant à la souris, à deux machines, les sons à l'oreille, les animations en continu.

## Ce qui a été amélioré ensuite

- Les larges bêtes comptent leurs flancs : elles n'entrent plus dans les murs ni les talus.
- Le dragon carmin se pose sur les cimes et les toits, sans les traverser.
- Il fait quatre fois la fée-dragon : c’est un boss (barre de vie, trois boules sous le tiers de sa vie, pas de recul), on se cogne à son corps et l’on peut marcher dessus.
- Un tireur arrêté par un mur contourne l'obstacle au lieu de tirer dedans (sauf les écumeurs, sur leur navire).

## Le tableau

« Fuit » : paisible, elle s'enfuit quand on la frappe. « Riposte » : paisible, mais elle se défend.
Les dégâts sont en points de vie par seconde. La galerie affiche toutes ces créatures.

| Créature | Où et quand | Cadeaux et monture | Attaque | Vie | Butin possible | Corrigé ou à signaler |
|---|---|---|---|---|---|---|
| Cerf-lanterne | prés, en petits groupes |  | Fuit | 6 | Viande crue, Cuir, Lunargent | Rien à signaler |
| Pelotin | prés ; élevage |  | Fuit | 3 | Duvet de lune, Viande crue | Rien à signaler |
| Veilleur | joueurs (aucun sauvage) |  | Fuit | 8 | Galette de lune, Graines de blé-lune | Rien à signaler |
| Fée-dragon | prés et forêts (rare) ; flûte à dragon | monture (Baie-lanterne) | Riposte : tir (portée 9), 1,5/s, ralentit | 9 | Viande crue, Écaille, Plume, Cristal de mémoire | Redescend au sol après un appel ou une bagarre ; tir évitable |
| Drake des parois | prés et forêts (rare) | monture (Galette de lune) | Riposte : bond, 3/s | 10 | Viande crue, Écaille, Cuir, Croc | Rien à signaler |
| Balancin | mousse de la jungle |  | Fuit | 3 | Viande crue, Cuir, Nectar de lanterne | Rien à signaler |
| Fouisseur d'ambre | sable des canyons |  | Fuit | 3 | Viande crue, Cuir, Ambre de braise | Rien à signaler |
| Rôdeur d'ombre | la nuit ; sous terre |  | Monstre : bond, 2,5/s | 4 | Cristal de mémoire, Croc | Rien à signaler |
| Kitsa | villages, navires marchands |  | Fuit | 8 | Galette de lune, Graines de blé-lune, Baie-lanterne | Rien à signaler |
| Orque des lagons | au large | monture (Nectar de lanterne) | Riposte : pique et repart, 3/s, repousse | 14 | Viande crue, Cuir, Croc | Rien à signaler |
| Basilic | canyons | monture (Ragoût des profondeurs) | Riposte : tir (portée 8), 1/s, ralentit | 12 | Viande crue, Écaille, Croc | Tir évitable, arrêté par les murs, visible par les amis |
| Cabri de brume | herbe de brume |  | Riposte : charge, 1/s, repousse | 4 | Viande crue, Cuir, Croc | Rien à signaler |
| Dragon carmin | au-dessus des pics de brume (très rare) |  | Riposte : souffle de feu (portée 36), 4/s, venin ; boss | 30 | Écaille carmine, Écaille, Viande crue, Croc | Tir parti de la gueule, évitable ; s'affaisse en mourant. Se pose sur les cimes et les toits |
| Carpe-lune | lacs, en banc |  | Fuit | 1 | Carpe-lune, Écaille | Rien à signaler |
| Nélis | villages lacustres, barques de pêche |  | Fuit | 8 | Galette de lune, Graines de blé-lune, Carpe-lune | Rien à signaler |
| Méduse de vent | en l'air, prés, jungle et eau |  | Riposte : contact, 0,8/s, venin | 3 | Nectar de lanterne, Cristal de mémoire | Rien à signaler |
| Tortue-jardin | prés (rare) |  | Fuit | 14 | Viande crue, Écaille, Baie-lanterne | S'affaisse au lieu de se coucher sur le flanc ; ne flotte plus |
| Golem de mousse | jungle (rare) |  | Riposte : contact, 3/s, repousse, cuirassé | 20 | Mousse de voûte, Graines de blé-lune, Cristal de mémoire | Rien à signaler |
| Baleine céleste | très haut dans le ciel (rare) |  | Fuit | 40 | Viande crue, Cuir, Lunargent, Cristal de mémoire | Ne bascule plus : elle s'enfonce doucement en mourant |
| Colosse d'ombre | grandes salles sous terre (rare) |  | Monstre : contact, 5/s, repousse, cuirassé | 18 | Cristal de mémoire | Rien à signaler |
| Étincelle des récifs | mer, en banc |  | Fuit | 1 | Carpe-lune | Rien à signaler |
| Hippocampe de verre | mer, près du fond |  | Fuit | 2 | Écaille, Coquillage nacré | Rien à signaler |
| Plumet des nuages | îles flottantes, en volée |  | Fuit | 1 | Viande crue, Plume | Rien à signaler |
| Orune | villages des vallées |  | Fuit | 14 | Galette de lune, Graines de blé-lune, Blé-lune | Rien à signaler |
| Aïran | villages du ciel |  | Fuit | 8 | Galette de lune, Graines de blé-lune, Plume | Rien à signaler |
| Aiguillette d'argent | mer profonde, en banc |  | Fuit | 1 | Carpe-lune | Rien à signaler |
| Requin-marteau | mer profonde |  | Riposte : pique et repart, 4/s | 9 | Carpe-lune, Viande crue, Cuir, Croc | Rien à signaler |
| Crabe corail | fond de la mer |  | Fuit | 3 | Viande crue, Coquillage nacré | Rien à signaler |
| Mousseron | prés (jusqu'à 3), marche | Graines de blé-lune → Champignon-phare | Fuit | 2 | Champignon-phare, Viande crue | Rien à signaler |
| Renard-braise | prés (jusqu'à 2), marche |  | Fuit | 3 | Viande crue, Cuir, Croc | Rien à signaler |
| Hibou-écorce | prés, marche |  | Fuit | 2 | Viande crue, Plume | Rien à signaler |
| Lièvre-pissenlit | prés (jusqu'à 3), marche |  | Fuit | 2 | Viande crue, Cuir, Duvet de lune | Rien à signaler |
| Ours-ruche | prés (rare), marche | main vide → Nectar de lanterne ; monture (Galette de lune) | Riposte : contact, 3/s, venin | 12 | Viande crue, Cuir, Nectar de lanterne, Croc | apprivoisement corrigé en partie rejointe (la bête sauvage restait) |
| Cerf-cerisier | prés (jusqu'à 2), marche | monture (Baie-lanterne) | Riposte : charge, 3,5/s, repousse | 7 | Viande crue, Cuir, Baie-lanterne | apprivoisement corrigé en partie rejointe (la bête sauvage restait) |
| Écureuil-planeur | prés (jusqu'à 2), marche |  | Fuit | 2 | Viande crue, Cuir, Graines de blé-lune | Rien à signaler |
| Papillon-vitrail | prés (jusqu'à 3), vole |  | Fuit | 1 | Cristal de mémoire, Duvet de lune | Rien à signaler |
| Panthère-liane | jungle, marche | monture (Ragoût des profondeurs) | Monstre de nuit : bond, 2,8/s | 6 | Duvet de lune, Cuir, Viande crue, Croc | Frappée de jour, elle se défend ; apprivoisable en partie rejointe |
| Paresseux-jardin | jungle, marche | main vide → Baie-lanterne | Fuit | 6 | Viande crue, Cuir, Baie-lanterne | Rien à signaler |
| Grenouille-cloche | jungle (jusqu'à 3), marche |  | Fuit | 2 | Viande crue, Cristal de mémoire | Rien à signaler |
| Toucan-lanterne | jungle (jusqu'à 2), vole |  | Fuit | 2 | Viande crue, Plume | Rien à signaler |
| Serpent-arc à plumes | jungle, vole |  | Riposte : bond, 2/s, venin | 6 | Viande crue, Écaille, Plume, Croc | Rien à signaler |
| Gorille de pierre moussue | jungle (rare), marche |  | Monstre : tir (portée 8), 1,6/s, repousse | 12 | Lunargent, Cuir, Viande crue | Tir évitable, arrêté par les murs, visible par les amis |
| Lézard-cristal | canyons (jusqu'à 2), marche |  | Fuit | 3 | Viande crue, Écaille, Cristal de mémoire | Rien à signaler |
| Scorpion d'ambre | canyons, marche |  | Monstre : contact, 1,2/s, venin, cuirassé | 5 | Ambre de braise, Écaille | Rien à signaler |
| Vautour-voile | canyons (jusqu'à 2), vole |  | Fuit | 3 | Viande crue, Plume | Rien à signaler |
| Bélier-roc | canyons (jusqu'à 2), marche | Blé-lune → Ambre de braise ; monture (Galette de lune) | Riposte : charge, 3/s, repousse | 7 | Viande crue, Cuir, Croc | apprivoisement corrigé en partie rejointe (la bête sauvage restait) |
| Ver des sables | canyons, marche |  | Monstre : contact, 3/s, soulève | 7 | Ambre de braise, Viande crue | Rien à signaler |
| Fennec-écho | canyons (jusqu'à 2), marche |  | Fuit | 3 | Viande crue, Cuir | Rien à signaler |
| Yéti doux | pics de brume (rare), marche | Baie-lanterne → Lunargent | Riposte : tir (portée 10), 1,5/s, ralentit | 12 | Viande crue, Cuir, Duvet de lune, Lunargent | Tir évitable, arrêté par les murs, visible par les amis |
| Chèvre-nuage | pics de brume (jusqu'à 3), marche | Blé-lune → Duvet de lune | Riposte : charge, 1,5/s, repousse | 4 | Viande crue, Cuir, Duvet de lune | Rien à signaler |
| Aigle-tonnerre | pics de brume, vole | Carpe-lune → Lanterne de veilleur ; monture (Ragoût des profondeurs) | Riposte : tir (portée 10), 3/s, soulève | 8 | Viande crue, Plume, Croc | Tir évitable, arrêté par les murs, visible par les amis ; apprivoisement corrigé en partie rejointe (la bête sauvage restait) |
| Loup de givre | pics de brume (jusqu'à 3), marche | Carpe-lune → Cristal de mémoire ; monture (Ragoût des profondeurs) | Monstre de nuit : contact, 2/s, ralentit | 4 | Cristal de mémoire, Cuir, Viande crue, Croc | Frappé de jour, il se défend (avant : aucune réaction) ; apprivoisable en partie rejointe |
| Salamandre de brume | pics de brume (jusqu'à 2), marche | Baie-lanterne → Lunargent | Riposte : tir (portée 6), 1/s, ralentit | 3 | Viande crue, Écaille | Tir évitable, arrêté par les murs, visible par les amis |
| Cygne-lune | lacs (jusqu'à 2), flotte | Baie-lanterne → Duvet de lune | Riposte : contact, 2/s, repousse | 3 | Viande crue, Plume, Duvet de lune | Ne reste plus bloqué quand on le frappe, ne monte plus en l'air |
| Loutre-perle | lacs (jusqu'à 2), flotte | Carpe-lune → Coquillage nacré | Fuit | 3 | Viande crue, Cuir, Coquillage nacré | Peut de nouveau fuir à la nage |
| Libellule géante | lacs (jusqu'à 3), vole |  | Fuit | 1 | Écaille | Rien à signaler |
| Axolotl royal | lacs (jusqu'à 2), au fond |  | Fuit | 2 | Viande crue, Coquillage nacré | Rien à signaler |
| Héron-roseau | lacs, flotte |  | Fuit | 3 | Viande crue, Plume, Carpe-lune | Peut de nouveau fuir à la nage |
| Raie-manteau | mer, nage | monture (Carpe grillée) | Riposte : contact, 1,5/s, ralentit | 8 | Carpe-lune, Cuir, Viande crue | apprivoisement corrigé en partie rejointe (la bête sauvage restait) |
| Pieuvre des récifs | mer (jusqu'à 2), au fond |  | Riposte : tir (portée 7), 0,5/s, souffle coupé | 5 | Viande crue, Coquillage nacré | Tir évitable, arrêté par les murs, visible par les amis |
| Murène-ruban | mer, nage |  | Monstre : pique et repart, 3/s | 4 | Carpe-lune, Écaille, Croc | Rien à signaler |
| Tortue marine | mer (jusqu'à 2), nage | main vide → Coquillage nacré ; monture (Graines de blé-lune) | Fuit | 9 | Viande crue, Écaille, Coquillage nacré | apprivoisement corrigé en partie rejointe (la bête sauvage restait) |
| Dauphin-comète | mer (jusqu'à 3), nage | monture (Carpe-lune) | Fuit | 7 | Carpe-lune, Viande crue, Cuir | apprivoisement corrigé en partie rejointe (la bête sauvage restait) |
| Poisson-lanterne des abysses | mer (jusqu'à 2), nage |  | Monstre : tir (portée 7), 0,5/s, souffle coupé | 3 | Lunargent, Carpe-lune | Tir évitable, arrêté par les murs, visible par les amis |
| Homard-forteresse | mer (rare), au fond | monture (Carpe grillée) | Monstre : contact, 2/s, ralentit, cuirassé | 10 | Coquillage nacré, Viande crue, Écaille | S'affaisse au lieu de se coucher ; apprivoisement corrigé en partie rejointe (la bête sauvage restait) |
| Léviathan | son antre : le cercle englouti, au fond de la mer |  | Boss en trois phases | 90 | voir plus bas | Testé |
| Raie des nuages | ciel, vole | monture (Nectar de lanterne) | Riposte : contact, 1,5/s, repousse | 8 | Viande crue, Cuir, Duvet de lune | S'affaisse au lieu de se coucher ; apprivoisement corrigé en partie rejointe (la bête sauvage restait) |
| Colibri-prisme | ciel (jusqu'à 3), vole | Nectar de lanterne → Graines de blé-lune | Fuit | 1 | Plume, Cristal de mémoire | Rien à signaler |
| Panthère ailée | ciel, vole | monture (Carpe-lune) | Riposte : bond, 4/s, repousse | 10 | Viande crue, Cuir, Plume, Croc | apprivoisement corrigé en partie rejointe (la bête sauvage restait) |
| Ballonneau | ciel (jusqu'à 3), vole |  | Fuit | 2 | Duvet de lune | Rien à signaler |
| Phénix | ciel (rare), vole | main vide → Ambre de braise | Riposte : tir (portée 10), 2/s, venin | 16 | Plume, Ambre de braise | Tir évitable, arrêté par les murs, visible par les amis |
| Chauve-souris velours | grottes (jusqu'à 4), vole |  | Monstre : pique et repart, 1,5/s | 2 | Duvet de lune, Croc | Rien à signaler |
| Taupe-géode | grottes, marche | Racines pendantes → Cristal de mémoire | Fuit | 3 | Viande crue, Cuir, Cristal de mémoire | Rien à signaler |
| Araignée tisse-lumière | grottes, marche | Fleur-étoile → Duvet de lune | Monstre : tir (portée 7), 0,7/s, ralentit | 4 | Duvet de lune, Croc | Tir évitable, arrêté par les murs, visible par les amis |
| Feu-follet | grottes (jusqu'à 2), vole |  | Riposte : pique et repart, 0,5/s, affame | 2 | Cristal de mémoire, Ambre de braise | Rien à signaler |
| Tortue-montagne | prés (rare), marche | main vide → Cristal de mémoire | Fuit | 24 | Viande crue, Écaille, Cristal de mémoire | S'affaisse au lieu de se coucher ; ne flotte plus. |
| Golem-montagne | pas encore dans le monde (boss) |  | pas de combat (à venir) | 40 | Cristal de mémoire, Lunargent, Pierre | Rien à signaler |
| Guivre des cavernes | son antre : la fosse de la guivre |  | Boss en trois phases | 80 | voir plus bas | Testé |
| Harpie d'orage | son antre : l'aire d'orage |  | Boss en trois phases | 70 | voir plus bas | Testé |
| Léviathan des nuages | au-dessus de l'autel des nuées |  | Boss en trois phases | 100 | voir plus bas | Testé |
| Hydre des roseaux | son antre : le marais de l'hydre |  | Boss en trois phases | 80 | voir plus bas | Testé |
| Songecreux | la nuit, en surface, loin des lampes |  | Monstre : contact, 3,5/s, ralentit | 14 | Cristal de mémoire | Rien à signaler |
| Chuchoteur | la nuit, en surface, loin des lampes |  | Monstre : tir (portée 9), 0,8/s, affame | 3 | Cristal de mémoire | Tir évitable, arrêté par les murs, visible par les amis |
| Pantin | la nuit, en surface, loin des lampes |  | Monstre : saccades, 2,5/s | 5 | Bâton | Rien à signaler |
| Mange-rêves | la nuit, en surface, loin des lampes |  | Monstre : contact, 2,5/s, aspire, cuirassé | 9 | Duvet de lune | Rien à signaler |
| Brame-nuit | la nuit, en surface, loin des lampes |  | Monstre : charge, 5/s, repousse | 9 | Lunargent, Cuir, Croc | Rien à signaler |
| Main rampante | la nuit, en surface, loin des lampes |  | Monstre : contact, 1/s, ralentit | 2 | Cristal de mémoire | Rien à signaler |
| Écumeur | navires pirates |  | Monstre : contact, 2,5/s, vole le sac | 5 | Cristal de mémoire, Galette de lune, Cuir | Ne blesse plus à travers une cloison ; corps emporté avec le navire |
| Capitaine écumeur | navires pirates |  | Monstre : tir (portée 14), 2/s | 12 | Cristal de mémoire, Lunargent, Pierre de rappel | Tir évitable et arrêté par les cloisons ; corps emporté avec le navire |

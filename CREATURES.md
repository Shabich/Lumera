# Créatures à faire

Liste proposée le 2026-12-29. Cocher celles qui sont faites ; à l'utilisateur de choisir l'ordre.

## Prés et forêts

- [x] 1. Mousseron (hérisson à champignons)
- [x] 2. Renard-braise
- [x] 3. Hibou-écorce
- [x] 4. Lièvre-pissenlit
- [x] 5. Ours-ruche
- [x] 6. Cerf-cerisier
- [x] 7. Écureuil-planeur
- [x] 8. Papillon-vitrail

## Jungle

- [x] 9. Panthère-liane
- [x] 10. Paresseux-jardin
- [x] 11. Grenouille-cloche
- [x] 12. Toucan-lanterne
- [x] 13. Serpent-arc à plumes
- [x] 14. Gorille de pierre moussue

## Canyons

- [x] 15. Lézard-cristal
- [x] 16. Scorpion d'ambre
- [x] 17. Vautour-voile
- [x] 18. Bélier-roc
- [x] 19. Ver des sables
- [x] 20. Fennec-écho

## Pics et brume

- [x] 21. Yéti doux
- [x] 22. Chèvre-nuage
- [x] 23. Aigle-tonnerre
- [x] 24. Loup de givre
- [x] 25. Salamandre de brume

## Lacs

- [x] 26. Cygne-lune
- [x] 27. Loutre-perle
- [x] 28. Libellule géante
- [x] 29. Axolotl royal
- [x] 30. Héron-roseau

## Mers

- [x] 31. Raie-manteau
- [x] 32. Pieuvre des récifs
- [x] 33. Murène-ruban
- [x] 34. Tortue marine
- [x] 35. Dauphin-comète
- [x] 36. Poisson-lanterne des abysses
- [x] 37. Homard-forteresse
- [x] 38. Léviathan

## Ciel et îles

- [x] 39. Raie des nuages (monture)
- [x] 40. Colibri-prisme
- [x] 41. Panthère ailée
- [x] 42. Ballonneau
- [x] 43. Phénix

## Grottes et nuit

- [x] 44. Chauve-souris velours
- [x] 45. Taupe-géode
- [x] 46. Araignée tisse-lumière
- [x] 47. Feu-follet
- [x] 48. Tortue-montagne

## Fiches des assets

Modèles dans `src/Lumera.Core/Bestiary/` (un fichier par région), visibles dans la galerie, rubrique « Créatures ».
Image d'une créature sans ouvrir le jeu : `dotnet run --project tools/apercu -- <dossier> NomEspece`.

**Dans le monde :** elles apparaissent chacune dans son pays (le Léviathan, un boss, dans son antre). Clic droit avec
ce qu'elle aime (ou la main vide) pour recevoir un présent ; la tenir en main la fait approcher.

| Créature | Ce qu'elle attend | Ce qu'elle donne |
|---|---|---|
| Mousseron | graines | un champignon-phare |
| Ours-ruche | main vide | nectar |
| Paresseux-jardin | main vide | baies |
| Bélier-roc | blé-lune | ambre de braise |
| Yéti doux | baie | lunargent |
| Chèvre-nuage | blé-lune | duvet |
| Aigle-tonnerre | carpe | une lanterne |
| Loup de givre | carpe | un cristal |
| Salamandre de brume | baie | lunargent |
| Cygne-lune | baie | duvet |
| Loutre-perle | carpe | un coquillage nacré |
| Tortue marine | main vide | un coquillage nacré |
| Colibri-prisme | nectar | graines |
| Phénix | main vide | ambre de braise |
| Taupe-géode | racines pendantes | cristaux |
| Araignée tisse-lumière | fleur-étoile | duvet |
| Tortue-montagne | main vide | cristaux |

**Pas encore fait :** monter ou se faire suivre par les nouvelles créatures, leurs combats, et les autres
usages de leur description (filons indiqués, grottes, traînées…).

| N° | Créature | Rôle | Triangles |
|---|---|---|---|
| 1 | Mousseron | Un hérisson qui cultive des champignons sur son dos. Il trottine dans la mousse et se roule pour dormir. | 6720 |
| 2 | Renard-braise | Vif et joueur. La flamme de sa queue réchauffe sans jamais brûler. | 3198 |
| 3 | Hibou-écorce | Il se tient si immobile qu'on le prend pour une souche, jusqu'à ce que ses yeux d'ambre s'ouvrent. | 2578 |
| 4 | Lièvre-pissenlit | Il bondit dans les prés en semant des aigrettes. Détale si on lui court après. | 5504 |
| 5 | Ours-ruche | Lent et débonnaire. Des abeilles ont bâti leur ruche sur son dos : il sent le miel et les fleurs. | 15712 |
| 6 | Cerf-cerisier | Ses bois fleurissent toute l'année. Il marche sans bruit et laisse des pétales derrière lui. | 7100 |
| 7 | Écureuil-planeur | Il saute de branche en branche et plane avec ses membranes. Son panache est plus gros que lui. | 2480 |
| 8 | Papillon-vitrail | Ses ailes sont des vitraux qui éclairent doucement le sous-bois. | 1406 |
| 9 | Panthère-liane | Elle se coule entre les troncs sans un bruit. Des lianes fleuries vivent sur elle. | 5996 |
| 10 | Paresseux-jardin | Il bouge si peu qu'un jardin a poussé sur son dos, avec un arbre et un petit oiseau. | 5628 |
| 11 | Grenouille-cloche | Quand sa gorge de verre se balance, toute la jungle entend sonner. | 4116 |
| 12 | Toucan-lanterne | Son bec luit comme un lampion de papier. La nuit, la jungle en est constellée. | 2514 |
| 13 | Serpent-arc à plumes | Un arc-en-ciel qui ondule dans les fougères. On dit qu'il suit les averses. | 4682 |
| 14 | Gorille de pierre moussue | Un gardien de pierre très doux. Un cœur de cristal bat sous sa mousse. | 12338 |
| 15 | Lézard-cristal | Se chauffe sur les rebords des Canyons d'Ambre. La nuit, ses cristaux éclairent les gorges et trahissent les filons. | 6456 |
| 16 | Scorpion d'ambre | Rôde au pied des arches des Canyons d'Ambre. Susceptible : sa lanterne s'embrase avant qu'il pique. Il garde les veines d'ambre de braise. | 7352 |
| 17 | Vautour-voile | Plane entre les gorges des Canyons d'Ambre, porté par l'air chaud. Là où il tournoie, un souvenir attend souvent d'être retrouvé. | 7650 |
| 18 | Bélier-roc | Grimpe les corniches des Canyons d'Ambre. Paisible tant qu'on ne le bouscule pas ; ses cornes fendent la roche et mettent l'ambre à nu. | 7572 |
| 19 | Ver des sables | Dort sous le sable des Canyons d'Ambre et surgit quand on marche trop fort. En replongeant, il retourne la terre et remonte de l'ambre. | 16244 |
| 20 | Fennec-écho | Petit veilleur des sables des Canyons d'Ambre. Ses oreilles entendent sous la roche : il dresse la queue près d'une grotte ou d'un souvenir enfoui. | 2058 |
| 21 | Yéti doux | Géant jardinier des hautes vallées. Offre-lui des baies : il te donne du lunargent et porte un pin sur l'épaule. | 8010 |
| 22 | Chèvre-nuage | Broute les corniches dans la brume. Offre-lui du blé-lune : elle laisse une laine légère qui amortit les chutes. | 11364 |
| 23 | Aigle-tonnerre | Niche sur les aiguilles et annonce l'orage. Offre-lui un poisson : ses plumes-éclairs font de belles lanternes. | 9316 |
| 24 | Loup de givre | Veille en meute sur les crêtes. Offre-lui du poisson : il te suit et ses cristaux éclairent la nuit. | 7328 |
| 25 | Salamandre de brume | Se glisse près des cascades et fume de la brume. Offre-lui des baies : elle te montre les filons de lunargent. | 3752 |
| 26 | Cygne-lune | Glisse la nuit sur les Lacs Miroirs en éclairant l'eau. Offre-lui une baie : il te laisse une plume de lune. | 5972 |
| 27 | Loutre-perle | Joueuse des rives et des eaux claires. Offre-lui un poisson : elle plonge et te rapporte une perle. | 3676 |
| 28 | Libellule géante | Vole au ras des roseaux et ne se pose que sur les nénuphars-lampes. Les Nélis suivent son éclat pour trouver les plantes rares. | 2864 |
| 29 | Axolotl royal | Sommeille dans la vase des eaux peu profondes. Reste près de lui : sa couronne veille et ta sève revient plus vite. | 3008 |
| 30 | Héron-roseau | Immobile parmi les roseaux, il guette les poissons. Là où il pêche, ton filet se remplit : suis-le. | 4978 |
| 31 | Raie-manteau | Plane au large des récifs en déployant son manteau étoilé. On s'accroche à ses cornes pour traverser l'océan. | 4050 |
| 32 | Pieuvre des récifs | Vit entre les rochers des hauts-fonds et fait luire ses anneaux quand on l'approche. | 5012 |
| 33 | Murène-ruban | Ondule hors des crevasses des récifs. Vive et curieuse, elle indique les grottes sous-marines. | 5032 |
| 34 | Tortue marine | Broute les prairies sous-marines. Nage à côté d'elle : ses écailles tombées donnent de la nacre. | 7078 |
| 35 | Dauphin-comète | Bondit au-dessus des vagues en laissant une traînée d'étoiles. Il guide les barques vers les îles. | 5222 |
| 36 | Poisson-lanterne des abysses | Veille dans le noir des fosses. Sa lampe éclaire les épaves et les souvenirs engloutis. | 4434 |
| 37 | Homard-forteresse | Géant paisible des bas-fonds qui porte une cité de corail. Qui le nourrit peut s'abriter dans ses tours. | 16116 |
| 38 | Léviathan | Maître des grands fonds, gardien d'un souvenir de Lumera. Il ne s'affronte qu'avec les trois dons. | 49702 |
| 39 | Raie des nuages | Grande monture des Aïrans, entre les Îles Flottantes. Elle porte un veilleur et ses sacoches d'île en île. | 11144 |
| 40 | Colibri-prisme | Butine les fleurs-voiles des Îles Flottantes. Le suivre mène aux bosquets cachés ; il aime le nectar. | 1936 |
| 41 | Panthère ailée | Gardien des ports du ciel. Les Aïrans le prient de veiller sur leurs montures ; apprivoisé, il porte un veilleur. | 14338 |
| 42 | Ballonneau | Flotte autour des îles, porté par sa poche d'air. Les Aïrans l'élèvent comme lanterne volante. | 4582 |
| 43 | Phénix | Niche sur les plus hautes îles. Sa lumière réchauffe et chasse les ombres ; il sème des plumes de clarté. | 9444 |
| 44 | Chauve-souris velours | Douce boule de velours des grottes. Elle mange les moucherons de cristal ; son cri fait tinter les filons cachés. | 3162 |
| 45 | Taupe-géode | Elle creuse les Profondeurs et porte sa géode sur le dos. Apporte-lui des racines : elle montre les veines de cristal. | 5844 |
| 46 | Araignée tisse-lumière | Douce tisseuse des grottes. Ses toiles éclairent les passages ; offre-lui une fleur et elle te laisse un fil de soie. | 5300 |
| 47 | Feu-follet | Petite flamme curieuse qui ne brûle pas. Elle éclaire les grottes et mène parfois vers un souvenir oublié. | 1022 |
| 48 | Tortue-montagne | Une colline qui marche. Elle dort des jours entiers ; grimpe sur son dos pour cueillir cristaux et fleurs rares. | 22678 |

## Boss

Modèles et animations dans `src/Lumera.Core/Bestiary/Boss*.cs`. Antres et combats : voir BESTIAIRE.md (le golem-montagne
est traité à part). Gestes : « Curieux » = menace (rugissement), « Fuite » = attaque.

| Boss | Où il est prévu | Signe particulier |
|---|---|---|
| Golem-montagne | lieu rare | corniches à escalader, gueule qui mène au cœur de cristal |
| Guivre des cavernes | nids sous terre | sans yeux, entend la pioche |
| Harpie d'orage | ciel d'orage | visage pâle, ronde d'éclairs |
| Léviathan des nuages | au-dessus des Îles Flottantes | six voiles, croissant de cornes, cœurs d'orage à viser |
| Hydre des roseaux | marais des Lacs Miroirs | trois têtes différentes, un marais sur le dos |

## Pacifiques et monstres (survie)

**Monstres** (ils t'attaquent ; clic gauche pour frapper) :
- En mer, sur leurs navires (voiles sombres, repères rouges sur la carte) : les écumeurs, qui pillent ton sac, et leur capitaine, qui tire de loin. Un coffre au trésor attend dans leur cabine.
- La nuit, partout en surface : les cauchemars (le rôdeur d'ombre, puis ceux à venir).
- Sous terre : rôdeur et colosse d'ombre, chauve-souris, araignée tisseuse.
- Canyons : scorpion d'ambre, ver des sables.
- La nuit seulement : loup de givre (pics de brume), panthère-liane (jungle).
- Si tu t'approches trop : gorille de pierre moussue, homard-forteresse.
- Dans l'eau : murène-ruban, poisson des abysses.
- Et la plante-mâchoire.

**Pacifiques** : toutes les autres (dont les montures, les dragons, les peuples et le requin, qui chasse les poissons).

Se protéger : une lanterne tient les monstres à distance ; certains se calment si tu tiens ce qu'ils aiment.
Les boss se combattent dans leurs antres (voir BESTIAIRE.md). Le mode créatif n'a ni attaques ni cauchemars.

## Montures (16) et ce qu'il faut leur offrir

Offre la nourriture (clic droit), puis tiens l'équilibre quelques secondes.
- **Au sol** : drake (galette), basilic (ragoût), cerf-cerisier (baie), ours-ruche (galette), loup de givre (ragoût), bélier-roc (galette), panthère-liane (ragoût).
- **En vol** : fée-dragon (baie), lion ailé (poisson), raie des nuages (nectar), aigle-tonnerre (ragoût).
- **Dans l'eau** : orque (nectar), tortue marine (graines), raie manta (poisson grillé), dauphin-comète (poisson), homard-forteresse (poisson grillé).

Tenir la nourriture d'un monstre le calme.

## Cauchemars

Six monstres de la nuit. Modèles et animations dans `src/Lumera.Core/Bestiary/Nightmares.cs`, une voix chacun.
Leur comportement est dans `Monsters.cs`. Geste « Curieux » = attaque.

| Cauchemar | Signe particulier | Attaque |
|---|---|---|
| Songecreux | très maigre, sans visage, les bras traînent au sol | lève les deux bras puis les abat |
| Chuchoteur | voile noir qui flotte, trois petits yeux pâles | s'ouvre en grand et tend des doigts d'ombre |
| Pantin | marionnette de bois cassée, fils vers le vide, gestes saccadés | hissé bras levés, puis lâché |
| Mange-rêves | bête trapue, un coussin déchiré sur le dos | ouvre sa gueule d'ombre, aspire, claque |
| Brame-nuit | grand cerf décharné, bois en ronces, lueur entre les côtes | gratte le sol, baisse les bois et charge |
| Main rampante | main d'ombre qui court sur ses doigts | se ramasse, bondit et agrippe |

## Écumeurs

Les pirates du rêve. Modèles dans `src/Lumera.Core/Bestiary/Pirates.cs`, une voix chacun. Geste « Curieux » = attaque.

| Écumeur | Signe particulier | Attaque |
|---|---|---|
| Écumeur | foulard sur le visage, cape taillée dans une voile violette, lanterne à la ceinture | taille au sabre à lame courbe |
| Capitaine écumeur | plus grand, chapeau à bords relevés, barbe couleur d'écume | tire de loin avec sa pièce à lanterne |

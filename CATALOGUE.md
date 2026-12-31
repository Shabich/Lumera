# Catalogue (version 0.46.0)

## Blocs
| Bloc | Où le trouver | À quoi il sert |
|---|---|---|
| Herbe des clairières | surface des terres et des îles | sol |
| Terre | sous l'herbe | sol ; culture (plus tard) |
| Pierre | sous-sol | construction |
| Ardoise profonde | sous la hauteur 80 environ | construction |
| Sable | plages, fonds marins | construction |
| Eau | mers, sous la hauteur 192 | nager |
| Bois clair | arbres des clairières | construction |
| Feuillage | couronne des arbres | décor |
| Planches | fabriquées avec le bois clair | construction, recettes |
| Herbe-lueur | prairies ; brille la nuit | décor |
| Pierre-plume | dessous des îles flottantes (300 à 450) | construction (pouvoirs à venir) |
| Lanterne de veilleur | établi : 4 planches, 1 ambre | brille ; n'éclaire pas encore autour d'elle |
| Lunargent | filons sous la hauteur 130 | pioche de lunargent |
| Ambre de braise | filons entre 90 et 196 | lanternes |
| Établi | 4 planches | débloque outils et lanternes |
| Cœur du monde | tout au fond | limite incassable |

## Cultures, cuisine, bâtiment
| Élément | Où ou comment | À quoi il sert |
|---|---|---|
| Blé-lune sauvage | prairies | donne des graines |
| Terre labourée / arrosée | houe / arrosoir | porte les cultures |
| Pousse, blé jeune, blé mûr | semés | le blé mûr donne 1 blé et 2 graines |
| Buisson de baies-lanternes | prairies ; replantable | 2 baies |
| Four de pierre | établi : 8 pierres | cuisson |
| Verre de sable | four : 2 sables, 1 bois → 2 | fenêtres |
| Porte | établi : 6 planches | fermer sa base |
| Coffre | établi : 8 planches | ranger 27 piles |
| Dalle | établi : 3 planches → 6 | toits, marches basses |
| Escalier | établi : 4 planches → 4 | toits, monter |
| Table | établi : 3 planches, 2 bâtons | meubler |
| Chaise | établi : 2 planches, 2 bâtons | meubler |
| Lit de veilleur | établi : 3 planches, 3 duvets | point de retour après un évanouissement |

## Résonance (les cristaux qui chantent)
Sans fils : chaque appareil est accordé sur une couleur (turquoise, violet, bleu). Quand une source chante, les appareils de la même couleur répondent jusqu'à 12 blocs. Changer de couleur : clic droit à main nue, ou avec le **diapason** (seul moyen pour le bourgeon et le relais). Tous se fabriquent à l'établi avec du cristal.

| Appareil | Rôle |
|---|---|
| Bourgeon chantant | source : clic droit pour l'ouvrir ou le refermer |
| Mousse-écho | source : chante tant qu'un joueur ou une bête est dessus |
| Fleur-veilleuse | source : chante la nuit |
| Corolle d'écho | s'illumine |
| Clochette d'écho | tinte ; la hauteur où on la pose donne la note (de quoi faire une mélodie) |
| Oreille de cristal | ouvre les portes, trappes, volets et portillons qui la touchent |
| Vasque à souffle | porte le joueur vers le haut (10 blocs) ; C pour redescendre doucement |
| Tisseur de pont | au bord du vide, tend un pont de lumière de 12 blocs |
| Relais d'écho | entend une couleur, chante la suivante ; clic droit : il inverse (chante dans le silence) |

Astuces : un relais inversé fait l'interrupteur « à l'envers » ; trois relais en boucle, dont un inversé, font une horloge.

## Objets
| Objet | Recette | À quoi il sert |
|---|---|---|
| Houe | établi : 2 planches, 2 bâtons | labourer |
| Arrosoir | établi : 3 planches, 1 lunargent | arroser |
| Graines, blé-lune | récolte | semer, cuisiner |
| Baie-lanterne | buissons | manger (+3) |
| Galette de lune | four : 3 blés, 1 bois | manger (+9) |
| Objet | Recette | À quoi il sert |
|---|---|---|
| Bâton | 2 planches → 4 | manche des outils |
| Pioche de bois clair | établi : 3 planches, 2 bâtons | récupérer la pierre et l'ambre |
| Pioche de pierre | établi : 3 pierres, 2 bâtons | plus rapide ; récupérer le lunargent |
| Pioche de lunargent | établi : 3 lunargent, 2 bâtons | la plus rapide |
| Hache de bois clair / de pierre | établi | couper le bois plus vite |

## Sons
| Son | Quand |
|---|---|
| Carillon des rêves | fusion de deux mondes |

## Portes et échelles
Chacun des 10 pays a sa porte (deux blocs de haut, haut vitré) et son échelle (Espace pour monter, C pour descendre).

## Ce qui manque
- Pierre-plume : pas encore de recette. Cristal de mémoire : pas encore dans le jeu.
- Biomes : seules les Clairières sont ébauchées ; elles ne sont pas encore complètes
  (pas de créature ni de son).

## Créatures
| Créature | Où | Comportement | Plus tard |
|---|---|---|---|
| Cerf-lanterne | clairières, en petits groupes | paisible, craintif, dort la nuit | trajets occasionnels |
| Pelotin | clairières, en petits groupes | curieux, suit le blé-lune ; élevage, donne le duvet | — |
| Fée-dragon | clairières, rare | compagnon volant ; aime les baies-lanternes | habitat : îles flottantes |
| Drake des parois | clairières, rare | compagnon de roche, grimpeur et planeur ; aime la galette | habitat : canyons |

## Dons et lieux
| Élément | Où | À quoi il sert |
|---|---|---|
| Autel des veilleurs | terre ferme, un par case de 160×160 | enseigne un des trois dons |
| Flamme de clarté | née du don de Clarté | éclaire la nuit |
| Pousse | autel | mûrir, faire lever |
| Apesanteur | autel | sauter haut, tomber sans mal |
| Clarté | autel | éclairer, révéler les minerais |

## Sons (tous fabriqués par le code, voir `Sounds.cs`)
Carillon des rêves ; bloc cassé et posé ; pas (herbe, pierre, bois, sable) ; plongeon ; repas ; sifflet ;
don ; mauvaise chute ; une voix propre à chaque créature (89, voir `Voices.cs`) ; ambiances jour, nuit, sous terre ; thème de jour et de nuit.

## Biome : Jungle-Cathédrale
| Élément | Où | À quoi il sert |
|---|---|---|
| Mousse de voûte | sol | reconnaître le biome ; se laboure |
| Bois de voûte | troncs colossaux | planches ; cape de veilleur |
| Feuillage de voûte | couronnes | décor, plate-forme en hauteur |
| Liane | sous les couronnes | escalade ; cape |
| Lanterne pendante | au bout des lianes | donne le nectar |
| Nectar de lanterne | lanterne ou balancin | rend 12 de sève |
| Cape de veilleur | établi | planer |
| Balancin | au sol de la jungle | échange une baie contre du nectar |

## Biome : Canyons d'Ambre
| Élément | Où | À quoi il sert |
|---|---|---|
| Grès d'ambre, rose, sombre | parois en strates | bâtir en couleurs |
| Sable d'ambre | plateaux | reconnaître le biome |
| Ronce-braise | plateaux | donne le baume |
| Baume de braise | ronce | rend 8 de vie |
| Arche de grès | par endroits | repère, pont naturel |
| Fouisseur d'ambre | au sol du canyon | échange des graines contre de l'ambre |

## Biome : Profondeurs
| Élément | Où | À quoi il sert |
|---|---|---|
| Cristal de mémoire | cavernes (sol, voûte) ; rôdeurs | pierre de rappel |
| Champignon-phare | sol des cavernes | ragoût |
| Lave | fonds des cavernes | danger |
| Pierre de rappel | établi | retour à la maison |
| Ragoût des profondeurs | four | faim et vie |
| Rôdeur d'ombre | dans le noir, sous terre | première menace ; la lumière le repousse |
| Colosse d'ombre | rare, dans les grandes salles sombres | un rôdeur géant ; plus dur, plus de cristaux |

## Fonds marins
| Élément | Où | Détail |
|---|---|---|
| Grande algue | forêts sous-marines | ondule, plusieurs cases de haut |
| Herbe marine | fonds de sable | prairies |
| Coraux rose, bleu, de braise | récifs | décor, certains luisent |
| Roche de récif | récifs | mamelons colorés ; pierre à bâtir (pioche) |
| Étoile de mer, coquillage nacré | sur le sable | à ramasser ; la perle luit |

## Petits habitants de la mer
| Créature | Où | Comportement |
|---|---|---|
| Étincelle des récifs | mers de 4 blocs et plus | nage en banc tournoyant, s'écarte d'un plongeur |
| Hippocampe de verre | au fond, près des bancs | se balance sur place |

## Village orune (géants)
Quatre halles de pierre aux portes immenses et quatre potagers, dans les hautes vallées.
| Habitant | Échanges |
|---|---|
| Cantinière | blé → ragoût ; graines → baies |
| Jardinier | blé → graines |
| Ancien | 48 pierres → 4 pierres à glyphe |
| Maçon | pierre → pierre sculptée ; ardoise → pierre moussue |

## Village aïran (peuple du ciel)
Sur certaines grandes îles : terrasse, quatre tours à voiles, port des montures.
| Habitant | Échanges |
|---|---|
| Cartographe | baies et blé → pierres de rappel |
| Éleveur de montures | blé → nectar ; poisson → ragoût |
| Voilière | lianes → duvet |
| Bâtisseur | pierre-plume → cristal d'azur |

## Ciel et îles seulement
| Quoi | Rôle |
|---|---|
| Herbe-nuage | décor des sommets |
| Fleur d'azur | fleur bleue qui luit |
| Cristal d'azur | pend sous les îles ; se récolte, sert de lampe |
| Plumet des nuages | petit oiseau qui vole en troupe |

## Sous terre
| Quoi | Où |
|---|---|
| Strates de calcaire | deux bandes ondulées sous la surface |
| Basalte | au-dessus de l'ardoise, près des grandes profondeurs |
| Grotte aux cristaux | grandes cavernes |
| Grotte aux champignons géants et mousse-lueur | grandes cavernes |
| Grotte aux racines anciennes | grandes cavernes |
| Grotte aux fossiles (cages thoraciques) | grandes cavernes |

## Catalogue de construction (950 blocs)
92 modèles, chacun dans 10 familles : Prés, Jungle, Canyon, Brume, Lacs, Profondeurs, Mer, Ciel, Vallées, Veilleurs.
Chaque famille a sa roche, son bois, son étoffe, ses couleurs et son emblème.

| Rubrique | Modèles |
|---|---|
| Blocs pleins (24) | pierre brute, pavés, briques, petites briques, grandes dalles, polie, ciselée, gravée, mosaïque, moussue, fissurée, carrelage, frise, tuiles, planches, lambris, parquet, rondin, colombage (2), étoffe (2), verre, vitrail |
| Dalles et escaliers (11) | 6 dalles (en bas ou en haut), 5 escaliers (tournés, renversables) |
| Qui se relient (8) | 3 murets, clôture, balustrade, vitre, vitre en vitrail, treillis |
| Pierre ouvragée (16) | pilier, colonne cannelée, colonnette, socle, chapiteau, corniche, arches, créneau, panneau sculpté, borne, vasque, urne, stèle, marche basse, dallage |
| Menuiserie (14) | poutre, poteau, trappe, volets, portillon, table, chaise, banc, tabouret, tonneau, caisse, bibliothèque, fenêtre, jardinière |
| Étoffes (4) | tapis, coussin, bannière, auvent |
| Lumières (5) | lampadaire, lanterne suspendue, brasero, bougies, applique |
| Nature (10) | rocher, galets, grand champignon, cristaux, stalagmite, touffe, haute fleur, parterre, buisson, liane |

Pour les fabriquer : à l'établi, onglet « Construction » du livre de recettes.
Les lampes s'éteignent et se rallument (clic droit, main vide).

## Lieux rares
| Lieu | Ce qu'on y trouve |
|---|---|
| Arbre-monde (un seul) | ramure immense, veines de lumière, salle du cœur |
| Cimetière de baleines célestes | trois squelettes géants, cristaux |
| Cénote des lucioles (nouveaux mondes) | gouffre aux parois vertes, cascades, eau qui brille, arbre ancien sur son îlot |
| Grande arche (nouveaux mondes) | arche de roche colossale, chute d'eau depuis la clé de voûte, bassin |
| Cercle chantant des veilleurs (nouveaux mondes) | neuf pierres dressées, bourgeons à toucher, clochettes et corolles qui répondent |

## Ruines
| Ruine | Où |
|---|---|
| Temple à gradins, autel au cristal | jungle |
| Tête de géant à moitié enterrée, main tendue | clairières |
| Cité engloutie : colonnes et dôme brisé | fonds marins profonds |
| Observatoire et sa sphère armillaire | certaines grandes îles flottantes |

Trois blocs s'y récoltent : pierre sculptée, pierre moussue, pierre à glyphe.

## Relief et décor des nouveaux mondes (relief 5)
| Où | Ce qu'on y trouve |
|---|---|
| Toutes les parois | roche en strates, coulées de mousse, lianes, corniches fleuries, éboulis, chutes d'eau |
| Prés | chaos de rochers, mares à roseaux |
| Canyons | parois en gradins, buttes, ponts de roche, palmiers au bord de l'eau, grands cierges fleuris |
| Lacs | arbres les pieds dans l'eau, bambou-lune, lotus géants, arches moussues |
| Mers | aiguilles couvertes de verdure, îlots de sable à palmiers |
| Grandes îles volantes | étang à source suspendue, aiguilles de cristal, fleurs géantes ou verger de lanternes ; géodes, gousses lumineuses |

## Pics de Brume
| Élément | Détail |
|---|---|
| Herbe et roche de brume | sol pâle et aiguilles bleutées |
| Pin penché | tronc coudé, couronne plate d'aiguilles |
| Cascade | nappe d'eau le long d'une aiguille, bassin au pied |
| Cabri de brume | contre une baie, déterre du lunargent |

## Bêtes paisibles
| Créature | Où | Ce qu'elle donne |
|---|---|---|
| Méduse de vent | flotte dans les airs | son contact rend léger un moment |
| Tortue-jardin | prairies | 2 baies sur sa carapace, de temps en temps |
| Golem de mousse | sous-bois moussus | 3 graines, de temps en temps |
| Baleine céleste | très haut dans le ciel | elle chante |

## Apparences
Dix Veilleurs (5 hommes, 5 femmes, au choix dans les Options), cinq Kitsa, trois familles de Nélis.

## Créature légendaire
| Créature | Comportement | Récompense |
|---|---|---|
| Dragon carmin | boss géant : tourne au-dessus des Pics de Brume, se pose sur un sommet | ragoût → écaille carmine → talisman de braise |

## Lacs Miroirs
| Élément | Détail |
|---|---|
| Vase | fond sombre |
| Nénuphar-lampe | flotte et luit la nuit |
| Roseau | 4 font un filet |
| Carpe-lune | en bancs ; pêchée au filet, grillée au four (+8 de faim) |

## Village kitsa (jungle)
| Élément | À quoi il sert |
|---|---|
| Cuisinière | ragoût contre blé-lune ; nectar contre baies |
| Tisserande | lianes contre duvet ; duvet contre nectar |
| Bâtisseur | lanterne contre bois de voûte |
| Conteuse | 2 pierres de rappel contre 3 lanternes perdues |
| Lanterne perdue | cinq par village, au sol alentour |

## Montures des eaux et des canyons
| Créature | Comportement | Lien |
|---|---|---|
| Orque des lagons | nage au large, vient voir qui tient du nectar | nectar ; air partagé |
| Basilic | vit sur le sable d'ambre | ragoût ; pétrifie les rôdeurs (2 cristaux) |

## Lieux enfouis (0.25.0)
Signalés en surface par un petit édicule ; on descend par la liane du puits.
- **Mine abandonnée** : galeries boisées, filons de lunargent et d'ambre de braise, deux coffres.
- **Bibliothèque des veilleurs** : grande salle à deux étages de rayonnages, table et lustres.
- **Sanctuaire de cristal** : dôme, lac immobile et baldaquin de marbre.
- **Nid de guivre** : œufs luisants, couronne de racines et d'os.

## Nids de dragons (0.26.0)
Au sommet de certaines grandes îles flottantes : couronne de troncs, quatre œufs colorés, un coffre.
Nouveau bloc « Œuf de dragon » dans les dix familles (930 blocs de construction en tout).

## Trajets
La main vide : le grand cerf-lanterne emmène 45 secondes, la baleine céleste 90. X pour descendre.

## Objets de déplacement
- **Grappin de lianes** : clic droit sur un bloc au loin (6 lianes, 1 lunargent, 2 bâtons, à l'établi).
- **Bottes en pierre-plume** : dans le sac, saut plus haut et chutes sans mal (4 pierres-plumes, 2 duvets, à l'établi).

## Plante dangereuse
**Plante-mâchoire** (jungle) : elle mord quand on passe tout près. Casse-la, ou passe au large.

## Flûte à dragon
Clic droit : une fée-dragon sauvage vient à toi ; offre-lui des baies. (3 roseaux, 1 lunargent, à l'établi.)

## Créer un monde

Menu « Mes mondes » → « Nouveau monde » : un nom, une graine (facultative), puis :

- **Mode** : survie (on récolte, on a faim, on ne vole pas) ou créatif (vol par double Espace ou F, ni faim ni
  dégâts, casse instantanée, tous les objets dans le sac avec E).
- **Paysage** : relief plat, normal ou accidenté ; forêts d'aucune à denses ; villages et ruines, îles volantes,
  grottes, activables ou non.
- **Créatures** : quantité, et au choix les animaux des prés, les créatures fantastiques, les dragons et montures,
  la vie marine, les ombres des profondeurs.

Les réglages sont gardés avec le monde et envoyés aux amis. Ils ne se changent pas après la création.
Les mondes créés avant restent comme ils étaient (vol permis).

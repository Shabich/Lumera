# Bestiaire : ce que fait chaque créature

Fait le 30/12, espèce par espèce. Les boss sont mis de côté.

## Ce qui a été vérifié, et comment

- **Tests automatiques, pour les 89 espèces** (`tests/Lumera.Tests/SpeciesTests.cs`) : elle se déplace sans
  s'enfoncer ni rester en l'air, même frappée ; elle peut être vaincue et laisse un butin de sa table ; son cadeau et
  son apprivoisement marchent ; ses tirs partent de sa tête ; son attaque se voit.
- **Apparition** : un monde a été simulé de jour et de nuit dans chaque pays, les grottes, les îles et près des
  navires. Toutes les espèces attendues sont apparues. La fréquence exacte n'a pas été jugée.
- **Images** (seulement quelques espèces) : tirs, poses de mort, géants.
- **Pas vérifié** : en jouant à la souris, à deux machines, les sons à l'oreille, les animations en continu.

## Ce qui reste imparfait

- Les grosses bêtes se déplacent comme si elles étaient fines : leurs flancs peuvent entrer dans un mur ou un talus.
- Le dragon carmin se pose à la hauteur du relief d'origine : il peut traverser un arbre ou une construction.
- Un tireur caché derrière un mur continue de tirer dedans au lieu de chercher un autre angle.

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
| Dragon carmin | au-dessus des pics de brume (très rare) |  | Riposte : tir (portée 14), 4/s, venin | 30 | Écaille carmine, Écaille, Viande crue, Croc | Tir parti de la gueule, évitable ; s'affaisse en mourant. Reste : se pose à la hauteur du relief d'origine (pas sur les constructions) |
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
| Léviathan | pas encore dans le monde (boss) |  | pas de combat (à venir) | 35 | Viande crue, Écaille, Croc, Lunargent | Rien à signaler |
| Raie des nuages | ciel, vole | monture (Nectar de lanterne) | Riposte : contact, 1,5/s, repousse | 8 | Viande crue, Cuir, Duvet de lune | S'affaisse au lieu de se coucher ; apprivoisement corrigé en partie rejointe (la bête sauvage restait) |
| Colibri-prisme | ciel (jusqu'à 3), vole | Nectar de lanterne → Graines de blé-lune | Fuit | 1 | Plume, Cristal de mémoire | Rien à signaler |
| Panthère ailée | ciel, vole | monture (Carpe-lune) | Riposte : bond, 4/s, repousse | 10 | Viande crue, Cuir, Plume, Croc | apprivoisement corrigé en partie rejointe (la bête sauvage restait) |
| Ballonneau | ciel (jusqu'à 3), vole |  | Fuit | 2 | Duvet de lune | Rien à signaler |
| Phénix | ciel (rare), vole | main vide → Ambre de braise | Riposte : tir (portée 10), 2/s, venin | 16 | Plume, Ambre de braise | Tir évitable, arrêté par les murs, visible par les amis |
| Chauve-souris velours | grottes (jusqu'à 4), vole |  | Monstre : pique et repart, 1,5/s | 2 | Duvet de lune, Croc | Rien à signaler |
| Taupe-géode | grottes, marche | Racines pendantes → Cristal de mémoire | Fuit | 3 | Viande crue, Cuir, Cristal de mémoire | Rien à signaler |
| Araignée tisse-lumière | grottes, marche | Fleur-étoile → Duvet de lune | Monstre : tir (portée 7), 0,7/s, ralentit | 4 | Duvet de lune, Croc | Tir évitable, arrêté par les murs, visible par les amis |
| Feu-follet | grottes (jusqu'à 2), vole |  | Riposte : pique et repart, 0,5/s, affame | 2 | Cristal de mémoire, Ambre de braise | Rien à signaler |
| Tortue-montagne | prés (rare), marche | main vide → Cristal de mémoire | Fuit | 24 | Viande crue, Écaille, Cristal de mémoire | S'affaisse au lieu de se coucher ; ne flotte plus. Reste : peut mordre sur les reliefs (très large) |
| Golem-montagne | pas encore dans le monde (boss) |  | pas de combat (à venir) | 40 | Cristal de mémoire, Lunargent, Pierre | Rien à signaler |
| Guivre des cavernes | pas encore dans le monde (boss) |  | pas de combat (à venir) | 40 | Cristal de mémoire, Lunargent, Écaille, Croc | Rien à signaler |
| Harpie d'orage | pas encore dans le monde (boss) |  | pas de combat (à venir) | 40 | Cristal de mémoire, Lunargent, Plume | Rien à signaler |
| Léviathan des nuages | pas encore dans le monde (boss) |  | pas de combat (à venir) | 40 | Cristal de mémoire, Lunargent, Cuir, Viande crue | Rien à signaler |
| Hydre des roseaux | pas encore dans le monde (boss) |  | pas de combat (à venir) | 40 | Cristal de mémoire, Lunargent, Écaille, Viande crue | Rien à signaler |
| Songecreux | la nuit, en surface, loin des lampes |  | Monstre : contact, 3,5/s, ralentit | 14 | Cristal de mémoire | Rien à signaler |
| Chuchoteur | la nuit, en surface, loin des lampes |  | Monstre : tir (portée 9), 0,8/s, affame | 3 | Cristal de mémoire | Tir évitable, arrêté par les murs, visible par les amis |
| Pantin | la nuit, en surface, loin des lampes |  | Monstre : saccades, 2,5/s | 5 | Bâton | Rien à signaler |
| Mange-rêves | la nuit, en surface, loin des lampes |  | Monstre : contact, 2,5/s, aspire, cuirassé | 9 | Duvet de lune | Rien à signaler |
| Brame-nuit | la nuit, en surface, loin des lampes |  | Monstre : charge, 5/s, repousse | 9 | Lunargent, Cuir, Croc | Rien à signaler |
| Main rampante | la nuit, en surface, loin des lampes |  | Monstre : contact, 1/s, ralentit | 2 | Cristal de mémoire | Rien à signaler |
| Écumeur | navires pirates |  | Monstre : contact, 2,5/s, vole le sac | 5 | Cristal de mémoire, Galette de lune, Cuir | Ne blesse plus à travers une cloison ; corps emporté avec le navire |
| Capitaine écumeur | navires pirates |  | Monstre : tir (portée 14), 2/s | 12 | Cristal de mémoire, Lunargent, Pierre de rappel | Tir évitable et arrêté par les cloisons ; corps emporté avec le navire |

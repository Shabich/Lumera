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

## 2026-12-28, suite (0.2.0)
- L'utilisateur : ne jamais attendre « continue ».
- Étape 5 : identifiant de monde, copie chez l'invité, fusion dans les deux sens, copies de
  secours, replacement du joueur, lucioles et carillon.
- Testé : 32 tests ; deux copies divergées puis réunies dans le vrai jeu, identiques ensuite.
- Non testé : écoute du carillon, deux ordinateurs différents, très gros mondes.
- Suite : étape 6 (récolte, inventaire, établi, construction, culture).

## 2026-12-28, suite (0.3.0)
- Étape 6, première moitié : récolte, sac, outils, établi, recettes, filons d'ambre et de lunargent,
  carnet anti-duplication.
- Testé : 39 tests ; creusement automatique dans le vrai jeu ; capture du sac.
- Non testé : clics réels sur le sac et les recettes, pose d'objets à la souris.
- Suite : culture, faim, coffres, portes, meubles, four (fin de l'étape 6).

## 2026-12-28, suite (0.4.0)
- Culture, faim et vie, four, galette, vitres, portes.
- Testé : 43 tests ; jardin et maison construits par le jeu puis capturés.
- Non testé : les clics réels (labourer, semer, ouvrir), la pousse sur la durée dans le jeu,
  la chute et la noyade dans le jeu.
- Suite : coffres (avec le carnet anti-duplication), escaliers, meubles ; puis étape 7 (liste d'amis
  du jeu, identité par paire de clés, qui ne demandent pas encore les clés Epic).

## 2026-12-28, suite (0.5.0)
- Coffres, dalles, escaliers, table, chaise, lit. Format de sauvegarde 2.
- Testé : 47 tests ; maison meublée et écran du coffre capturés.
- Non testé : clics réels, coffre à deux joueurs dans le vrai jeu (testé seulement par les tests).
- Problème « décor incomplet » : une cause possible corrigée (colonne jamais retentée), non prouvée.
- Suite : étape 7 sans les clés Epic (identité par paire de clés, liste d'amis, codes amis,
  export protégé), puis étape 8 (lumière des lanternes, biomes, carte).

## 2026-12-28, suite (0.6.0)
- Identité par paire de clés, bande d'un monde, rejoindre sans code, retrait, export protégé.
- Testé : tests automatiques ; deux fenêtres du jeu (chacune enregistre les deux membres) ;
  export puis import dans le jeu exporté.
- Non testé : boutons et choix de fichier à la main ; « Rejoindre » entre deux ordinateurs.
- Manque pour l'étape 7 : Epic (clés à créer, voir A_FAIRE.md), codes amis, présence en ligne
  sans partie ouverte, choix automatique de l'hôte.

## 2026-12-28, suite (0.7.0)
- Lumière des lanternes et du four, minicarte, grande carte, options graphiques.
- Testé : 58 tests ; captures de nuit, de la carte et des options.
- Non testé : touche M, molette et boutons des options à la main ; différence de vitesse entre
  les qualités sur un PC modeste.
- Suite : reste de l'étape 8 (biomes et reliefs, pluie, obscurité des grottes).

## 2026-12-28, suite (0.8.0)
- Cerf-lanterne et pelotin, animations (repos, marche, fuite, sommeil, curiosité), veilleur animé.
- Testé : 63 tests (fuite, attirance, eau et vide) ; captures de repos, fuite et sommeil ; animaux
  observés dans une clairière ; galerie vérifiée dans le navigateur.
- Non testé : comportement face à un vrai joueur au clavier ; animaux vus depuis un invité dans le
  vrai jeu (seulement par les tests réseau).
- Suite : élevage (enregistrement et fusion des animaux), puis biomes complets.

## 2026-12-28, suite (0.9.0)
- Élevage des pelotins : apprivoiser, naissance, duvet, enregistrement et partage entre joueurs.
- Testé : 66 tests ; scène jouée dans le jeu (deux pelotins nourris, un petit enregistré).
- Non testé : clic droit à la main sur un animal ; élevage à deux dans le vrai jeu.
- Limite connue : deux copies séparées peuvent chacune récolter le duvet du même animal.
- Suite : étape 9 (montures, lien, sifflet), puis biomes complets.

## 2026-12-28, suite (0.10.0)
- Fée-dragon et drake : épreuve, monte, sifflet, profil 3D, libération, visibles par les amis.
- Testé : tests automatiques (grimpe, plané, vol, épreuve, sifflet, réseau) ; captures en selle,
  compagnon sifflé, épreuve, profil.
- Non testé : la prise en main au clavier (sensations de vol, difficulté de l'épreuve) ; deux joueurs
  en selle dans le vrai jeu.
- Trouvé : le « décor incomplet » vu une fois était très probablement une capture d'une image ancienne
  (fenêtre cachée), pas un défaut du jeu. L'outil de capture force maintenant le dessin.
- Manque pour l'étape 9 : basilic, orque, dons (magie), créatures hostiles et légendaires.

## 2026-12-28, suite (0.11.0)
- Autels, sève, dons de Pousse, Apesanteur et Clarté.
- Testé : 78 tests ; captures d'un autel et de la flamme avec les minerais révélés.
- Non testé : R, T et le clic sur un autel à la main ; magie chez un invité dans le vrai jeu.
- Suite : créatures hostiles et légendaires, basilic et orque, puis biomes et villages.

## 2026-12-28, suite (0.12.0)
- Mise à jour automatique signée ; clé créée dans ~/.lumera (voir A_FAIRE.md).
- Testé sur Mac : mise à jour complète de l'application exportée depuis une fausse page locale,
  avec la vraie clé ; script de remplacement dans les tests (aussi Linux par la vérification GitHub).
- Non testé : installation sous Windows et Linux réels ; première vraie mise à jour depuis GitHub
  (ce sera de la 0.12.0 à la suivante).

## 2026-12-28, suite (0.13.0)
- Sons et musique synthétisés, réglages de volume, sons dans la galerie.
- Testé : chaque son est audible, sans saturation ni claquement aux bords (test) ; le jeu tourne sans erreur.
- Non testé : PERSONNE n'a encore écouté ces sons (je ne peux pas). À juger dans la galerie.

## 2026-12-28, suite (0.14.0)
- Premier biome complet : Jungle-Cathédrale (relief, plantes, ressource, créature, ambiance), lianes
  escaladables, cape de veilleur.
- Testé : 86 tests ; captures jour, nuit et animations du balancin ; environ 90 à 120 images par
  seconde dans la jungle sur ce Mac.
- Non testé : escalade et planeur à la main ; ambiance sonore jamais écoutée.

## 2026-12-28, suite (0.15.0)
- Biome Canyons d'Ambre (gorges, strates, arches, ronce-braise, baume, fouisseur, ambiance).
- Défauts trouvés sur captures et corrigés avant publication : blocs inversés dans la liste (test ajouté),
  joueur enterré dans un monde existant, canyon sur le point de départ.
- Testé : 92 tests ; captures des plateaux, d'une arche, d'une gorge de jour et de nuit, des animaux.
- Non testé : sons jamais écoutés ; parcours à pied d'un canyon à la main.

## 2026-12-28, suite (0.16.0)
- Grottes sombres ; biome des Profondeurs (cavernes, cristaux, champignons, lave) ; pierre de rappel,
  ragoût ; rôdeur d'ombre.
- Testé : 96 tests ; captures d'une caverne, d'un lac de lave et des animaux.
- Non testé : combat contre le rôdeur à la main, difficulté ; rôdeurs en partie à deux.

## 2026-12-28, suite (0.17.0)
- Premier village : les Kitsas (nids assemblés par pièces, passerelles, habitants, échanges, demande d'aide,
  repère sur la carte).
- Testé : 98 tests, dont les passerelles praticables à pied ; captures jour, nuit, écran d'échange.
- Non testé : visite à pied à la main ; échanges chez un invité.
- Note : le chargement d'un monde est passé d'environ 6,8 à 8 s sur ce Mac depuis les nouveaux biomes ;
  à optimiser.

## 2026-12-28, suite (0.18.0)
- Deux montures : orque des mers et basilic (épreuve du lien, sifflet, pouvoirs).
- Testé : 100 tests (nage en 3 dimensions, air partagé, pétrification) ; captures des 12 créatures
  éveillées et endormies, des deux montures.
- Non testé : épreuve et conduite à la main ; pétrification chez un invité.
- Vu en capture : sous l'eau, le lointain n'est pas teinté (on voit le ciel). À corriger ensuite.

## 2026-12-28, suite (0.19.0)
- Pluie (gouttes arrêtées par les toits, ciel gris, son), même temps pour tous ; vue sous l'eau bleutée.
- Testé : 101 tests ; captures sous la pluie, sous une plateforme, sous l'eau (118 images/s sous la pluie).
- Non testé : son de la pluie jamais écouté ; pluie chez un invité.

## 2026-12-28, suite (0.20.0)
- Pics de Brume : aiguilles, cascades, pins penchés, cabri, brume, son.
- Dragons refaits d'après une affiche fournie ; dragon carmin, écaille et talisman. Modèles à pièces
  inclinées, fondus en une forme par membre, avec faces ombrées.
- Testé : 105 tests (biome, dragon qui se pose, cabri) ; captures des dragons de près et en vol, des pics.
- Non testé : monter les nouveaux modèles à la main ; rencontre du dragon en jeu ; sons jamais écoutés.

## 2026-12-28, suite (0.21.0)
- Lacs Miroirs : eau peu profonde, îlots, vase, nénuphars-lampes, roseaux, carpes, filet, reflet du ciel.
- Corrigé : une goutte de pluie contre la caméra barrait l'écran.
- Testé : 106 tests ; captures des lacs de jour, de nuit, sous la pluie.
- Non testé : pêche à la main ; son des grenouilles jamais écouté.
- Galerie allégée (demande) : seule la carte sous la souris tourne et s'anime ; le hors-écran n'est plus
  dessiné.
- Village nélis (maisons sur pilotis, échanges) : écrit et testé (107 tests), pas encore publié.

## 2026-12-28, suite : nouveau style des créatures
- Les 15 créatures refaites en volumes à textures en pixels ; fée-dragon validée, les autres à valider.
- Cou, queue et pattes articulés ; nouvelle marche ; dragons et bêtes à sabots se couchent pattes pliées.
- Testé : 116 tests (dont les pieds au sol pendant la marche) ; aperçus de chaque créature éveillée et
  endormie ; les 15 ensemble en jeu (environ 180 images/s).
- Non testé : mouvements regardés en continu dans le jeu ; monter les dragons ; partie à plusieurs.
- Puis les 27 icônes d'objets et les textures restantes (meubles, cultures, plantes, eau, lave, cristal…)
  redessinées. Testé : 117 tests (aucune texture vide) ; sac vu en jeu.
- Non publié en version : à faire après ton regard (avec le village nélis).

## 2026-12-28, suite (0.22.0)
- Publication du nouveau style (créatures, icônes, textures), du village nélis et de l'adieu au compagnon.
- Testé : 121 tests ; captures du village nélis (habitants présents) et de l'adieu.
- Non testé : adieu de l'orque et du drake vus en jeu ; échanges avec un Néli à la main ; versions Windows
  et Linux ; partie entre deux ordinateurs.

## 2026-12-28, suite (0.22.0, avant publication)
- Plus de détail : flore, grandes îles flottantes rocheuses, ciel avec planète, troncs corrigés,
  double Espace pour voler ou retomber.
- Quatre bêtes paisibles (méduse, tortue-jardin, golem de mousse, baleine céleste).
- Commentaires de la galerie traités : yeux refaits, drake de roche, orque-raie, basilic sans collerette,
  queue de carpe, 10 Veilleurs, 5 Kitsa, 3 Nélis, colosse d'ombre. Réponses sous chaque note ; « Voir
  l'ancienne version » pour comparer (créatures légendaires : plus tard).
- Testé : 123 tests ; aperçus de toutes les variantes ; en jeu, drake monté et menu Options.
- Non testé : mouvements regardés en continu ; contact réel avec les nouvelles bêtes à la souris ;
  choix d'apparence à deux ordinateurs ; Windows et Linux.

## 2026-12-28, suite (après 0.22.0)
- Vie des océans : sable au fond, herbe marine, forêts d'algues, récifs de coraux, étoiles, coquillages.
  Ces cases comptent comme de l'eau (nage, nage de l'orque, pas de trou d'air quand on arrache).
- Surface de l'eau : le motif répétitif en grille est cassé.
- Testé : 126 tests (dont plantes marines sous la surface) ; captures d'une forêt d'algues, d'un récif et de
  la surface. Non testé : nager à la main parmi les algues ; ondulation regardée en continu.

## 2026-12-28, ruines et yeux des Veilleurs
- L'utilisateur n'aime pas les grands yeux « chibi » des Veilleurs : une seule ligne de pixels, sans joues.
  Retenir : pour les personnages, des traits adultes et sobres.
- Quatre ruines : temple, tête de géant, cité engloutie, observatoire ; trois blocs de pierre ancienne.
- Testé : 127 tests ; captures des quatre ruines. Non testé : les explorer à la main.

## 2026-12-28, poissons de mer
- Deux créatures : étincelle des récifs (en banc) et hippocampe de verre.
- Testé : 128 tests (un banc apparaît en mer et reste dans l'eau) ; capture d'un banc dans les algues.
  Non testé : les voir nager en continu ; fuite devant un plongeur jouée à la main.

## 2026-12-28, sous-sol
- Calcaire en strates, basalte en profondeur ; quatre sortes de grottes ; six blocs.
- Le terrain généré change sous terre : empreinte de référence réenregistrée. À dire dans les notes de la
  prochaine version (les zones pas encore modifiées par le joueur se régénèrent avec le nouveau sous-sol).
- Testé : 129 tests ; captures des grottes. Non testé : les explorer à la main, images par seconde en
  marchant sous terre.

## 2026-12-28, version 0.23.0
- Publiée après tests, export et réouverture d'un ancien monde avec l'application macOS.

## 2026-12-29, le ciel des îles
- Herbe-nuage, fleur d'azur, cristal d'azur (lampe), plumet des nuages. Empreinte du monde réenregistrée.
- Testé : 130 tests ; captures du sommet (volée, fleurs) et du dessous de nuit (cristaux). Non testé : récolte à la main.
- L'utilisateur veut une boucle qui enchaîne les étapes : /loop sans intervalle (l'ancien réveil de 30 minutes est supprimé).

## 2026-12-29, orque et géants
- Commentaire traité : ailes de l'orque en volume plein. Le drake est validé par l'utilisateur.
- Troisième peuple : les Orunes (deux métiers d'apparence), village de halles dans les hautes vallées.
- Contrôle automatique toutes les 15 minutes (CronCreate), testé à 3 minutes avec succès.
- Testé : 131 tests ; captures des géants et du village. Non testé : échanger avec un géant à la main.

## 2026-12-29, le peuple du ciel
- Les Aïrans (cartographe, éleveur) et leur village sur les grandes îles.
- L'utilisateur veut une vraie autonomie : ne pas terminer le tour après une étape, enchaîner.
- Testé : 132 tests ; captures des habitants et du village. Non testé : échanger à la main.

## 2026-12-29, lieux rares, puis priorité aux assets
- Arbre-monde, cimetières de baleines, golems-montagnes.
- Demande de l'utilisateur : autonomie ; rendre le tout jouable ; au moins 500 assets avec des blocs par biome,
  très détaillés, aux formes variées (pas seulement des cubes), avant de dessiner d'autres décors et bâtiments.
  Le jeu en équipe : à partir du 2026-12-30, avec lui.

## 2026-12-29, catalogue de construction
- 92 modèles × 10 familles de biomes = 920 blocs, avec 370 textures dessinées par le code (`src/Lumera.Core/Kit/`).
- Formes en volumes, clôtures et murets qui se raccordent, escaliers renversables, dalles hautes, icônes en volume.
- Règle : dans `Kit.Pieces()`, on ajoute seulement à la fin (les numéros sont dans les sauvegardes).
- Ensuite : reconstruire les villages, les ruines et les lieux rares avec ces blocs, en architecte (demande de l'utilisateur).

## 2026-12-29, architecture : le village de jungle refait
- Outil d'architecte (`src/Lumera.Core/Architecture/`) : un bâtiment dessiné une fois, posé dans toute direction.
- Pavillons : consoles, galerie et garde-corps, colombages, fenêtres à volets, porte en arche, toit à arêtiers, intérieur selon le métier.
- Arbre central : racines, place en mosaïque, bancs, lampadaires, ramure à lanternes.
- Vérifié en captures (jour, soir, intérieur). Non testé : parcours à la main, effet sur un village déjà modifié dans une ancienne sauvegarde.
- Village néli refait (maisons à pignons, kiosque, pontons) et village orune (halles monumentales, fontaine,
  jardins clos). Vérifiés en captures.
- Village aïran refait : terrasse à rose des vents, tours à dômes, voiles, port et barque du ciel.
- Ruines refaites avec la pierre des veilleurs : temple à degrés, cité engloutie, observatoire ; statue rhabillée. Vérifiées en captures.
- Lieux rares enrichis : escalier en spirale et belvédère de l'arbre-monde, sanctuaire du cœur, sanctuaire sur
  le dos du golem, mémorial des baleines. Vérifiés en captures. Non parcouru à pied à la main.

## Version 0.24.0 (2026-12-29)
Catalogue de construction et architecture refaite, publiés ensemble.
- Nature : rochers, galets, champignons, cristaux, touffes et fleurs du catalogue semés selon le biome (0.25.0).
- Lieux enfouis (`Architecture/Underground.cs`) : mine boisée, bibliothèque des veilleurs, sanctuaire de cristal, nid de guivre ; édicule en surface, puits à lianes, coffres garnis. Vérifiés en captures ; la descente à pied n'est pas essayée à la main.
- Rattrapage en chute : la compagne fée-dragon nous reprend sur son dos, une sauvage proche amortit ; une chute voulue (double Espace) n'est pas rattrapée. Testé automatiquement, pas à la main.
- Force du lien (1 à 5) : grandit avec le temps passé sur le dos du compagnon, rend la monture un peu plus rapide ; le profil montre le lien, la date et la durée. Testé automatiquement ; l'écran de profil avec compagnon n'est pas vérifié à l'image.

## Version 0.25.0 (2026-12-29)
Nature semée par biome, lieux enfouis, rattrapage en chute, force du lien.
- Nids de dragons sur les grandes îles sauvages (couronne de troncs, œufs, coffre) ; nouveau bloc « Œuf de dragon » dans les 10 familles (930 blocs). Vérifié en capture.
- Trajets sans lien : clic droit la main vide sur un grand cerf, ou tout près d'une baleine céleste ; X pour descendre (chute douce). Vu en captures, pas joué à la main ; pas essayé à deux.
- Grappin de lianes (32 blocs de portée ; sauter ou C pour lâcher) et bottes en pierre-plume (saut plus haut, chutes sans mal). Tests automatiques ; pas essayés à la main.

## Version 0.26.0 (2026-12-29)
Nids de dragons, balades sur cerf et baleine, grappin, bottes.
- 0.26.0 : hôte et invité essayés sur un seul Mac (l'invité rejoint et voit l'hôte). Les mondes d'essai à deux sont rangés à part pour ne pas encombrer le menu. Balades et coffres à deux : pas essayés.
- À deux : test automatique du trésor d'une mine pris par un invité ; portée des gestes d'un invité élargie (baleine). (0.28.1)
- Plante-mâchoire en jungle : mord de près (pas en monture), se casse facilement. Test automatique ; pas essayée à la main.

## Version 0.27.0 (2026-12-29)
Plante-mâchoire ; portée des gestes d'un invité élargie.
- Flûte à dragon (3 roseaux, 1 lunargent) : la fée-dragon sauvage des environs vient, ou il en arrive une ; chez un ami, c'est l'hôte qui l'appelle. Test automatique ; pas essayée à la main.

## Version 0.28.0 (2026-12-29)
Flûte à dragon.
- Correction : s'évanouir ou utiliser la pierre de rappel pendant une balade ou un grappin ramenait aussitôt en arrière. (0.28.1)

## Version 0.28.1 (2026-12-29)
Correction : pierre de rappel et évanouissement pendant une balade ou un grappin.
- 0.28.1 : hôte et invité réessayés sur un seul Mac, l'invité rejoint et voit l'hôte.
- Carte : les lieux enfouis (violet) et les nids de dragons (rose) apparaissent une fois leur terrain vu. Test automatique ; pas vérifié à l'image. Pas encore dans une release.
- Blocs vivants : le coffre s'ouvre (couvercle qui bascule, intérieur), la porte pivote. Vu en capture ; pas joué à la main. L'ouverture du coffre par un ami n'est pas montrée.
- Trappes, volets et portillons s'ouvrent au clic droit (10 familles), avec animation. Vérifié par des tests ; pas encore vu en image (l'utilisateur jouait).
- Nuages en volume : bancs qui tournent autour des îles volantes (coupés en qualité basse). Vus en capture de jour ; fluidité à juger sur la machine de chacun.
- Forêts refaites : chênes, bouleaux argentés, sapins, saules, arbres fleuris et dorés, rares géants, buissons ; hauteurs de 7 à 34 blocs. Dans un monde existant, les zones déjà modifiées gardent les anciens arbres : des coupures sont possibles à leur bord.
- Jungle : colosses à contreforts et maîtresses branches, palmiers-fougères et buissons dessous. Brumes : pins plus grands, tordus, à plateaux étagés. Racines qui suivent le sol. Vu en capture, pas encore joué.
- Arbres flottants corrigés : rien ne pousse sur l'emprise d'une construction ; ruines et entrées souterraines évitent les pentes raides. Test ajouté. Des zones déjà modifiées d'un ancien monde peuvent garder le défaut.
- Même règle pour toute la végétation, dans tous les biomes : un dernier passage retire les plantes, rochers et champignons sans sol ; les champignons géants des grottes évitent les lieux bâtis. Test sur plusieurs biomes.
- Mains visibles à la première personne, avec l'objet tenu en volume et des gestes (marche, coup, repas). Vu en capture ; gestes pas encore joués.
- Prise en main revue pour tous les objets (outils par le manche, plantes par la tige, blocs posés sur la main) ; les amis sont vus avec l'objet en main. Inventaire, coffre, livre et barre refaits, adaptés à la taille de la fenêtre ; blocs en volume dans les cases. Vu en captures ; clics et partie à deux pas encore essayés.
- Vues : 14 photos de paysages (vues/index.html, reprises par tools/vues.sh). La galerie web est confiée à une autre session, qui pourra les intégrer.
- Menus refaits : accueil sur un paysage du jeu, pause, rejoindre, commandes, options en deux colonnes ; le style des boutons s'applique enfin partout. Vus en captures.

## Version 0.29.0 (2026-12-29)
- Outils redessinés d'après les notes : pioche en croissant fin, hache à barbe, houe en équerre, arrosoir en volume (dans la main et dans le sac). Anciennes images : galerie, archive des textures.
- Canyons habillés : cheminées de fée, arbres secs à touffes d'or, blocs éboulés, plus de ronces. Restent les lacs, les océans et les reliefs.
- Lacs : saules sur les îlots (moins serrés au bord), tapis de nénuphars, portiques et bornes à lanterne dans l'eau. La galerie montre les vues et reçoit les avis (clés vue: des notes).
- Arbre-Monde refait d'après la référence (tronc évasé et cannelé, racines, couronne à étages), sur une colline verte.
- Ciel : la géante à anneaux est remplacée par un grand croissant de lune (avis sur les vues).
- Feuillages : feuilles redessinées en bouquets, et touffes qui dépassent au bord des couronnes (tous les arbres).
- La mer vit : aiguillettes en grands bancs, requin-lanterne qui les chasse et en mange, crabes corail sur le fond. Testé par un test automatique et en photo ; pas encore en jouant.
- Village Orune reconstruit : soubassements violets, marbre blanc à colombages, toits pentus rouges et verts, lucarnes, cheminées, portails à gardiens, deux tours de guet.
- Ruine des Veilleurs refaite : colosse endormi aux yeux clos, anneau de bronze brisé, mains tenant une vasque, parvis et colonnade.
- Forêts : cimes en bouquets, hauteurs très variées avec de très grands arbres, branches basses et lianes. Soir et matin : ciel or, rose et bleu profond, lumière chaude. Le relief du terrain n'a pas changé.
- Baleine céleste refaite : près de 50 blocs, jardins sur le dos, on peut s'y poser et marcher (elle ne nous emporte plus au clic). Liste de 48 créatures à faire dans CREATURES.md.
- Méduse de vent repensée : une fleur de lumière à pétales ajourés, rubans et petites lanternes.
- Requin refait en requin-marteau : nageoires en faux sans liseré clair.
- Bestiaire : les 48 créatures de CREATURES.md sont dessinées et visibles dans la galerie ; elles n'apparaissent pas encore dans le monde, et leurs usages restent à programmer.
- Coffre et four ont une face avant, tournée vers celui qui les pose.
- Lit : la nuit, on dort jusqu'au matin (seul dans le monde). Pas essayé en jouant.

## 2026-12-29 (0.30.0)
- Publication : créatures, mer vivante, baleine, constructions refaites, faces avant, lit.
- Relief des nouveaux mondes : grandes collines, buttes et vallons, avec des plaines calmes et les hauts plateaux inchangés. Les anciens mondes gardent leur relief.
- Grottes : plus de cristaux ni de stalagmites accrochés dans le vide ; vue des profondeurs prise dans une vraie salle.
- Cristaux taillés en grappes de pointes (vers le bas quand ils pendent).
- À surveiller : `dotnet test` a pris deux fois 3 à 5 minutes au lieu de 20 secondes, et une fois plus de 11 minutes sans finir ; non reproduit en 10 essais, cause inconnue.
- Retours créatures : pieuvre naturelle, panthère ailée, feu-follet sans visage, ver des sables qui jaillit ; léviathan coupé par la galerie (à corriger côté web).
- Retours sur les créatures : fée-dragon trois fois plus grande qu'un veilleur, ailes articulées et battements lents ; baleine aux nageoires arrondies ; la galerie ne coupe plus les géants (ils semblaient transparents).
- Les créatures du bestiaire apparaissent dans le monde, chacune dans son pays (Habitat.cs) ; pas encore de cadeaux ni d'apprivoisement.
- Cadeaux de 17 créatures du bestiaire ; la nourriture tenue les fait approcher ; un ami récupère son offrande refusée.

## 2026-12-29 (0.31.0)
- Publication : créatures dans le monde et leurs présents, relief, cristaux, fée-dragon géante.
- Les tests « très lents » ou bloqués de ce jour : le Mac était en veille pendant qu'ils tournaient (journal de veille du système). Rien à corriger.
- Le four s'allume (flammes et fumée) quelques secondes quand on y cuit ; visible seulement par celui qui cuit.
- Vent dans les feuillages (touffes du bord), coupé en qualité basse ; mouvement non vérifiable sur photo, à juger en jouant.
- Canyons : rivière et berges vertes au fond des gorges (nouveaux mondes), vue des canyons refaite dans la gorge.
- Résonance (l'équivalent doux de la redstone) : neuf appareils qui se répondent par couleur, sans fils, et le diapason. Testé par des tests automatiques et en photo ; pas encore essayé en jouant.
- Portes et échelles pour chaque pays.
- Bug corrigé : les trappes, volets et portillons du catalogue ne s'ouvraient pas en jeu (les règles refusaient le changement).
- Version passée à 0.32.0 (nouveaux blocs : un ami en 0.31.0 ne peut pas rejoindre). Pas encore publiée.
- Océan : aiguilles de roche et arches au large (nouveaux mondes) ; vue « océan » ajoutée.

## 2026-12-29 (0.32.0)
- Publication : résonance, portes et échelles par pays, rivières de canyon, aiguilles en mer.
- Saules refaits (branches en ombrelle, rameaux espacés) et moins serrés sur les lacs ; de loin, les couronnes restent encore assez compactes. Vue des lacs refaite.
- Shaders : brume dorée vers le soleil ; nappe de brume au ras de l'eau au matin et au soir (coupée en qualité basse).
- Menu « Mes mondes » (créer, renommer, retirer sans effacer) ; nouveau monde en survie ou créatif, avec réglages du paysage et des créatures ; options souris, champ de vision, plein écran. Testé par des tests et des captures, pas encore en jouant.
- Écran « Amis » (qui est là, parties ouvertes, rejoindre, retirer) et touche Tab en jeu. Testé : flèches et détection d'une partie ouverte ; la liste avec de vrais amis et la touche Tab restent à voir à deux.
- Écran « Mon apparence » : silhouette, peau, coiffure, cheveux, barbe, yeux, tenue, accessoire ; les amis voient le skin choisi (le réseau change : même version pour tous). Testé par des tests et une capture.

## 2026-12-29 (0.33.0)
- Publication : mes mondes, survie et créatif, réglages du monde, amis, apparence, options, brume, saules.
- Optimisation : chargement du monde deux fois plus rapide (tâches selon le nombre de cœurs) : rayon 8 de 7,5 à 4 s, rayon 12 de 15,6 à 8,1 s sur ce Mac ; fluidité inchangée en mouvement. Banc d'essai : --course=20.
- L'heure du monde est sauvegardée ; seul, le menu pause arrête le temps et les cultures. Testé par un test et la compilation, pas en jouant.
- La lanterne s'éteint et se rallume (clic droit, main vide). Testé par un test et la compilation, pas en jouant.
- 9 défauts de menus corrigés (connexion annulable, invité qui quitte, nom gardé, pause, sac ouvert en l'air, F11…). Testé : tests, compilation, accueil en capture ; pas rejoués un par un en jeu.
- Guide des premiers pas en survie (une étape à la fois, en haut à gauche ; Options pour le cacher). Vu en capture, pas joué.
- Les touches se changent dans « Commandes » (clic, puis la nouvelle touche ; échange si déjà prise). Testé par un test et vu en capture, pas en jouant.
- 2e lot de défauts corrigés (sac plein, cultures d'un invité, monde chargé autour des amis, chunk illisible, portes empilées, montures, chute au retour…). Testé : tests et compilation ; pas en jouant ni à deux.

## 29 décembre : relecture, voix et paysages
- Relecture du jeu par plusieurs agents : bugs corrigés (terrain daté par la résonance, coffres des invités,
  liaisons muettes, montures, compagnon, petits fichiers). Reste : objets doublés ou perdus quand l'hôte refuse le geste d'un invité.
- Une voix propre à chaque créature.
- Petites scènes dans le paysage (`Details.cs`) : troncs couchés, ronds de champignons, rochers, bois flotté.
  Le terrain généré change : les zones jamais modifiées des mondes existants les verront apparaître.
- Monstres : douze créatures attaquent en survie (clic gauche pour frapper), cauchemars la nuit loin des lampes. Testé par des tests et la compilation, pas en jouant.
- Douze nouvelles montures (seize en tout). Testé par des tests et vu en capture ; l'épreuve et le pilotage pas joués.
- Les six cauchemars sont dans le jeu : ils sortent la nuit avec le rôdeur. Testé : chacun s'approche et se laisse vaincre ; pas joué.
- Version 0.34.0 publiée.
- Colosse des veilleurs : il flotte (plus de trou carré dans le sol), escalier de pierres pour monter, beaucoup plus rare (avis de la vue).
- Quand l'hôte refuse le geste d'un invité (un ami plus rapide), l'objet ramassé est repris et le bloc posé est rendu. Testé par un test réseau, pas à deux.
- À plusieurs, la nuit passe quand tout le monde s'est couché (dans la minute). Testé par un test réseau, pas à deux.

## Attaques et ripostes (29 décembre)

- Chaque monstre a sa tactique (tir à distance, charge, saccades, bond, pique-et-repart), avec parfois venin, ralentissement, recul ou carapace.
- Frappées, la plupart des bêtes paisibles s'enfuient ; les dragons, les grandes bêtes et les bêtes à cornes ripostent. Les peuples ne peuvent pas être frappés.
- Code : `Monsters.cs` et `Tactics.cs` (règles), `GameMonsters.cs` (projectiles). Testé par `dotnet test`, pas encore essayé manette en main.
- Version 0.35.0 publiée.
- En mer : navires marchands et de pêche (échanges à bord), navires pirates avec écumeurs et capitaine qui attaquent et pillent le sac. Testé par des tests et la compilation, pas encore vu en jeu.
- Un coffre au trésor dans la cabine des navires pirates. Testé par un test.
- Course et vol moins rapides (nausée) : marche 4,3, course 5,6, vol 11 (22 en vol rapide). Testé par dotnet test, à sentir en jouant.
- Images par seconde, 1re passe (carte, repères de navires, arrivée du terrain, sauvegarde en arrière-plan). En 3024x1900, distance 12, le pire 1 % passe de 50 à 85 au départ, de 25 à 67 au village, de 46 à 73 en mouvement.
- Plein écran : netteté automatique (le grand écran demandait 6880×2880). De 30-38 à environ 141 images par seconde, pire 1 % de 28-37 à 68-81.
- Coups ressentis (voile rouge, cri, petit recul, créature frappée qui rougit), fissures et éclats sur les blocs, geste pour manger et boire. Les écumeurs volent au plus toutes les 6 s (avant, le vol ne se produisait presque qu'une fois, à cause d'un délai bloqué). Captures en petite fenêtre ; sons et sensations à juger en jouant.
- Menus et interfaces retravaillés : accueil animé dessiné par le code, sons des boutons, options en onglets, cartes pour les mondes, barre d'action numérotée, infobulles. Vus en capture (accueil et jeu en 3440×1440 environ) ; les clics, les sons et l'onglet Son n'ont pas été essayés à la main.
- Les navires naviguent (boucles en eau profonde, on reste sur le pont, équipage et coffre suivent). On ne peut plus casser ni poser de blocs sur un navire. Dans un ancien monde, les navires déjà enregistrés restent immobiles. Non essayé au clavier : monter depuis l'eau, marcher et sauter sur le pont, combattre les écumeurs, ouvrir le coffre. La vue ne tourne pas avec le navire ; le compagnon ignore le pont.
- Correction de mes mesures : --vivants laissait le jeu en pause (aucun animal). Avec --alive, en plein écran (3440x1440), distance 12 : 101 à 130 images par seconde, pire 1 % de 68 à 120.
- Version 0.36.0 publiée (exportée, lancée sur une copie d'ancien monde et sur un monde neuf, sans erreur).
- Chasse aux bugs : rechargement à bord, recul contre une cloison, butin volé perdu en quittant, monture volante emportée, grappin à travers la coque, compagnon laissé derrière. Restent (mineurs) : frapper à travers une cloison de navire, vue de derrière à travers la coque, invité qui rejoint un hôte à bord.
- Jeu à plusieurs : compression des chunks bien plus rapide, écriture sur disque à côté, messages et envois limités par image. Banc de mesure à 7 amis sur une seule machine : image de l'hôte de 13 ms à moins de 1 ms en moyenne (pire 56 ms à 7 ms). Pas essayé avec deux machines.
- Ombres du soleil, réglables (Non / Proches / Loin, Proches par défaut ; aucune la nuit). En plein écran, distance 12 : village 102 images/s sans, 84 avec Proches, 83 avec Loin ; jungle 123, 102, 99. Scintillement en mouvement et ombres des navires et îles volantes non vérifiés.
- Version 0.37.0 publiée.
- Derniers petits défauts : plus de coups à travers la coque, vue de derrière arrêtée par la coque, invité à bord gardé sur le pont, butin récupérable près d'un autre navire pirate, fissures effacées en balade. Testé par dotnet test et un lancement à bord.
- Essai d'endurance (course de 200 s, environ 3 000 blocs, plein écran) : mémoire stable vers 750 Mo, 15 images lentes sur 19 418, 98 images/s en moyenne, aucune erreur.
- Essai à deux jeux sur un seul Mac après les changements de la nuit : connexion, échange et fusion d'un chunk, aucune erreur.
- Coup du bras refait à la façon des jeux de blocs (coude en arrière ; coup de poing vers le centre à vide, coup de haut en bas avec un objet). Compilé, pas encore vu en mouvement.
- Toutes les créatures sont tuables (sauf ton compagnon), avec des butins au hasard : viande, cuir, plumes, écailles, crocs. Testé par dotnet test, pas encore vu en jeu.
- Trois épées (bois, pierre, lunargent) : fabriquées à l'établi, elles frappent plus fort. Option de test --armes=1.
- Le cuir, les plumes, les crocs et les écailles servent : autres recettes pour la cape, le grappin et le filet.
- Outils et armes tenus à angle droit avec le bras (vérifié en photo : épée et pioche ; pas la vue d'un ami).
- Vue à la première personne calée sur celle de Minecraft : bras seul si la main est vide, sinon l'objet seul. Photos vérifiées (bras, bloc, épée, pioche) ; le coup et le fait de manger pas encore vus en mouvement.
- Accueil, sac, coffre, pause et options refaits d'après les images de référence, avec notre propre police en pixels. Vu en photo ; les clics et le mouvement de la caméra restent à essayer.
- La Plante-mâchoire est une grande plante en volume : elle se balance, tourne ses têtes, ouvre les gueules et claque. Vue en photo, pas encore en mouvement ni dans une vraie jungle en plein écran. On la casse en visant son pied.
- Usure des armes et des outils avec une barre verte, jaune, rouge. À la prochaine publication il FAUT monter la version (messages réseau changés). Gestes réels pas encore essayés.
- Capes, bottes et talismans en quatre qualités, tous fabricables (seul le meilleur de chaque sorte compte). Icônes vues en photo ; les effets pas encore essayés en jouant. Monter la version à la prochaine publication.
- Capes : planer de 4 à 30 s selon la rareté. Bottes : moins de dégâts. Talisman : il éclaire. Enchantements de Dorrun (Endurance, Creuse-montagne) à l'autel. Pas encore essayés en jouant.
- Courir fatigue : 8 s sans bottes, de 14 à 45 s avec, puis ça se recharge. Testé par dotnet test, pas encore en jouant.
- Sanctuaire de Dorrun dans le monde (environ un tous les 2 400 blocs), colonne de lumière, autel. Vu en photo ; la marche, la carte après un échange et le plein écran restent à essayer.
- Sanctuaire de Dorrun agrandi (vestibule, nef à galeries, chapelles, bibliothèque, crypte, forge, puits de lumière, 4 coffres dont une relique de Dorrun) et montagne fondue dans le terrain de chaque monde (terrasses, forêt, neige, allée en escaliers). Vu en photo sur 3 graines ; à essayer à pied. Les sanctuaires ont changé de place.
- Corrigé : on sort de l'eau en poussant contre la berge avec Espace (jusqu'à un bloc au-dessus de l'eau). Galerie : onglet Monuments.
- Socle des sanctuaires de Yshael, Oumé et Séïl (autels, enchantements, placement) ; les monuments restent à bâtir. Monter la version à la prochaine publication.
- Monument de Séïl bâti (six îles, déesse de 45 blocs, roue à voiles, accès par une liane géante). Vu en photo ; pas parcouru à la main.
- Huit propositions de couleurs de la fée-dragon dans la galerie ; le jeu attend le choix.
- Monuments d'Yshael (arbre creux, renarde) et d'Oumé (coupole et Mère des eaux) bâtis ; les quatre sanctuaires sont dans le jeu et l'onglet Monuments. Vus en photo, pas parcourus à la main.
- Minerais en filons, par strates (nouveaux mondes seulement). Pas vérifié en jouant.
- Chat (Entrée) entre joueurs. Pas essayé à deux fenêtres.
- Musiques composées (24 morceaux) et cris des créatures. Personne ne les a encore écoutés.
- Créatures frappées : recul, cri, mort visible (2,3 s). Cinq espèces vues en photo ; pas essayé à deux machines.
- Golem-montagne et squelettes de baleines reconstruits (le sol est aplani autour ; plus de village dessus).
- Objets indispensables : seau, pelles, cisailles, canne, torches, feu de camp, tonneaux, panneaux, cadres, blocs teints, armures… L'eau versée ne coule pas. Peu essayés à la main.
- Arsenal de douze armes. Vues en photo, jamais essayées à la souris.
- Bestiaire : les 89 espèces testées (BESTIAIRE.md), vrais projectiles, plusieurs bogues corrigés. Peu vu en jeu.
- Essais automatiques en jeu des objets et des blocs (ESSAIS.md) : 211 réussis, corrections de prise en main.
- Carte-boussole : repères nommés (carte M, touche B), flèche sur la minicarte. Pas essayé avec un ami.
- L'eau et la lave coulent (seulement après un geste du joueur). Pas essayé à deux machines.
- Parures visibles sur le personnage (jeu et galerie en 3D). Pas essayé à deux fenêtres.
- Golem-montagne : abandonné à la demande de l'utilisateur (30/12), après deux essais refusés. Ne pas y revenir sans demande.
- Monument du golem endormi retiré du jeu à la demande de l'utilisateur (la créature golem-montagne reste, pour les légendaires).
- Fée-dragon en huit couleurs (la rouge retirée), baleine solide ; icônes 3D des parures dans le sac.
- Créatures hors légendaires : toutes apparaissent, ont sons, animations et fiche (vie, dégâts, lieu, butin) dans la galerie.

## Jeu par Internet avec Epic (30 décembre)

- Écran « Amis » : code ami, ajout, qui est en ligne, inviter, rejoindre, retirer. Liaison par Epic (Device ID,
  salons, paquets directs ou relais), derrière une couche remplaçable ; le réseau local n'a pas changé.
- Par Internet, seuls les membres du monde et les amis entrent ; le code d'invitation ne sert qu'en réseau local.
  Les autres sont mis hors du salon après 10 s et refusés par la partie. Testé avec un faux service.
- Essayé avec le vrai service sur un Mac : connexion, salon, recherche, insigne de membre, et une partie entière
  par les paquets Epic en boucle sur soi-même. Export macOS lancé : connecté avec les clés incluses.
- Jamais essayé : deux ordinateurs, le relais, l'exclusion réelle d'un salon, Windows et Linux.

- Vues : 130 photos rangées par biome et par lieu.
- Fluidité mesurée en plein écran (0.40.0, distance 12) : village, jungle, abysses et course à 145 images/s en moyenne, pire 1 % de 124 à 143.
- Page de téléchargement du jeu écrite dans docs/ (pas encore mise en ligne : GitHub Pages à activer).
- Reprise automatique : si l'hôte quitte, un autre joueur prend le relais (jamais essayé entre deux ordinateurs).
- Fée-dragon en selle : se pose et marche, ne traverse plus les blocs, enjambe une marche, pique en descendant, petite attaque ; cavalier assis. À juger en jouant ; pas encore dans une version publiée.
- Version 0.41.0 : vue en selle, vol vers le repère, reprise de l'hôte, bouton étoile. Jeu exporté lancé sur ce Mac (ancien et nouveau monde).
- Version 0.42.0 : recherche d'ami pseudo#numéro (pas essayée avec le vrai service), changement d'hôte selon la connexion, Échap ramène au menu principal.

## Nuit : les décors (branche `nuit/decors`)

- Nouveaux mondes seulement (relief 5) : vraies falaises partout, canyons en gradins avec ponts de roche, lacs et mers
  habillés, merveilles sur les grandes îles, trois lieux rares (cénote, grande arche, cercle chantant).
- Les anciens mondes ne changent pas : un test compare leurs chunks à des empreintes prises avant (reliefs 1 à 4).
- Lampes du catalogue : clic droit, main vide, pour les éteindre et les rallumer (testé par `dotnet test`, pas en jouant).
- Vu en photo ; pas parcouru à pied. Monter la version à la prochaine publication (nouveaux blocs et nouveau relief).
- Après l'essai à deux joueurs : rouvrir un monde qu'un ami tient propose de le rejoindre ; pseudo choisi au premier lancement et modifiable dans Mon apparence. Pas réessayé à deux.
- Version 0.43.0 : panneau Mes amis, demandes à accepter, invitations, décors des nouveaux mondes. Pas essayée avec le vrai service ni à deux.
- Mise à jour : barre de progression, plus de limite à 5 minutes, reprise après coupure. Écran pas encore vu.
- Mise à jour par différences : environ 2 Mo au lieu de 166 à partir de la version d'après la 0.44.0. Jamais essayée dans le jeu.
- Objets par terre (tombent, se ramassent en passant) et jet d'un objet. Jamais vus à l'écran.
- Version 0.44.0 : objets au sol (15 min), jet d'objets, progression et mises à jour légères, icône, ancienne version non gardée. Dépôt : README, guide, issues, règles.
- Nuit du 30/12 : lit à deux blocs, affaires au sol à la mort, tortue montable, points de vie, expérience (pas encore publiés) ; cavaliers assis sur le dos ; vidéo de la page à dos de monture.
- 31/12 : depuis la 0.45.0 (pas encore publiés) : on vise depuis la selle sur la tortue ; frange d'herbe à mi-bloc ; essais en jeu 255/255.
- 31/12, nuit : eau refaite (fond visible et déformé, lumière qui danse au fond, écume sur les rives, reflets du paysage), vrai soleil dans le ciel, rayons de soleil, air qui tremble dans les canyons à midi. Qualité basse : eau simple, sans ces effets. Vu en photo ; le mouvement et la chaleur des canyons sont à juger en jouant.
- 31/12, nuit, avec des assistants Sonnet : motifs du lien (monture et bras) ; trois cinématiques (arrivée, lien, premier sanctuaire ; Échap ou Espace pour passer) ; tonneau qui s'ouvre, flammes des feux et braseros ; prés, cercle chantant et fleurs géantes (nouveaux mondes) ; filets de lumière sous l'eau. Vus en photo, pas joués à la main.
- Essai du visage de Lumera en volume : à part (option --visage=1), à juger avant de l'intégrer.
- Optimisation, mesurée en plein écran (3440x1440, distance 12, ombres) : village 94, jungle 107, lac 82, océan 91, course 110 images par seconde (pire 1 % : 70 au début de la nuit, 77 à 92 maintenant). Agrandissement simple au lieu de FSR (un peu plus doux), reflets et nuages allégés, maillages préparés à côté.
- Pas fait : les motifs vus par les amis en ligne ; publication d'une nouvelle version (le relief 6 et le réseau demandent de monter la version).

## 31/12 : géants, créatures et Nains (branche `jour31/ensemble`, avec des assistants Sonnet)

- On marche sur la tortue-montagne et sur le golem-montagne, comme sur la baleine. Le golem est refait : environ 110 blocs,
  un escalier monte jusqu'à son sommet. Il vit dans les grands prés, tourne lentement, et la carte le montre quand il est à portée.
- Les cinq boss (hydre, guivre, harpie, léviathan des nuages, léviathan) ont leur antre, leur combat en trois phases,
  leur barre de vie et leur récompense (nouveaux mondes).
- Les quatre légendaires (fée-dragon, drake, basilic, orque) : antre, sommeil, réveil, combat, capture, monture à plusieurs.
- Biome des Nains : la cité des Forgefonds sous terre (porte, avenue, grand-place, forge, maisons, mines), les Martelins
  qui minent et forgent, chariots sur rails (on peut monter dedans et poser ses propres voies), marchandage et renommée.
- Vu en photo et couvert par les tests. Pas joué à la main : monter au clavier sur les géants, rouler en chariot,
  marchander à la souris. La monte et la capture des légendaires n'ont jamais été essayées à deux vrais joueurs.
- À faire avant la prochaine version publiée : monter le numéro de version (nouveaux messages réseau, nouveaux blocs).

## 31/12 : se taper entre joueurs (branche `jour31/pvp`)

- Au corps à corps, les joueurs peuvent se blesser. Celui qui frappe décide qu'il a touché, la victime enlève sa vie
  (armure, pavois, répit). Voir `PVP.md`.
- Essayé avec deux fenêtres du jeu sur ce Mac (les deux se blessent) ; pas joué à la main, ni entre deux ordinateurs.
- Les tirs blessent aussi les joueurs (l'hôte fait voler les projectiles, la victime gère sa vie).
- Nouveaux messages réseau : à publier sous un nouveau numéro de version.

## 31/12 — ceux qui sont tombés le restent un moment (issue 38)

- `graves.json`, dans le dossier du monde : boss et habitants (30 min), bêtes sauvages (20 min, même espèce à moins de 64 blocs), navires repris à leurs écumeurs (pour de bon). Avant, relancer le jeu faisait tout revenir.
- Les ombres de la nuit reviennent comme avant.
- Reste hors de ce lot : les bêtes vivantes ne sont pas enregistrées (elles renaissent au hasard).

## 31/12 : la cité des Nains cachée sous terre (branche `jour31/cite-naine`)

- Nouveaux mondes (relief 8) : rien en surface, ni porte, ni puits, ni repère sur la carte. On tombe dessus en
  creusant, ou par quatre boyaux étroits qui montent vers les grottes (rails abandonnés, lanternes oubliées,
  coups de pioche au loin). La carte ne la montre qu'après l'avoir découverte.
- Les mondes faits avec la 0.46.0 (relief 7) gardent leur cité à porte, au bloc près (vérifié par un test).
- Cité plus grande : salle commune, taverne, entrepôts, dortoirs, champignonnière, rue des marchands, en plus de
  la place, la forge, les maisons et les mines.
- 87 Martelins avec un nom, un métier, un lit et une journée de 20 minutes en trois équipes. Ils marchent par les
  rues ; le minerai va du front de taille à la forge puis aux boutiques, dont la réserve change le prix.
  Ils bavardent, se saluent, et se fâchent si on casse leur cité.
- Chance : environ 7 régions sur 10 (640 blocs) ont une cité ; une galerie de 200 blocs creusée au hasard au fond
  (vers y = 54) en traverse une environ une fois sur cinq.
- Vu en photo et couvert par les tests. Pas joué à la main, pas essayé à deux, images par seconde pas mesurées en
  plein écran.
- À faire avant de publier : monter le numéro de version (nouveau relief).

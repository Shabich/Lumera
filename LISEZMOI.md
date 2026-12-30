# Lumera

Un jeu de blocs à partager entre amis, dans un monde de lumière. **Version 0.44.0 : le colibri.** Les objets tombent au sol et se jettent, les mises à jour montrent leur progression et deviennent légères, et le jeu a son icône.

## Lancer le jeu

Télécharge la version de ton système dans les *Releases* du dépôt, décompresse-la, puis :

- **macOS** : ouvre `Lumera.app`. L'application n'est pas signée par Apple, macOS la bloque la
  première fois. Va dans *Réglages Système → Confidentialité et sécurité* et clique sur
  *Ouvrir quand même*.
- **Windows** : garde tous les fichiers dans le même dossier et lance `Lumera.exe`.
  Si SmartScreen s'affiche : *Informations complémentaires → Exécuter quand même*.
- **Linux** : garde tous les fichiers dans le même dossier, puis `chmod +x Lumera.x86_64 && ./Lumera.x86_64`.

## Jouer ensemble

Tout le monde doit avoir **la même version** du jeu, et l'heure réglée automatiquement.

**Le plus simple : entre amis, par Internet.** Ajoutez-vous (voir [Amis](#amis)), puis dans ton monde appuie
sur Échap et clique **Inviter** à côté de ton ami, dans le bandeau « Mes amis ». Un monde reste à un seul
joueur tant que tu n'invites personne ; l'invitation l'ouvre. Ton ami reçoit **Rejoindre** / **Ignorer**.
On peut être **8 au plus**, hôte compris.

**Avec une adresse et un code** (toujours possible) :

1. L'hôte ouvre son monde, appuie sur Échap, choisit son nom puis **Ouvrir aux amis**.
   Le menu affiche un **code** et une **adresse**.
2. L'ami écrit cette adresse et ce code (accueil → bouton en forme de maillon), puis **Rejoindre**.

- Sur la même box (réseau local), l'adresse affichée suffit. Le système peut demander
  d'autoriser le jeu à recevoir des connexions : accepte.
- Par Internet, l'hôte doit rediriger le port TCP 24872 de sa box vers son ordinateur et donner son
  adresse publique. La liaison **n'est pas chiffrée** : ne le fais qu'avec des amis, et ferme la
  redirection ensuite.

### Chacun sa copie

L'invité reçoit une copie du monde et la garde. Il peut ensuite y jouer seul (menu **Mes mondes**,
monde « Rêve de … »). Quand vous vous retrouvez, les deux copies **fusionnent** toutes seules :

- ce que chacun a construit à des endroits différents est gardé ;
- si vous avez modifié **le même carré de 16×16 blocs**, la modification la plus récente l'emporte
  pour tout le carré ;
- une copie de secours est faite avant (dossier `backups` à côté de `worlds`, les 5 dernières).

N'importe lequel des deux peut être l'hôte la fois suivante.

### Si l'hôte s'en va : la relève

La partie continue toute seule, sans menu. Un autre joueur ouvre sa copie et les autres le rejoignent ;
un message à l'écran dit ce qui se passe.

- **Qui prend la suite ?** L'hôte envoie à tous la même liste : d'abord ceux qui ont déjà reçu tout le
  monde, les mieux reliés en premier (le jeu mesure le temps d'aller-retour avec chacun), puis le plus
  ancien arrivé. Si le premier n'y arrive pas, c'est le suivant.
- **Si la liaison de l'hôte faiblit durablement**, il passe la main tout seul, avec une courte pause. Il
  faut tout cela : au moins deux invités, **tous** à plus d'un tiers de seconde pendant 45 secondes, et un
  successeur qui a la dernière version de tout le monde. Jamais dans les 2 premières minutes, ni dans les
  10 minutes qui suivent un changement d'hôte. L'ancien hôte reste dans la partie, comme invité.
- **Combien de temps ?** Si l'hôte quitte le jeu normalement, quelques secondes. Si sa liaison coupe,
  chacun essaie d'abord de le retrouver : compte 10 s sur le même réseau, 25 s par Internet, et jusqu'à
  20 s de plus s'il reste muet sans couper.
- Pendant ce temps, tu peux marcher et regarder, mais pas casser, poser ni ouvrir de coffre.
- **Seuls les membres du monde** peuvent prendre la suite ou rejoindre.
- **L'ancien hôte revient :** il rouvre son monde, le jeu voit que la partie continue chez un autre et
  l'y emmène. Les deux copies fusionnent. Le jeu ne cherche que pendant les 2 premières minutes ; ensuite,
  rejoins la partie comme d'habitude.
- **Si deux parties du même monde se sont ouvertes** (réseau coupé entre vous), elles se retrouvent toutes
  seules : celle qui a le plus de joueurs reste. Un carré de 16×16 blocs modifié des deux côtés prend la
  version de la partie qui reste, et ceux qui la rejoignent voient leur sac corrigé : rien n'est en double.

Limites :

- un joueur arrivé à l'instant n'a pas encore tout le monde : ce qui lui manque revient quand l'ancien
  hôte revient ;
- l'eau ou la lave en train de couler peut s'arrêter, et les créatures sauvages repartent de zéro ;
- le jeu ne mesure pas le débit directement : une connexion trop faible se voit au retard qu'elle cause ;
  et il ne peut pas promettre que le nouvel hôte sera meilleur ;
- l'hôte ne passe la main que si tout le monde est sur le même réseau local, ou tout le monde par Internet ;
- par Internet, retrouver une deuxième partie ouverte peut prendre une à deux minutes ;
- par adresse IP à travers Internet, le successeur doit lui aussi avoir redirigé son port : sinon, seuls
  ceux du même réseau (ou les amis par Internet) peuvent le joindre ;
- la correction du sac après deux parties séparées n'est pas gardée si tu fermes le jeu entre-temps.

## Se parler

Appuie sur **Entrée** pour écrire un message, en bas à gauche de l'écran. **Entrée** l'envoie, **Échap** ferme sans envoyer.
La flèche du haut reprend ton message précédent, la molette fait remonter l'historique.
Pendant que tu écris, ton personnage ne bouge pas. Les messages s'effacent au bout de quelques secondes.
Le jeu y annonce aussi les arrivées, les départs et les évanouissements. La discussion n'est jamais enregistrée.
Un message fait 200 caractères au plus, et il faut ralentir si l'on en envoie beaucoup d'affilée.

## Récolter et fabriquer

On commence les mains vides. **Garde le clic gauche enfoncé** pour casser : le bloc tombe par terre.

### Les objets par terre

- Ce qu'on casse (et le butin des créatures) tombe en petit et flotte au sol. **Passe à côté** pour le ramasser.
  Si le sac est plein, l'objet reste là. Il disparaît au bout de 15 minutes.
- **Jeter** : la touche A (clavier français) jette un objet de la main, **Ctrl + A** toute la pile. Dans le sac,
  elle jette l'objet sous la souris. On peut aussi **glisser** un objet hors de la fenêtre du sac, ou le prendre
  puis cliquer dehors (clic gauche : la pile ; clic droit : un seul).
- En créatif, casser ne fait rien tomber.
- À plusieurs, c'est l'hôte qui décide qui ramasse : un objet ne va jamais dans deux sacs. Si l'hôte quitte
  proprement, le joueur qui reprend la partie garde les objets au sol. Si la liaison est coupée d'un coup, ou
  l'hôte plante, les objets au sol peuvent être perdus (mais jamais doublés).


1. Coupe du bois, ouvre le sac avec **E**, fabrique des planches, puis des bâtons et un **établi**.
2. Pose l'établi et reste à côté : tu peux fabriquer pioches, haches et lanternes.
3. La pierre ne se récupère qu'avec une pioche. Le **lunargent** et le **cristal** (profonds) demandent une pioche de pierre.
4. L'**ambre de braise** (sous terre) sert aux lanternes.

Si la fusion remplace un carré où tu avais récolté ou posé des blocs, ton sac est corrigé en même
temps : rien n'est dupliqué, et ce que tu avais posé t'est rendu.

## Cultiver et manger

- Récolte le **blé-lune sauvage** pour avoir des graines.
- Fabrique une **houe**, puis clic droit sur l'herbe (labourer) et clic droit avec les graines (semer).
- Un **arrosoir** fait pousser environ trois fois plus vite (à peu près 2 minutes au lieu de 6).
- Au **four** (8 pierres), 3 blés et 1 bois donnent une **galette**. Les **baies-lanternes** se mangent aussi.
- Le clic droit mange quand tu as faim. Une chute ou la noyade font mal ; la faim seule ne tue pas.
  Si tu t'évanouis, tu reviens à ton lit (ou au point d'arrivée) avec ton sac, sauf si le monde a été créé
  avec **« Survie : le sac tombe à la mort »** (voir plus bas).

## Bâtir sa maison

À l'établi : **coffre**, **dalle**, **escalier** (la marche haute va du côté où tu regardes), **table**,
**chaise**, **lit**. On monte les escaliers et les dalles sans sauter.

- Clic droit sur un coffre : clique un objet du sac pour le ranger, un objet du coffre pour le prendre.
  Un coffre plein ne peut pas être cassé.
- Le **lit** prend **deux cases** : la tête va du côté où tu regardes. En casser une moitié retire tout le lit
  et ne rend qu'un lit. Les lits d'une seule case des anciens mondes marchent toujours.
- Clic droit sur le lit : c'est là que tu reviendras si tu t'évanouis. **La nuit, tu t'y allonges** (tu te vois
  alors de l'extérieur). Pour te lever : saute, avance ou accroupis-toi ; un coup reçu te relève aussi.
  À plusieurs, le matin ne vient que quand **tout le monde dort en même temps** (« 1/2 joueurs dorment »),
  chacun dans son lit.

## Tes mondes

**Mes mondes** → **Nouveau monde** : un nom, une graine (facultative), survie ou créatif, puis le paysage et
les créatures. En créatif : vol (double Espace ou F), ni faim ni dégâts, casse rapide, tous les objets avec E.
Le détail des réglages est dans [CATALOGUE.md](CATALOGUE.md).

**Survie : le sac tombe à la mort** (éteint par défaut, choisi une fois pour toutes à la création) : si tu
t'évanouis, tout ce que tu portes, parures et armure comprises, reste par terre là où tu es tombé, pendant
15 minutes. Comme pour tout objet au sol, le temps ne compte que tant que l'endroit est chargé. Les mondes déjà
créés ne changent pas.

## Amis

Le bandeau **Mes amis**, à droite de l'accueil et du menu pause, montre qui est **hors ligne**, **en ligne**,
**en jeu** ou a sa **partie ouverte**, avec les demandes et les invitations qui t'attendent.

- **Ajouter** : **Ajouter un ami**, écris son **pseudo et son tag** (par exemple `Alex#482913`), puis
  **Envoyer la demande**. Le tien est affiché au même endroit, avec un bouton **Copier**.
- Ton ami voit la demande et choisit **Accepter** ou **Refuser**. Vous n'êtes amis (des deux côtés) que s'il
  accepte. Tant qu'il n'a pas répondu, elle est « en attente » ; tu peux l'annuler.
- S'il n'est pas en ligne, ta demande attend : elle part dès que vos deux jeux sont ouverts en même temps.
  La réponse, pareil. Il doit avoir déjà ouvert l'écran « Mes amis » au moins une fois.
- Les nouvelles arrivent en une quinzaine de secondes, parfois un peu plus.
- En jeu, **Tab** montre où sont les autres. Une demande ou une invitation s'annonce à l'écran : appuie sur
  Échap pour répondre. Rejoindre quelqu'un sauvegarde et ferme d'abord ton monde.
- **Retirer** un ami l'enlève aussi de tes mondes, et chez lui dès que vous vous croisez en ligne.
- Seuls tes amis acceptés et les joueurs qui ont déjà joué dans le monde peuvent y entrer par Internet.
  Les amis ajoutés avec une ancienne version restent amis. Il faut la même version du jeu des deux côtés.
- **Avancé** : ton **code ami** (12 lettres et chiffres, une autre façon d'envoyer une demande), les joueurs de
  tes mondes, rejoindre avec une adresse et un code, ton identité.

## Niveaux et succès

- Une **barre d'expérience** au-dessus de la barre d'objets montre ton **niveau**.
- Tu gagnes des points en **minant des minerais** (pierre-plume, ambre, lunargent, cristal), en **battant des
  créatures** et en obtenant des **succès**. Les habitants paisibles et les petits ne rapportent rien.
- **Mes succès** (accueil ou pause) : 28 succès, chacun payé une seule fois, dont deux pour le temps passé à jouer.
- Ton niveau est **à toi** : il te suit dans tous tes mondes et chez tes amis. Il est gardé dans `profil.json`,
  dans le dossier du jeu, sur ton ordinateur. À plusieurs, chacun gagne ses propres points (celui qui porte le
  dernier coup).
- Il ne change rien au jeu : c'est pour le plaisir de voir le chemin parcouru.
- Le **créatif** ne compte pas, et un minerai **reposé puis recassé** ne rapporte rien.

## Changer d'ordinateur

Dans **Mes amis** → **Avancé** → **Mon identité** : choisis un mot de passe, **Exporter mon identité**. Sur l'autre ordinateur :
même mot de passe, **Importer une identité**. Ce fichier contient ta clé, tes mondes et ton niveau : ne le partage
jamais, ne le mets pas en ligne. Mot de passe oublié = fichier inutilisable.

## Carte, lumières, options

- **Minicarte** en bas à droite ; **M** ouvre la grande carte (molette : zoom). Elle montre ce que tu as
  déjà vu, tes amis et ton lit.
- La nuit, les **lanternes** et le **four** éclairent autour d'eux.
- **Options** (au menu), en quatre onglets :
  - *Graphismes* : qualité, textures, distance d'affichage, **netteté**, **ombres** (Non, Proches, Loin),
    plein écran, champ de vision ;
  - *Son* : sons et musique ;
  - *Jeu* : minicarte, conseils, vitesse de la souris ;
  - *Commandes* : changer les touches.

### Les repères (la boussole de la carte)

- Sur la grande carte, **clique** à un endroit : donne un nom, choisis une couleur, puis **Entrée**.
  La touche **B** pose un repère là où tu es (le nom est déjà proposé, il reste à valider).
- La liste à droite montre **tes repères** et les **lieux connus** (lit, villages, navires, sanctuaires,
  amis). Choisis-en un, puis **Suivre** : sur la minicarte, une flèche au bord indique la direction, avec
  la distance ; quand il est proche, un losange marque sa place. Une **colonne de lumière** le montre
  aussi dans le monde (case à décocher sous la liste).
- **Renommer** et **Supprimer** (avec confirmation) concernent tes repères.
- Tes repères sont **privés**. **Partager** envoie une copie de celui choisi aux amis présents.
- Ils sont gardés dans le dossier du monde (`reperes.json`), sur ton ordinateur seulement.
- Minicarte cachée dans les options : la colonne de lumière reste, la flèche non.

### Si le jeu rame

Dans l'ordre : mets **Ombres** sur « Non », puis **Netteté** sur « Moyenne » (ou « Légère »), puis réduis
la **distance d'affichage**. Sur un très grand écran, la netteté « Auto » dessine déjà le monde un peu plus
petit et l'agrandit ; les menus restent nets.

## Les navires

En mer voguent des **marchands** et des **pêcheurs** (clic droit sur l'équipage pour échanger) et des
**pirates**. Les écumeurs peuvent te voler : vide leur navire pour reprendre ton bien, et ouvre le coffre de
la cabine. On ne peut ni casser ni poser de blocs sur un navire.

## Les cauchemars

La nuit, des créatures de cauchemar rôdent loin des lampes. Chacune attaque à sa manière : reste près de la
lumière, ou frappe-les (clic gauche).

## Animaux

- **Cerf-lanterne** : craintif. Approche-le en marchant ; si tu cours, il s'enfuit.
- **Pelotin** : tiens du blé-lune ou des graines en main, il vient vers toi.
- La nuit, les animaux dorment souvent.
- **Élevage** : clic droit sur un pelotin avec du blé-lune en main pour l'apprivoiser ; il reste près
  de là. Nourris-en deux, proches l'un de l'autre : un petit naît. Clic droit sans blé sur un adulte
  apprivoisé : **duvet de lune**, qui repousse en quelques minutes. Le lit demande du duvet.

## Chasse et butin

Clic gauche pour frapper : **toutes** les créatures peuvent être vaincues, même les habitants, la baleine et
les dragons. Seuls les compagnons (le tien, ceux de tes amis, et la bête qui porte quelqu'un) sont protégés.

- Les paisibles réagissent comme avant (ils s'enfuient ou se défendent) jusqu'au dernier coup. Plus la bête est
  grosse, plus il faut de coups ; un outil compte double, une épée de trois à cinq fois plus.
- Les créatures sont **résistantes**, chacune à sa taille (en coups à main nue) : un papillon 2, un pelotin 8,
  un cerf 16, un requin 32, un drake 42, un ours 45, un golem 60, le dragon carmin 130, la tortue-montagne 200,
  la baleine 220. Pour les grosses, prends une épée, la masse ou l'arc. Les plus grandes (60 et plus) résistent
  au dard de sommeil.
- Elles laissent un butin **au hasard** : viande, cuir, plumes, écailles, crocs, duvet, parfois des cristaux ou
  du lunargent. Il tombe par terre, et le message dit de quoi il s'agit.
- La **viande crue** se mange (clic droit), mais elle nourrit bien mieux **cuite au four**.
- Un habitant vaincu ne revient qu'après une demi-heure (ou quand tu relances le monde). Un pelotin d'élevage
  vaincu ne revient pas.

## Compagnon

Rare dans les clairières : la **fée-dragon** (vole) et le **drake** (grimpe les parois, plane).

1. Approche **en marchant**, sa nourriture en main : baies pour la fée-dragon, galette pour le drake.
2. Clic droit : **épreuve**. Garde le repère au milieu avec Q et D pendant 7 secondes.
3. Réussi : il est à toi. **X** descendre, clic droit monter, **G** siffler, **V** changer de vue.
   En selle, une monture qui vole ou nage va **là où tu vises** quand tu avances ; Espace monte aussi, C descend. Le drake plane avec Espace. La fée-dragon et les autres montures ailées se **posent et marchent** dès qu'elles ont pied ; Espace ou un regard franc vers le ciel les fait redécoller. Sur la fée-dragon, le **clic gauche** la fait cracher un petit trait vers le repère (peu de dégâts).

Un seul compagnon à la fois. Au menu, **Mon compagnon** : le voir, le nommer, le libérer. Il te suit
dans tous les mondes et dans l'export d'identité. Quand tu le libères en partie, il te salue puis s'en va.

### La tortue-montagne

La grande tortue des prés se monte comme les autres : **baies** en main, clic droit, puis l'épreuve. Ton
cavalier s'assied à l'avant de la carapace. Elle va moins vite qu'à pied, mais enjambe des rebords de trois
blocs, traverse les arbres sans s'y coincer et flotte dans l'eau (elle ne saute pas). **X** te dépose à côté
d'elle. La main vide, elle donne toujours ses cristaux.

Une bête qui se retrouve prise dans un mur est dégagée toute seule au bout de deux secondes.

## Magie

Cherche les **autels des veilleurs** dans les clairières (environ un tous les 160 blocs) ; clic droit
pour apprendre leur don. **R** lance le don, **T** change de don. Ils consomment la sève (barre
violette), qui revient avec le repos et la nourriture.

- **Pousse** : mûrit les cultures visées, fait lever l'herbe-lueur.
- **Apesanteur** : pendant 12 s, sauts hauts et chutes sans mal.
- **Clarté** : pose une flamme qui éclaire et montre un instant les minerais proches.

## Mises à jour

À partir de la 0.12.0, le menu propose **Mettre à jour** quand une nouvelle version existe. Le jeu
vérifie qu'elle est signée par l'auteur, la télécharge, se remplace et redémarre. L'ancienne version
n'est pas gardée, les mondes ne bougent pas. Sans Internet, le jeu démarre normalement.
Au lancement, il interroge seulement la page des versions sur GitHub.

Sur Mac, mets d'abord `Lumera.app` dans **Applications**. Une version plus ancienne que la 0.12.0 se
remplace à la main une dernière fois.

## Sons et musique

Pas, blocs, eau, voix des animaux, ambiances (jour, nuit, sous terre) et une musique lente de temps en
temps. Volumes dans **Options**.

## La Jungle-Cathédrale

Des arbres colossaux sur une mousse turquoise, souvent à quelques centaines de blocs du départ (la carte
la montre en bleu-vert).

- **Lianes** : Espace pour monter, C pour descendre. Chaque arbre en a une du sol jusqu'au sommet.
- **Lanternes pendantes** : casse-les pour le **nectar**, qui rend la sève des dons.
- **Balancin** : clic droit avec une baie-lanterne, il te rapporte du nectar.
- **Cape de veilleur** (établi : 6 lianes, 3 duvets, 2 bois de voûte) : garde-la dans ton sac et tiens
  Espace en tombant pour planer quelques secondes.

Elle apparaît dans le terrain que tu n'as pas encore modifié : tes constructions restent intactes.

## Les Canyons d'Ambre

Loin du départ : plateaux orange, gorges profondes, arches.

- **Ronce-braise** : casse-la pour un **baume** qui rend de la vie.
- **Fouisseur d'ambre** : clic droit avec des graines, il déterre de l'ambre de braise.

## Les Profondeurs

Sous terre il fait noir : emporte des **lanternes** ou le don de Clarté. Vers la hauteur 100 s'ouvrent de
grandes cavernes : cristaux, champignons-phares et lacs de **lave** (elle brûle).

- **Pierre de rappel** (établi : 4 cristaux, 1 lunargent) : te ramène chez toi.
- **Ragoût** (four : 2 champignons-phares, 1 baie) : faim et vie.
- **Rôdeur d'ombre** : il attaque dans le noir et fuit la lumière. Clic gauche pour le frapper.
- **Colosse d'ombre** : rare, géant, il frappe fort. Garde de la lumière sur toi.

## Ton Veilleur et les bêtes paisibles

Dans **Mon apparence**, pars d'un des 10 modèles puis change la peau, la coiffure, la tenue… : tes amis te
voient ainsi.
Dans le monde, touche (clic droit) la **méduse de vent** pour devenir léger, la **tortue-jardin** pour
cueillir des baies, le **golem de mousse** pour recevoir des graines. Et lève les yeux : la **baleine céleste**
passe parfois très haut.

## Le village des Kitsas

Dans la jungle, des esprits-renards vivent dans des nids reliés par des passerelles (repère orange sur la
carte une fois découvert). Monte par la liane, puis **clic droit** sur un Kitsa pour échanger : cuisinière,
tisserande, bâtisseur. La **conteuse** demande trois **lanternes perdues** cachées autour du village, contre
des pierres de rappel.

## Le village des Nélis

Sur l'eau, des cueilleurs vivent dans des maisons sur pilotis reliées par des pontons. **Clic droit** sur
un Néli pour échanger.

## Deux nouveaux compagnons

| Monture | Où | Offrir | Pouvoir |
|---|---|---|---|
| Orque des lagons | au large, en eau profonde | nectar de lanterne | nage vite (Espace monte, C descend), partage son air |
| Basilic | dans les Canyons d'Ambre | ragoût des profondeurs | monté, un clic gauche pétrifie un rôdeur proche |

L'orque des lagons ne sort pas de l'eau : siffle-le depuis un rivage.

## Sous la mer

Plonge : les fonds marins ont des prairies, des forêts d'algues et des récifs de coraux. Ce que tu y
ramasses (algues, coraux, étoiles de mer) ne se repose que dans l'eau.

Des bancs de petits poissons tournoient sous la surface et s'écartent quand tu approches ; des
hippocampes se tiennent près du fond.

## Les géants

Dans les hautes vallées vivent les Orunes, des géants paisibles. Ils demandent des matériaux en grande
quantité et rendent des blocs des anciens, des semis ou des repas. Clic droit sur eux pour échanger.

Sur certaines grandes îles vivent les Aïrans, le peuple du ciel : tours à voiles, port pour les montures,
et des échanges contre de la pierre-plume ou des nouvelles d'en bas.

## Là-haut

Les îles flottantes ont leur herbe-nuage, leurs fleurs d'azur, des volées de plumets et, pendus dessous, des
cristaux d'azur qui font de belles lampes.

## Sous terre

La roche change avec la profondeur, et les grandes cavernes ne se ressemblent pas : cristaux, champignons géants,
racines anciennes ou squelettes fossiles. Emporte des lanternes.

## Les minerais

Les minerais sont en **filons** (petits paquets) sous au moins 5 blocs de roche. À l'air libre, on n'en voit que
sur les parois : cavernes, grottes, gorges et flancs des aiguilles. La mer est à la hauteur 192.

| Minerai | Hauteur | Rareté | Pioche |
| --- | --- | --- | --- |
| Ambre de braise | 132 à 196 (et au cœur des montagnes, jusqu'à 260) | commun | bois clair |
| Lunargent | 56 à 140 (et dans les aiguilles des Pics de Brume) | plus rare | pierre |
| Cristal de mémoire | petites géodes de 8 à 52, et dans les cavernes | très rare | pierre |

La roche change aussi en descendant : pierre (avec des bandes de calcaire), puis basalte sous 106, puis ardoise
tout au fond. Dans un monde créé sans îles flottantes, la pierre-plume se trouve sous terre (entre 60 et 130).

Ces filons sont pour les **mondes créés à partir de maintenant** : les mondes d'avant gardent leur sous-sol.

## Les ruines

Les anciens veilleurs ont laissé des traces : un temple dans la jungle, une tête de géant dans les prés, une
cité sous la mer, un observatoire sur certaines îles flottantes. On peut y prendre leurs pierres.

## Le temps qu'il fait

Des averses de quelques minutes passent de temps en temps, les mêmes pour tous ceux qui jouent ensemble.
Elles s'arrêtent aux toits, et ne tombent pas sur les Canyons d'Ambre. Sous l'eau, on ne voit plus loin.

## Les Pics de Brume

Des aiguilles de pierre pâle noyées de brume, des cascades et des pins penchés. On y trouve du lunargent à
même la roche, et le **cabri de brume** : une baie, et il en déterre un éclat.

## Les dragons

La fée-dragon, le drake, le basilic et l'orque des lagons ont une nouvelle apparence, et toutes les créatures sont faites de volumes à textures en pixels, avec des articulations. Dans les Pics de Brume
vit un **dragon carmin**, rare et immense : quand il se pose, offre-lui un ragoût, il te laisse une écaille.
Une écaille et deux lunargents à l'établi donnent le **talisman de braise**, qui protège de la lave.

## Les Lacs Miroirs

De grandes plaines d'eau peu profonde qui renvoient le ciel, semées d'îlots, de roseaux et de
nénuphars-lampes. Quatre roseaux à l'établi font un **filet** ; tiens-le et clique droit sur une
**carpe-lune** pour la pêcher, puis fais-la griller au four.

## Capes, bottes et talismans

Quatre qualités de chaque, toutes fabriquées à l'établi : commun (cuir ou liane), peu commun (lunargent),
rare (cristal, ambre, pierre-plume), très rare (écaille du dragon). Il suffit de les avoir dans le sac, et
seul le meilleur de chaque sorte compte.

- **Capes** : moins de dégâts, et on plane 4, 8, 15 puis 30 secondes. La réserve se recharge au sol.
- **Bottes** : moins de dégâts, et on court plus longtemps (14 à 45 secondes, contre 8 sans bottes).
- **Talismans** : ils éclairent autour de toi la nuit et sous terre. Celui de braise protège aussi de la lave.

## Armes, outils et chasse

- Trois **épées** (bois, pierre, lunargent) frappent bien plus fort qu'à la main.
- Les outils et les armes **s'usent** : une petite barre passe du vert au rouge, puis l'objet casse.
- **Toutes les créatures** peuvent être vaincues, sauf ton compagnon. Elles laissent au hasard de la viande,
  du cuir, des plumes, des écailles ou des crocs.
- Les **plantes-mâchoires** sont géantes : ne t'approche pas de leurs gueules.

## L'arsenal

Douze armes, chacune avec sa façon de se battre. Elles se fabriquent à l'établi (le livre de
recettes les montre) ; certaines s'échangent aussi dans les villages.

| Arme | Comment ça marche | Recette |
| --- | --- | --- |
| Arc de veilleur | garde le clic droit, relâche : une flèche part en cloche. Les flèches plantées se ramassent. | 3 bâtons, 3 lianes |
| Harpon à liane | porte loin au contact ; clic droit maintenu puis relâché : il part, la liane le ramène | 2 bâtons, 1 lunargent, 2 lianes |
| Dague de croc | très rapide, courte ; trois fois plus forte dans le dos | 2 crocs, 1 bâton |
| Masse d'Orune | lente ; envoie loin et blesse les monstres autour | 6 pierres, 1 lunargent, 2 bâtons |
| Pavois de planches | clic droit maintenu : arrête les trois quarts des coups venus de face (et le venin), mais on marche lentement | 6 planches, 1 liane |
| Fronde kitsa | clic droit maintenu puis relâché : un galet en cloche | 3 lianes, 1 cuir |
| Sarbacane nélis | un dard qui endort la créature 8 secondes (pas les plus grosses) ; un coup la réveille | 3 roseaux |
| Volant aïran | il file, traverse jusqu'à 4 créatures et revient dans la main | 2 plumes, 2 pierres-plumes, 1 planche |
| Bâton d'éclats | un trait de lumière tout droit, qui use un éclat de cristal | 2 bâtons, 3 cristaux, 1 lunargent |
| Pot de braise | on le jette, il éclate et blesse tous les monstres autour | 1 ambre de braise, 1 champignon-phare (3 pots) |
| Fouet de liane | longue portée ; tire la créature vers toi | 4 lianes, 1 bâton |
| Faux des blés-lune | fauche tous les monstres devant toi | 3 pierres, 1 croc, 2 bâtons |

Munitions : flèches (1 bâton, 1 plume, 1 pierre : 6), galets (1 pierre : 8), dards (1 roseau,
1 herbe-lueur : 6), éclats (1 cristal : 8). En créatif, rien ne se dépense ni ne s'use.

Les enchantements des autels : « Butin généreux » va sur les épées et toutes les armes, « Sève
douce » sur les épées et les armes de mêlée, « Endurance » sur tout ce qui s'use.

## Les sanctuaires et les enchantements

Quatre sanctuaires rares, chacun signalé par une colonne de lumière à la couleur de sa divinité. Après un
échange, un habitant marque sur ta carte le sanctuaire de son peuple. À l'autel, présente un objet et laisse
une offrande. Trois niveaux, deux enchantements au plus par objet ; le niveau II demande d'avoir échangé avec
ce peuple, le niveau III une relique qu'on ne trouve pas encore.

| Divinité | Où | Enchantements |
|---|---|---|
| Dorrun (Orunes) | hautes vallées | **Endurance** (outils, armes), **Creuse-montagne** (pioche) |
| Yshael (Kitsas) | jungle | **Butin généreux** (épée), **Main heureuse** (pioche, hache) |
| Oumé (Nélis) | lacs | **Sève douce** (épée), **Long souffle** (talisman) |
| Séïl (Aïrans) | îles du ciel | **Pas du vent** (bottes), **Grande voile** (cape) |

Seul le monument de Dorrun est terminé ; les trois autres sont pour l'instant de petites terrasses avec
leur autel.

## Les objets indispensables

Tout se fabrique (à l'établi, au four ou à la main) et se retrouve dans le livre de recettes.

- **Seau** : ramasse et verse l'eau ou la lave. Une mer ou un lac ne se vide pas. De l'eau à quatre blocs
  d'une culture l'arrose.
- **L'eau coule** : depuis une source, elle descend d'abord puis s'étale sur sept blocs, de plus en plus bas,
  et pousse doucement qui s'y tient. Ramasse la source : elle se retire. Deux sources côte à côte en créent
  une troisième (une réserve sans fin). La **lave** est plus lente et s'arrête à trois blocs. Lave et eau qui
  se touchent font de la roche (basalte pour une source de lave, pierre pour une coulée).
  Rien ne bouge tant que tu ne touches à rien : mers, lacs et cascades d'origine restent en place, et une
  pièce sèche sous l'eau reste sèche tant que ses murs tiennent. L'eau emporte les petites plantes, mais les
  torches et les cultures l'arrêtent ; versée sur un feu de camp, elle l'éteint. Si tu quittes pendant qu'elle
  coule, elle reprendra quand tu changeras un bloc à côté.
- **Boussole des rêves** et **sablier des lunes** : tenus en main, ils indiquent ton lit et l'heure.
- **Longue-vue** : garde le clic droit enfoncé.
- **Canne à pêche** : clic droit sur l'eau, puis reclique quand « Ça mord ! » s'affiche.
- **Cisailles** : coupent le feuillage d'un coup et tondent les pelotins (même sauvages), avec plus de duvet.
- **Pelles** : creusent plus vite la terre et le sable ; clic droit sur l'herbe : un sentier, où l'on marche plus vite.
- **Jeunes pousses** : le feuillage cassé en laisse parfois. Plantées, elles deviennent des arbres (environ cinq minutes).
- **Rosée de croissance** (os fossile ou croc) : mûrit une culture, fait lever une pousse, fleurit l'herbe.
- **Torche**, **feu de camp** (allumé au **briquet à braise**, il cuit comme un four), **échafaudage** (cassé en bas,
  tout tombe), **tonneau de rangement**, **panneau** à écrire, **cadre** pour exposer un objet, **tableaux** (clic droit,
  main vide : changer de toile).
- **Nourriture** : pain de lune, confiture de baies, brochette, soupe des lacs, gâteau de lune à partager (six parts).
- **Armures** (cuir, lunargent, écaille) : capuche ou heaume, cuirasse, jambières. Comme les capes, elles agissent
  dès qu'elles sont dans le sac.
- **Couleurs** : douze pigments (tirés de plantes et de roches) pour l'enduit, la laine, le verre, les dalles,
  les escaliers et les tapis.

## Les abysses

Dans les **mondes neufs**, la mer au large se creuse en grands bassins et en fosses. À partir de
32 blocs d'eau, on entre dans les abysses (les mondes déjà créés ne changent pas).

- **Cinq contrées** : forêts de corail, cathédrales de varech, champs de coquilles géantes (bénitiers,
  Saint-Jacques, conques et leurs perles), jardins engloutis, et la fosse aux cheminées.
- **Des galeries d'air** : des dômes de verre reliés par des tunnels, où l'on marche au sec. On y
  descend par une tour à échelle surmontée d'un phare. Casse une paroi et la mer entre !
- **Des refuges à bulles** : on traverse le voile pour reprendre son souffle.
- **Des épaves** dans toutes les eaux, des rivages aux fosses : galion brisé, barque retournée, grand
  mât, nef couchée, voilier du ciel. Leurs coffres sont pleins.
- **Quinze créatures** : méduse-cathédrale, nautile, dragon de varech, bénitier, limace de soie,
  bernard-citadelle, raie-constellation, lampyres (paisibles) ; oursin-astre, calmar d'encre,
  anguille-foudre, scaphandre errant, ver des cheminées, baudroie-lanterne, chapelet des gouffres
  (dangereux).
- Une **conque** gardée en poche allonge le souffle (la grande conque encore plus).

## Commandes

| Touche | Action |
|---|---|
| Z Q S D | avancer |
| Espace / Maj | sauter / courir |
| Clic gauche maintenu | casser, frapper les créatures |
| Clic droit | poser, utiliser, ouvrir, manger, parler à un habitant, apprivoiser |
| Molette ou 1-9 | choisir l'objet |
| E | sac et livre de recettes |
| A / Ctrl + A | jeter un objet / toute la pile |
| M | grande carte et repères |
| B | poser un repère ici |
| G / X / V | siffler son compagnon / descendre / changer de vue |
| Clic droit, main vide, sur un grand cerf ou près d'une baleine | partir en balade sur son dos (X pour descendre) |
| Clic droit avec le grappin | se hisser jusqu'au bloc visé (Espace ou C pour lâcher) |
| Clic droit avec la flûte à dragon | faire venir une fée-dragon sauvage |
| R / T | lancer un don / changer de don |
| C | descendre (liane, vol, orque des lagons sous l'eau) |
| Espace deux fois | s'envoler, ou se laisser tomber (sans mal) ; F fait pareil |
| F3 / F11 | informations / plein écran |
| Échap | menu |

## Ce qui n'est pas encore là
- Invitations par Epic, changement d'hôte automatique.
- Boss, créatures légendaires, cinématiques.
- Les monuments des Kitsas, des Nélis et des Aïrans, et les reliques.

## Pour développer
- Il faut Godot 4.7 version **.NET** et le SDK .NET.
- Jeu par Internet (Epic) : décompresser le SDK C# dans `lib/eos/` et remplir `config/epic.json` (les deux
  restent hors de Git). Sans eux le jeu se construit et marche en réseau local. `dotnet run --project tools/EosTry`,
  depuis la racine, essaie la connexion sans le jeu (ajouter `-- --oublier` ensuite, sinon le jeu devra demander
  l'accès au trousseau).
- `tools/lancer.sh` lance le jeu, `dotnet test` les tests, `tools/exporter.sh` fabrique les trois versions.
- `tools/galerie.sh` ouvre la galerie sur http://127.0.0.1:5080 (visible seulement depuis cet ordinateur).

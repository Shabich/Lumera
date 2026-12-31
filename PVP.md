# Se battre entre joueurs (PvP) : étude

## Ce qui a été retenu (31/12) et codé

Pas de duel ni d'accord à donner : les joueurs peuvent se taper, c'est tout.

1. La machine de **celui qui frappe** décide qu'il a touché : ce qu'il voit à l'écran compte.
2. L'**hôte** transmet, et ne refuse que l'impossible (trop loin, trop vite).
3. La machine de **la victime** enlève la vie : son armure, son pavois, une demi-seconde de répit entre deux coups,
   et 3 secondes après être revenue à elle. À la mort, le réglage du monde décide si les affaires tombent.

Fait : le corps à corps (`Pvp.cs`, `GamePvp.cs`), et on voit les autres donner leurs coups.
Les flèches, le pot de braise, le volant et les autres tirs blessent aussi : c'est l'hôte qui fait voler les
projectiles, il dit à la victime qu'elle est touchée, et elle enlève sa vie elle-même.

Le reste de ce document est l'étude de départ. Elle proposait un duel jugé par l'hôte : cette voie n'est pas retenue.


*Réflexion du 31 décembre 2026, d'après le code de la version 0.45.0. Rien n'est codé. Les numéros de
ligne sont ceux de cette version. Les chiffres marqués « calcul » viennent du code et d'une addition de
délais ; ils n'ont pas été mesurés en partie.*

**PvP** (« player versus player ») : les joueurs peuvent se blesser entre eux.

## 1. L'essentiel

- **Oui, c'est faisable**, sans refaire tout le réseau.
- **Recommandation : l'option B.** Un duel accepté par les deux joueurs, au corps à corps d'abord. L'hôte
  juge chaque coup d'après **ce que l'attaquant voyait**, et le défenseur pare d'après **ce que lui voyait**.
- Objectif : équitable jusqu'à environ **150 ms** de latence, jouable vers **200 ms**, dégradé au-delà.
- **Aucune technique n'efface la latence.** On choisit seulement qui en paie le prix, et combien. Les règles du
  jeu (élan visible, parade généreuse, combats pas trop courts) comptent autant que le code réseau.
- Le jeu a déjà deux atouts : chacun calcule son propre déplacement (on ne se sent donc jamais « en retard »
  soi-même), et le pavois, le recul et les temps de recharge existent.

### Les mots à connaître

- **Hôte / invité** : l'hôte est le joueur dont l'ordinateur fait tourner la partie ; les invités s'y relient.
- **Latence** (ou « ping ») : le temps d'un message **aller-retour**, en millisecondes (ms). 1000 ms = 1 seconde.
  Dans ce document, « 100 ms » veut toujours dire 100 ms aller-retour entre un invité et l'hôte, donc environ
  50 ms pour un aller simple.
- **Perte** : un message qui n'arrive pas et qu'il faut renvoyer.
- **Gigue** : une latence qui varie sans arrêt. Souvent plus gênante qu'une latence haute mais stable.

## 2. Comment le jeu marche aujourd'hui

Les fichiers réseau sont dans `src/Lumera.Core/Net/`, ceux de l'affichage dans `game/scripts/`.

| Sujet | Aujourd'hui | Où |
|---|---|---|
| Chemin | Tout passe par l'hôte. Deux invités ne se parlent jamais directement. | `HostSession.cs` 661-673 |
| Adresse directe | **TCP** : un transport qui garantit que tout arrive, dans l'ordre. | `Connection.cs` 12-38 |
| Par Epic | Liaison directe entre joueurs si possible, sinon **relais** (un serveur d'Epic au milieu, donc un détour). Envoi « fiable et dans l'ordre », comme TCP. | `EosOnline.cs` 126, 454-463 |
| Positions | Au plus 15 par seconde, envoyées par chacun. | `Game.cs` 621-627 |
| Créatures et tirs | 10 fois par seconde, par l'hôte. | `Game.cs` 732-737 |
| Voir les autres | Leur personnage glisse vers la dernière position reçue. | `Game.cs` 675 |
| Mesure de latence | L'hôte mesure chaque invité toutes les 2 s. | `HostSession.cs` 150-164, `LinkQuality.cs` 26-66 |
| Coup sur une créature | L'invité dit « j'ai frappé la n° 12 ». L'hôte vérifie qu'elle existe et qu'elle est à moins de 11 blocs sur chaque axe, puis applique. | `Game.cs` 1213-1220, 782-790 |
| Tirs | L'invité envoie direction et puissance ; l'hôte fait voler le projectile et juge ce qu'il touche. | `HostSession.cs` 593-602, `Shots.cs` 45-73, 184-199 |
| Vie et armure | **Chacun gère les siennes sur son ordinateur.** L'hôte ne connaît la vie de personne. | `Vitals.cs` 92, `Game.cs` 461-477 |
| Pavois | Chacun juge sa propre parade ; de face, il arrête 75 % des dégâts. | `GameArms.cs` 144, `Arms.cs` 42 et 90-101 |
| Recul reçu | Appliqué chez soi, court, et ne pousse jamais dans le vide. | `Knockback.cs` |
| Mort | Décidée chez soi. Retour au lit ou au départ. Le sac tombe seulement si le monde le demande. | `Game.cs` 484-497, `GameBeds.cs` 151-168 |
| Dons (« sorts ») | Pousse, Apesanteur, Clarté : aucun ne blesse. Le plus proche d'un sort d'attaque est le bâton d'éclats, un projectile. | `Magic.cs` 5, `Arms.cs` 54 |
| Changement d'hôte (« relève ») | Si l'hôte part, un invité reprend la partie. L'hôte peut aussi passer la main si **tous** ses invités (au moins deux) dépassent 350 ms pendant 45 s. | `LinkQuality.cs` 7-23 et 72-83, `Relay.cs` 283-297 |

Autre atout : pour jouer ensemble, tout le monde doit avoir **exactement la même version**
(`HostSession.cs` 702). On peut donc changer les messages réseau sans gérer d'anciennes versions.

## 3. Ce qui manque pour le PvP

1. **On ne peut pas viser un joueur.** `TargetCreature` ne parcourt que les créatures (`Game.cs` 793-825). Taper
   « à travers » un ami casse le bloc derrière lui.
2. **Les projectiles traversent les joueurs** : `Touching` et `Burst` ne regardent que les créatures
   (`Shots.cs` 184-215).
3. **Aucun message « tu es blessé »** ni « untel a encore tant de vie » dans la liste des messages
   (`Protocol.cs` 6-62).
4. **On ne voit pas les autres frapper.** La posture transmise ne dit que : rien, arme bandée ou pavois levé
   (`Session.cs` 13-14). Impossible d'esquiver un coup qu'on ne voit pas venir.
5. **On ignore à quel instant correspond ce qu'on voit.** Les positions n'ont pas d'heure (`Session.cs` 153-158),
   chaque nouvelle efface l'ancienne (`HostSession.cs` 671), et l'image « glisse » à une allure variable. L'hôte ne
   peut donc pas savoir ce que l'attaquant voyait.
6. **Les pertes bloquent tout.** Avec TCP comme avec l'envoi actuel par Epic, un message perdu retient tous les
   suivants. Les positions attendent aussi derrière les morceaux de monde, dans la même file.
7. **Ni accord, ni règle** : aucun réglage PvP dans `WorldOptions.cs`, aucun duel, aucune protection au retour.
8. **Rien pour simuler une mauvaise connexion** dans les tests.

### Ce qui se passerait si on l'ajoutait « vite fait »

L'invité voit l'autre avec trois retards qui s'ajoutent : le trajet, l'attente de la prochaine position (33 ms en
moyenne) et le glissement (environ 83 ms). Puis son coup met un aller à arriver.

Si l'hôte jugeait avec les positions du moment, sans correction, contre un joueur qui court (5,6 blocs par seconde) :

| Latence de l'invité | Retard total (calcul) | Décalage de la cible |
|---|---|---|
| 30 ms | environ 145 ms | 0,8 bloc |
| 100 ms | environ 215 ms | 1,2 bloc |
| 200 ms | environ 315 ms | 1,8 bloc |

Un joueur fait 0,6 bloc de large : l'invité taperait souvent « dans le vide » en visant juste. C'est
l'injustice à corriger.

## 4. La conception proposée

### 4.1 Qui décide de quoi

| Décision | Qui | Pourquoi |
|---|---|---|
| Mon déplacement | Moi (comme aujourd'hui) | Aucun retard ressenti sur ses propres pas. |
| Mon geste d'attaque | Moi, tout de suite à l'écran | L'arme répond au clic. |
| « Le coup touche-t-il ? » | **L'hôte**, selon ce que voyait l'attaquant | Un seul arbitre, la même règle pour tous. |
| « Ai-je paré ? » | **Le défenseur**, selon ce qu'il voyait | Une parade réussie à l'écran compte toujours. |
| Ma vie, mon armure, mon recul | Moi, puis je l'annonce à l'hôte | C'est déjà ainsi, et la mort reste nette. |
| Début, fin et vainqueur d'un duel | L'hôte | Il ne faut qu'une seule réponse. |

En jargon : on fait de la **prédiction côté client** (l'écran montre le geste sans attendre la réponse) ; ici elle
est simple, car le jeu fait déjà confiance à chacun pour ses déplacements.

### 4.2 Voir les autres proprement : l'interpolation

**Interpolation** : montrer les autres avec un petit retard **fixe et connu**, en se déplaçant entre deux positions
vraiment reçues. C'est la méthode classique
([explication en anglais](https://gabrielgambetta.com/entity-interpolation.html)).

- L'hôte met une heure sur chaque position.
- Chacun garde les dernières positions reçues et affiche les autres **100 ms** dans le passé.
- On passe de 15 à **20 positions par seconde** : 100 ms couvrent alors deux envois.
- L'hôte utilise **le même retard de 100 ms** pour voir ses invités.

Le retard moyen reste proche d'aujourd'hui (environ 116 ms), mais il devient régulier et surtout **connu**.
Le mouvement des amis sera plus fluide même sans PvP.

### 4.3 Juger les coups : le retour en arrière

**Compensation de latence** (ou « retour en arrière ») : l'hôte garde les positions des derniers instants. Quand un
coup arrive, il replace la cible là où l'attaquant la voyait, puis juge.
([explication en anglais](https://www.gabrielgambetta.com/lag-compensation.html))

1. L'invité envoie : arme, direction, cible, et **l'heure des positions affichées** sur son écran. Comme cette heure
   vient de l'hôte, inutile de régler les horloges.
2. L'hôte vérifie : duel en cours, temps de recharge, portée, pas de mur, cible proche de la ligne de visée.
3. Il ajoute une petite tolérance (0,3 bloc) et prévient le défenseur.

**Son prix** : le défenseur peut être touché alors qu'il vient de se mettre à l'abri. L'article cité le
reconnaît aussi et juge ce défaut moins pénible que de rater un coup bien visé.

**Sa limite : 250 ms de retour, jamais plus.** Le retour nécessaire vaut « latence + 100 ms » :

| Latence de l'attaquant | Retour voulu | Accordé | Ce qui reste |
|---|---|---|---|
| 30 ms | 130 ms | 130 ms | rien |
| 100 ms | 200 ms | 200 ms | rien |
| 150 ms | 250 ms | 250 ms | rien |
| 200 ms | 300 ms | 250 ms | 0,3 bloc : couvert par la tolérance |
| 300 ms | 400 ms | 250 ms | 0,8 bloc : il doit viser en avant |

Sans plafond, une connexion très mauvaise deviendrait un avantage : on toucherait des gens partis depuis longtemps.

### 4.4 Des règles de jeu qui pardonnent la latence

- **Élan visible.** Entre le clic et le coup : dague 0,15 s, épée 0,25 s, faux 0,35 s, masse 0,5 s. L'annonce du
  geste et le coup suivent le même trajet : ils arrivent avec le même retard, et le défenseur **voit
  l'élan en entier**, quelle que soit sa latence (tant qu'elle est stable). Le quart de seconde de l'épée laisse
  juste le temps de réagir ; c'est surtout la masse qu'on évite « au réflexe ».
- **Parade généreuse.** Le pavois compte s'il est levé au moment du coup, ou l'était dans les 150 ms d'avant.
  Le jugement se fait chez le défenseur : sa latence ne lui coûte rien.
- **Courte invincibilité** : 0,4 s après un coup reçu. Cela évite de perdre toute sa vie d'un bloc quand la
  liaison se bloque puis rattrape son retard.
- **Combats assez longs** : 8 à 15 secondes. Un coup mal jugé ne doit pas décider du duel.
- **Pas de tir instantané à longue portée.** Le jeu n'en a pas : c'est très bien ainsi.
- **Recul modéré**, calculé chez celui qui le reçoit. Le fouet et le harpon, qui tirent la cible, attendront.

**Point de départ pour les dégâts.** On a 20 points de vie, et les armes comptent en « demi-coups » (épée de
lunargent : 10 ; masse : 14). Avec **0,25 point de vie par demi-coup**, l'épée de lunargent retire 2,5 points :
8 coups sans armure. Mais l'équipement complet le plus fort arrête environ 60 % des dégâts : il faudrait 20
coups. Je propose de plafonner l'armure à **40 % entre joueurs** (14 coups). Tout cela se réglera en jouant.

### 4.5 Quelles armes supportent le mieux la latence

| Type | Avec la latence | Verdict |
|---|---|---|
| Masse, faux | Élan long, donc lisible et évitable | **Le mieux** |
| Épée | Bien avec le retour en arrière | **À faire en premier** |
| Pavois | Jugé chez le défenseur | **Excellent** |
| Pot de braise | Lent, touche une zone : la précision compte peu | Bien |
| Arc, fronde, bâton, volant | Il faut viser en avant | Correct, en second |
| Dague (triple dans le dos) | « Dans le dos » dépend de l'écran de chacun | Sans bonus de dos au début |
| Sarbacane (endort 8 s) | Être endormi sans pouvoir réagir est injuste | Remplacer par un ralentissement de 1 s |
| Fouet, harpon | Ils déplacent l'autre : saccades | Plus tard |
| Dons | Ils ne blessent pas | Rien à faire |
| Combat monté | Vitesses de 6 à 19 blocs par seconde | Interdit en duel au début |

**Pour les projectiles**, pas de vrai retour en arrière : la flèche doit être esquivable. L'hôte garde son rôle
actuel, avec trois ajouts :

- le tireur voit partir sa flèche tout de suite ;
- l'hôte fait avancer la flèche d'un invité de son retard, **150 ms au plus** ;
- la zone de touche est un peu élargie.

Il resterait à viser en avant d'environ 0,3 bloc à 100 ms et 0,8 bloc à 200 ms, en plus du temps de vol
normal (calcul, cible qui court). Une cible invitée doit aussi esquiver un peu plus tôt qu'elle ne le voit.

### 4.6 L'avantage de l'hôte

L'hôte n'a pas de trajet à faire. Mais dans un combat hôte contre invité, **le trajet entre les deux est le même
dans les deux sens** : l'invité voit l'hôte en retard, et l'hôte voit l'invité tout autant en retard. Avec la
conception ci-dessus, les coups de chacun mettent aussi le même temps à atteindre l'autre.

| Avantage restant de l'hôte | Remède |
|---|---|
| Ses coups seraient jugés sans délai d'élan | Il passe par **la même fonction** de jugement, avec le même élan. |
| Il verrait les autres plus tôt | Même retard d'affichage de 100 ms. |
| Il esquive mieux les flèches | Projectiles assez lents, avance limitée à 150 ms. |
| Il sait plus vite si son coup a porté | Étincelle immédiate chez tous, vraie confirmation ensuite. |
| Les autres combattants font deux trajets, pas un | Conseiller comme hôte celui qui a la meilleure liaison. |

Pour un duel qui compte, le plus juste est qu'un **troisième joueur héberge**. On pourrait aussi retarder un peu les
coups du mieux relié, mais ce serait punir tout le monde : à garder en réserve.

### 4.7 Ce que chacun vivrait avec l'option B

| | 30 ms | 100 ms | 200 ms |
|---|---|---|---|
| Mon clic | immédiat | immédiat | immédiat |
| Coup bien visé au corps à corps | touche | touche | touche presque toujours |
| Confirmation, contre l'hôte | 0,03 s | 0,1 s | 0,2 s, léger flottement |
| Confirmation, entre deux invités pareils | 0,06 s | 0,2 s | 0,4 s, on le sent |
| « Touché alors que j'étais parti », invité contre hôte | 0,7 bloc | 1,1 bloc | 1,4 bloc |
| La même chose entre deux invités pareils | 0,9 bloc | 1,7 bloc | 2,5 blocs, agaçant |
| Parade au pavois | normale | normale | normale |
| Arc sur une cible qui court | normal | viser un peu devant | difficile |
| Impression générale | comme en local | bon | jouable, préférer masse et pavois |

*Blocs parcourus en courant pendant tout le délai (calcul). En marchant : un quart de moins. À l'arrêt : zéro.*

Au-delà de 250 ms, ou si la liaison saute, le jeu affiche « liaison instable » aux deux joueurs et conseille
de remettre le duel.

## 5. TCP ou UDP ?

- **TCP** : comme une file de courrier numérotée. Si la lettre 5 se perd, les lettres 6 à 20 attendent qu'elle soit
  renvoyée.
- **UDP** : chaque lettre part seule. Si une se perd, tant pis, la suivante est déjà là. Idéal pour des positions, où
  seule la dernière compte.

**Sans perte, UDP n'apporte presque rien.** Avec des pertes, TCP crée des arrêts nets : à 125 ms de latence,
[cet article de référence](https://gafferongames.com/post/udp_vs_tcp/) parle de 200 ms au mieux, parfois
500 ms ou plus. Le retour en arrière ne répare pas ces arrêts.

| Chemin | Ce qu'il faudrait | Coût |
|---|---|---|
| Epic | Le kit installé dans le projet propose déjà l'envoi « non fiable » (`PacketReliability.UnreliableUnordered`). Une position (61 octets) tient largement dans un paquet (1170 au plus). Il faut un numéro d'ordre pour jeter les vieilles positions. | Moyen, environ 200 lignes |
| Adresse directe | Une seconde liaison UDP : vérifier qui parle, passer les pare-feu, revenir à TCP si elle est bloquée. | Élevé, environ 600 lignes et beaucoup d'essais |

L'article déconseille de mélanger TCP et UDP, car ils se gênent. Raison de plus pour ne **pas** commencer
par là : d'abord mesurer. Si les amis jouent surtout par Epic, améliorer Epic suffira peut-être.

Le débit n'est pas un souci à quatre : environ 20 Ko/s à envoyer pour l'hôte. À huit joueurs, environ 100 Ko/s
(calcul à 20 positions par seconde, environ 100 octets par position avec l'emballage).

## 6. La triche, sans en faire trop

Le projet a déjà choisi : « la bande d'amis se fait confiance » (`DECISIONS.md`). Gardons cet esprit.

**L'hôte vérifie** (presque gratuit) : accord des deux joueurs, temps de recharge, portée, murs, arme connue, retour
en arrière limité à 250 ms.

**On ne vérifie pas** : la vie annoncée, l'armure, l'arme réellement dans le sac, la vitesse de déplacement. Un ami qui
modifie son jeu pourrait donc tricher, et l'hôte aussi. Sans classement ni inconnus, c'est acceptable. Pour des
parties publiques, il faudrait tout revoir.

## 7. L'accord des joueurs et la mort

**Désactivé par défaut, partout.** Personne ne doit être frappé sans l'avoir voulu.

| Mode | Comment | Quand |
|---|---|---|
| **Duel** | On vise un ami, on le défie, il accepte. Compte à rebours de 3 s, cercle de 24 blocs. | En premier |
| **Arène** | Un bloc « bannière » délimite une zone ; y entrer demande une confirmation. | Ensuite |
| **Monde PvP** | Réglage du monde, éteint par défaut, annoncé à chaque arrivée. | En dernier, si demandé |

**Fin d'un duel :** le perdant **s'arrête à 1 point de vie**. Pas de mort, pas de sac au sol, pas de
retour au lit. Les deux retrouvent leur vie d'avant. Les flèches et l'usure des armes restent dépensées, sauf si tu
préfères un duel sans aucun coût. Sortir du cercle plus de 3 s, abandonner ou perdre la liaison y met fin ; une
coupure donne un match nul.

**Dans un monde PvP :** suivre d'abord le réglage actuel « le sac tombe à la mort ». Ajouter 5 s de protection
au retour, perdue dès qu'on attaque. Attention : le premier arrivé ramasse le sac, donc PvP et sac au sol ensemble
permettent le vol. Il faut le dire clairement à la création du monde.

**Si l'hôte change pendant un duel :** duel annulé, vie d'avant rendue, positions passées effacées. Les
numéros de joueurs changent alors ; il faut donc reconnaître les duellistes par leur clé d'identité, pas par leur numéro.

**À savoir :** même sans PvP, on peut déjà nuire à un ami avec de la lave ou un trou. Le PvP n'y change rien.

## 8. Tester une mauvaise connexion sur un seul Mac

**Recommandé : un simulateur dans le jeu.** Tous les chemins passent par une même forme de liaison (`ILink`,
`Net/Online/Links.cs`). On ajoute une « fausse mauvaise liaison » qui l'enveloppe et retient les messages. Rien à
installer, et seul le jeu est ralenti.

| Profil | Aller-retour | Gigue | Pertes |
|---|---|---|---|
| Bon | 30 ms | 5 ms | 0 % |
| Moyen | 100 ms | 15 ms | 1 % |
| Mauvais | 200 ms | 40 ms | 3 % |
| Affreux | 300 ms | 80 ms | 5 % |

Pour imiter TCP, une « perte » doit **retenir aussi les messages suivants**, pas les effacer. Pour un futur envoi
non fiable, elle les efface vraiment.

Trois niveaux d'essais :

1. **Tests automatiques** avec une horloge fausse : même cible, même visée, latences différentes. Exemple : contre une
   cible qui court, au moins 95 % des coups bien visés touchent à 30, 100 et 150 ms, et 85 % à 200 ms. Le résultat
   doit être le même quand l'attaquant est l'hôte ou l'invité.
2. **Deux fenêtres du jeu** sur le Mac, dont une ralentie. Les options `--host` et `--join` existent pour les
   captures (`AutoCapture.cs` 8). Il manque un dossier de données séparé : sinon les deux fenêtres partagent la même
   identité, et l'hôte prend l'invité pour un joueur qui revient.
3. **Une vraie partie**, en échangeant les rôles d'hôte et d'invité : si le même joueur gagne seulement quand il
   héberge, il reste un avantage à corriger.

macOS sait aussi ralentir tout le réseau (outil « Network Link Conditioner » d'Apple, commandes `dnctl` et
`pfctl`). Cela touche toute la machine, et certains signalent que les pertes ne marchent pas toujours entre deux
programmes du même Mac. À garder en complément.

## 9. Les trois options

| | A. Duel simple | **B. Duel équitable** | C. Réseau de combat |
|---|---|---|---|
| Contenu | Duel, élan, pavois, corps à corps. L'hôte accepte large (1,5 bloc de marge). | A, avec positions datées, interpolation, retour en arrière, puis projectiles et simulateur. | B, plus envoi non fiable par Epic, puis UDP en adresse directe. |
| Taille (tests compris) | environ 700 lignes | environ 1 700 lignes | environ 2 500 lignes |
| Jouable jusqu'à | 80 à 100 ms | 150 ms équitable, 200 ms jouable | comme B, mais tient avec des pertes |
| Corrige | L'absence de PvP, les coups invisibles | L'injustice due à la latence, presque tout l'avantage de l'hôte | Les arrêts nets dus aux pertes |
| Ne corrige pas | Coups « fantômes », cible rapide, arc | Les arrêts nets, le « touché trop tard » | La distance : 200 ms restent 200 ms |
| Risque | Faible, mais déception probable | Moyen | Élevé (pare-feu, cas rares) |

### Recommandation : B, en commençant par le corps à corps

A laisserait justement le défaut que tu veux éviter. C coûte cher avant de savoir si les pertes sont un vrai
problème chez vous. B se construit par étapes, et la première améliore déjà le jeu à plusieurs, PvP ou non.

## 10. Le plan, étape par étape

Les tailles sont des ordres de grandeur, tests compris.

| N° | Étape | Taille | On sait que c'est réussi quand… |
|---|---|---|---|
| 1 | **Simulateur** de mauvaise liaison et latence affichée à l'écran | 200 lignes | on peut jouer « à 200 ms » sur un seul Mac |
| 2 | **Positions datées et interpolation**, 20 envois par seconde | 250 lignes | les amis bougent sans à-coups à 100 ms |
| 3 | **Voir les autres frapper** : élan et direction du regard | 150 lignes | on devine l'arme et le moment du coup |
| 4 | **Le duel** : défi, accord, cercle, fin à 1 point de vie | 300 lignes | un duel commence et finit toujours proprement |
| 5 | **Les coups** : visée, jugement avec retour en arrière, dégâts, parade, invincibilité | 450 lignes | les tests à 30, 100, 150 et 200 ms passent |
| — | ***Pause : jouer pour de vrai, régler les chiffres*** | | c'est amusant, même pour le moins bien relié |
| 6 | **Projectiles** : arc, fronde, bâton, volant, pot | 350 lignes | l'arc sert à 100 ms sans dominer |
| 7 | **Arène**, puis monde PvP si voulu | 250 lignes | personne n'est jamais frappé sans accord |
| 8 | **Envoi non fiable par Epic**, seulement si les pertes gênent | 200 lignes | 3 % de pertes ne figent plus les amis |
| 9 | **UDP en adresse directe**, seulement si c'est encore utile | 600 lignes | la même chose sans Epic |

Les étapes 1 à 6 font l'option B ; 7 est un supplément ; 8 et 9 font l'option C.

**Trois pièges à éviter :**

- L'hôte coupe un invité qui envoie plus de 200 messages en une seconde (`HostSession.cs` 472). Une rafale après une
  coupure peut s'en approcher : ne pas envoyer 60 positions par seconde.
- Mettre le jugement dans un fichier à part de `Lumera.Core`, qui reçoit l'heure en paramètre. Les vérifications
  seront rapides et sans surprise.
- En duel, le clic gauche arme en main doit frapper, pas creuser.

## 11. Questions pour toi

Les quatre premières changent le plan ; les autres peuvent attendre les essais.

1. **Duel seulement, ou aussi un monde où l'on peut s'attaquer partout ?** *Ma proposition : duel d'abord.*
2. **Vous jouez surtout par Epic, en adresse directe, ou sur le même Wi-Fi ?** Et quelqu'un a-t-il souvent des
   coupures ? *Cela décide des étapes 8 et 9.*
3. **Le perdant risque-t-il quelque chose ?** *Ma proposition : rien en duel.*
4. **Un contre un, ou aussi des équipes ?** *Ma proposition : un contre un, mais prévoir les équipes dans le code.*
5. **L'équipement doit-il compter ?** Avantage limité, ou duel à armes égales prêtées ? *Ma proposition : il
   compte, armure plafonnée à 40 %.*
6. **Combats courts et nerveux, ou plus longs ?** *Ma proposition : 8 à 15 secondes.*
7. **Montures et fée-dragon en duel ?** *Ma proposition : non au début.*

## Sources

- [Interpolation des autres joueurs](https://gabrielgambetta.com/entity-interpolation.html) et
  [compensation de latence](https://www.gabrielgambetta.com/lag-compensation.html), Gabriel Gambetta (en anglais).
- [Compensation de latence dans les jeux de Valve](https://developer.valvesoftware.com/wiki/Lag_Compensation) : même
  principe. Leur réglage classique d'affichage est aussi de 100 ms ; leur historique va jusqu'à 1 seconde. Lu dans
  les résultats de recherche seulement, pas la page entière.
- [UDP contre TCP](https://gafferongames.com/post/udp_vs_tcp/), Glenn Fiedler (en anglais).
- Envoi non fiable et taille des paquets d'Epic : lus dans le kit installé dans `lib/eos`.

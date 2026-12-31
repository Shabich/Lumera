# Plan de Lumera

## Organisation du code

| Dossier | Contenu |
|---|---|
| `src/Lumera.Core/` | Toute la logique du jeu en C# pur, sans Godot : monde, génération, sauvegarde, puis fusion et réseau. Testable seul. |
| `tests/Lumera.Tests/` | Tests automatiques de `Lumera.Core`. |
| `game/` | Projet Godot 4.7 : affichage, commandes, interface. Il utilise `Lumera.Core`. |
| `gallery/` | Galerie web locale (http://localhost) pour voir et commenter ce qui est créé. |
| `tools/` | Scripts : lancer, tester, exporter, publier. |

## Étapes

- [x] 1. Projet qui se lance, avec tests automatiques → version 0.0.1
- [ ] 2. Chunks, génération par graine identique sur les trois systèmes, déplacement, casser et poser
      (fait ; reste à essayer au clavier et à la souris)
- [x] 3. Sauvegarde et rechargement (seuls les chunks modifiés)
- [x] 4. Multijoueur local puis par adresse IP → version 0.1.0
      (essayé sur un seul Mac ; reste à essayer entre deux ordinateurs)
- [x] 5. Fusion des mondes → 0.2.0 (la protection des objets viendra avec eux, étape 6)
- [x] 6. Récolte, inventaire, établi, construction, culture → 0.5.0
      (clics à essayer à la main ; élevage avec les créatures, étape 9)
- [x] 7. Amis et invitations avec Epic (à essayer à deux, voir `A_FAIRE.md`)
- [ ] 8. Reliefs, îles, lumières, effets, carte
      (fait : carte, pluie, sous l'eau, biomes Clairières, Jungle, Canyons, Pics de Brume, Lacs Miroirs,
      Profondeurs ; contenu des îles flottantes fait ; à juger en jouant)
- [ ] 9. Montures, magie, créatures, survie
      (fait : fée-dragon, drake, basilic, orque, dragon carmin, 3 dons, trajets sur cerf et baleine ; faits : motifs du lien (pas encore vus par les amis) ; fait : rattrapage en chute, force du lien au profil)
- [ ] 10. Villages, coopération, boss
      (fait : village kitsa ; fait : Nélis, Orunes, Aïrans, ruines ; trois lieux rares de plus ; boss mis de côté à la demande)
- [ ] 11. Sons, finitions, mises à jour, exports
      (fait : sons, mises à jour signées, exports ; faites : cinématiques ; reste : visage de Lumera (essai à juger), finitions)

Une étape n'est cochée que si ses tests passent et que le jeu se lance sans erreur.
La galerie commence dès l'étape 1 et grandit avec le jeu.

## Architecture (demande du 2026-12-29)
1. [fait] Catalogue de construction : 920 blocs.
2. [fait] Refaits avec eux : villages Kitsa, Nélis, Orunes, Aïrans ; ruines ; lieux rares.
3. Puis le jeu en équipe (à partir du 2026-12-30, avec l'utilisateur).

## Demandes du 2026-12-29 (après un essai : « c'est magnifique, continue comme ça »)
1. [x] Blocs vivants : le coffre s'ouvre vraiment ; portes qui pivotent ; et de même pour ce qui s'y prête
      (volets, fours qui s'allument, lit, lanternes…).
      Fait : coffre, portes, trappes, volets, portillons, four allumé, lanternes et lampes qu'on éteint et rallume,
      feu de camp (flammes qui dansent) et braseros, couvercle du tonneau, lit où l'on s'allonge.
      (à juger en jouant)
2. [x] (soleil, ombres portées réglables, ombres de nuages, reflets sur l'eau, halo) Shaders pour un rendu plus réaliste (lumière, eau, feuillage qui bouge, brume, reflets).
3. [x] Vrais nuages en volume, qui s'entremêlent aux îles volantes.
4. [x] (forêts, jungle, pins des brumes ; à juger en jouant) **Priorité** — Arbres : bien plus grands et détaillés (les îles volantes, jugées magnifiques, donnent le niveau
      à atteindre partout). Hauteurs différentes, plusieurs espèces cohérentes par région, racines, branches,
      feuillages étagés, sous-bois généreux.

## Demandes du 2026-12-29, après-midi : rendre le jeu jouable
5. [x] Voir ses mains (et l'objet tenu), avec des gestes pour frapper, poser, manger. Style proche des jeux de blocs, mais à nous.
6. [x] Interfaces belles et qui s'adaptent à la taille de la fenêtre : inventaire, coffre, établi, four, barre rapide.
7. [x] Menus améliorés (accueil, pause, réglages).
8. [ ] Finir les points 1 et 2 (point 1 fait ; restent les shaders renforcés).
9. [x] Canyons, lacs, océans et reliefs au niveau de détail des îles volantes (nouveaux mondes ; à juger en jouant).
10. [x] Une belle capture de chaque paysage, à voir sans ouvrir le jeu, et tenue à jour à chaque changement.

## Demandes du 2026-12-29, soir : le jeu complet
11. [x] Créer un monde : nom, graine, survie ou créatif. (à essayer en jouant)
12. [x] Affiner la génération (relief, forêts, constructions, îles, grottes).
13. [x] Choisir les créatures présentes dans le monde et leur quantité.
14. [x] Voir ses amis (écran « Amis », touche Tab en jeu). (à essayer à deux)
15. [x] Gérer son apparence (écran « Mon apparence »). (à essayer en jouant)
Et en continu : logique, viabilité, optimisation, menus, shaders (les visuels sont à l'autre session).

## Avis sur les vues (2026-12-29)

- [x] Ciel : changer la planète, sur toutes les vues (elle ne plaît pas).
- [x] Feuillages : nouvelles textures de feuilles (lacs, forêts).
- [x] Arbres bien plus détaillés (grandes forêts, crépuscule), couleurs mieux accordées au soir.
- [x] Hauteurs variées : cimes, et relief des nouveaux mondes.
- [x] Arbre-Monde : à refaire, aussi détaillé que l'image de référence.
- [x] Fonds marins : écosystème vivant (bancs de poissons, prédateurs qui chassent, crabes qui marchent).
- [x] Village Orune : architecture à refaire, couleurs contrastées.
- [x] Ruine des Veilleurs : à refaire, détaillée.

## Demandes du 2026-12-30

- [x] Navires en mer : marchands, pêcheurs, pirates qui pillent et attaquent. (à voir en jeu)

## Demandes du 2026-12-30, en autonomie
1. [x] **Priorité** — Images par seconde : au-dessus de 80 en plein écran avec ombres (à confirmer en jouant).
2. [x] Les navires naviguent : ils avancent sur l'eau.
3. [x] Coups ressentis : recul, bruit, éclat à l'écran pour les dégâts reçus et donnés.
4. [x] Fissures progressives sur le bloc qu'on casse.
5. [x] Consommables : la main bouge, un bruit.
6. [x] Une animation d'attaque propre à chaque monstre.
7. [x] Menus et interfaces plus travaillés (à essayer au clic).

## Faces des blocs (demande du 2026-12-29)

- [x] Coffre et four : serrure et gueule seulement devant, tournés vers le joueur qui pose.
- [x] Passer en revue les blocs qui ont un avant : bibliothèques, stèles, appliques, chaises et bancs se
      tournaient déjà bien ; établi, tonneau et portes sont pareils de tous les côtés.

## Nuit du 2026-12-30 : réparti entre assistants Sonnet

- Coups ressentis, fissures sur les blocs, animation des consommables (branche `nuit/ressenti`).
- Navires qui naviguent (branche `nuit/navires`).
- Menus et interfaces plus travaillés (branche `nuit/menus`).
- Animations d'attaque par monstre : faites (autre Claude).
- Coordination, relecture, mesures en plein écran (`--plein=0`) et suite de l'optimisation : session principale.
- Plante-mâchoire géante en volume, qui bouge et claque : faite (30/12), à essayer en jeu.
- (fait, à essayer) Carte-boussole (demande du 30/12) : poser un repère nommé, le choisir sur la carte, et la mini-carte indique la direction, comme un petit GPS.
- Onglet « Monuments » dans la galerie : toutes les constructions, tailles, fréquence par biome, triées par biome (30/12).
- Sanctuaires de Yshael, Oumé et Séïl avec leurs enchantements (30/12).

## Demandes du 30/12 : à faire en autonomie (avec des assistants Sonnet, « le jeu est à toi »)

Vague 1
- Créatures frappées : recul comme le joueur, bruit ; à la mort elles restent visibles (animation de mort fluide).
- Chat texte : touche Entrée, fond transparent, en bas à gauche, entre joueurs.
- Minerais : bien enfouis dans le sol, en strates selon la profondeur ; le vérifier.
- Musiques de fond plus construites ; meilleurs bruits des créatures.

Vague 2
- Nouvelles armes inventées (au-delà des épées de base).
- Objets indispensables : seau, lit (dormir), autres accessoires et blocs manquants (des dizaines).

Vague 3
- Tester chaque créature une à une : interactions, attaques, projectiles.
- Jouer le jeu moi-même : objets, blocs interactifs, corriger ce qui cloche.

Toujours au plan : carte-boussole (repères nommés), et toute idée utile (initiatives permises).
- Biome des fonds marins (demande du 30/12) : tunnels d'air, créatures du fond, épaves de bateaux… « soit super créatif ». Précision : épaves partout ; le biome seulement dans les abysses (eau très profonde), avec plus d'espèces abyssales.

## Demandes à faire (30/12, soir)

- [x] Lit d'au moins 2 blocs de long ; on s'allonge dedans pour dormir ; à plusieurs, le jour ne se lève que quand tout le monde dort.
- [x] Option à la création du monde : en survie, à la mort, les affaires tombent au sol.
- [x] Objets au sol : ils restent 15 minutes puis disparaissent (les affaires perdues à la mort aussi, avec l'option ci-dessus).
- [x] Tortue géante : corriger son volume (elle peut rester coincée dans un arbre) et pouvoir monter dessus.
- [x] Créatures plus résistantes, avec des points de vie cohérents selon l'espèce.
- [x] Barre d'expérience : minerais minés, monstres tués, succès. Gardée dans le profil du joueur, quel que soit le monde.
- [x] Porte et bâton d'éclats : c'étaient les essais qui se trompaient ; le jeu est bon.

## Demandes du 31/12 (géants, créatures, Nains)

- [x] Marcher sur la tortue géante et sur le golem-montagne (golem colossal).
- [x] Toutes les créatures prévues présentes dans le jeu : cinq boss et quatre légendaires.
- [x] Biome des Nains sous terre : blocs, ambiance, mine, chariots, rails, marchandage, monuments.
- [ ] À essayer en jouant, et à deux pour la monte des légendaires.

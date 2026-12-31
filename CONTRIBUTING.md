# Contribuer à Lumera

Merci de t'intéresser au jeu. Les contributions en français sont les bienvenues.

> **À savoir avant de proposer du code :** lis la [licence](LICENSE.md). Le code est visible par tous, mais le
> projet se développe ici : une copie (*fork*) sert à proposer des changements, pas à faire son jeu à part.

## Comment proposer un changement

1. Choisis une [issue](https://github.com/Shabich/Lumera/issues) ou ouvres-en une pour décrire ton idée.
2. Fais une copie du dépôt (*fork*) et crée une branche : `git switch -c mon-changement`.
3. Change une seule chose à la fois, avec des commits courts en français.
4. Vérifie que `dotnet test` réussit et que `cd game && dotnet build` ne donne ni erreur ni avertissement.
5. Ouvre une *pull request* : ce que ça change, comment tu l'as essayé, ce que tu n'as pas pu essayer.

Personne ne pousse directement sur `main` : chaque demande est relue, et seuls Shabich et les personnes désignées
dans [CODEOWNERS](.github/CODEOWNERS) peuvent l'accepter.

## Règles du code

- La logique va dans `src/Lumera.Core` (C# pur, testable) ; l'affichage et les commandes dans `game/`.
- Tout changement de logique a son test dans `tests/Lumera.Tests`.
- Le même monde doit sortir de la même graine sur les trois systèmes. Ne change pas la génération des
  mondes existants : ajoute une nouvelle version de relief.
- Ce qui arrive du réseau est vérifié avant d'être utilisé.
- Si tu changes un message réseau, dis-le : la version du jeu doit monter.

## Règles des ressources

- Uniquement des images, sons et modèles **créés pour le jeu** ou sous licence libre, notés dans
  [CREDITS.md](CREDITS.md). Rien de repris d'un autre jeu.
- Style : des volumes cubiques et des textures en pixels ; des visages adultes et sobres.

## Ce qui ne va jamais dans le dépôt

Clés, mots de passe, adresses IP, données personnelles, sauvegardes de mondes, SDK d'Epic.

## Se conduire

Sois respectueux et patient. Les messages insultants ou discriminatoires sont supprimés.

## Signaler une faille de sécurité

N'ouvre pas d'issue publique : utilise *Security → Report a vulnerability* sur GitHub.

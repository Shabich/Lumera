<p align="center"><img src="docs/img/icone.png" width="120" alt="Icône de Lumera : un colibri-prisme"></p>

# Lumera

Un jeu de blocs coopératif dans un monde de lumière et d'îles volantes, jusqu'à huit joueurs.
*A cooperative voxel game (Godot 4 + C#), in French. No server: every player keeps a copy of the world.*

**[Télécharger le jeu](https://shabich.github.io/Lumera/)** (macOS, Windows, Linux) · gratuit, en cours de développement

![L'Arbre-Monde](docs/img/arbre-monde.jpg)

## Ce qui fait Lumera

- **Pas de serveur à louer.** Chacun garde sa copie du monde et n'importe lequel peut l'héberger.
- **La partie continue** quand l'hôte s'en va : un autre joueur prend le relais.
- **Les copies se réconcilient** toutes seules, chunk par chunk.
- Des créatures à apprivoiser et à monter, des peuples, des sanctuaires, des abysses.

## Construire le jeu depuis les sources

Il faut [Godot 4.7.2 **.NET**](https://godotengine.org/download/archive/4.7.2-stable/) et le
[SDK .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0).

```sh
git clone https://github.com/Shabich/Lumera.git
cd Lumera
dotnet test                      # les tests
cd game && dotnet build          # le jeu
godot --path .                   # le lancer (l'exécutable Godot .NET)
```

Le jeu par Internet utilise Epic Online Services : sans son SDK ni ses clés (qui ne sont pas dans le
dépôt), tout se construit et se joue quand même, en solo ou par adresse.

## Lire la suite

| Fichier | Contenu |
|---|---|
| [LISEZMOI.md](LISEZMOI.md) | Comment jouer : commandes, fabrication, créatures, amis |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Proposer une amélioration |
| [PLAN.md](PLAN.md) | Organisation du code et avancement |
| [JOURNAL.md](JOURNAL.md) / [DECISIONS.md](DECISIONS.md) | Ce qui a été fait et pourquoi |
| [UNIVERS.md](UNIVERS.md) / [BESTIAIRE.md](BESTIAIRE.md) / [CATALOGUE.md](CATALOGUE.md) | Le monde, les créatures, les blocs |
| [CREDITS.md](CREDITS.md) | Origine des ressources |

Les idées et les bogues sont dans les [issues](https://github.com/Shabich/Lumera/issues).

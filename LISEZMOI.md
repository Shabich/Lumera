# Lumera

Un jeu de blocs à partager entre amis, dans un monde de lumière. **Version 0.0.1 : tout début.**

## Lancer le jeu

Télécharge la version de ton système dans les *Releases* du dépôt, décompresse-la, puis :

- **macOS** : ouvre `Lumera.app`. L'application n'est pas signée par Apple, macOS la bloque la
  première fois. Va dans *Réglages Système → Confidentialité et sécurité* et clique sur
  *Ouvrir quand même*.
- **Windows** : garde tous les fichiers dans le même dossier et lance `Lumera.exe`.
  Si SmartScreen s'affiche : *Informations complémentaires → Exécuter quand même*.
- **Linux** : garde tous les fichiers dans le même dossier, puis `chmod +x Lumera.x86_64 && ./Lumera.x86_64`.

## Commandes

| Touche | Action |
|---|---|
| Z Q S D | avancer |
| Espace / Maj | sauter / courir |
| Clic gauche / droit | casser / poser |
| Molette ou 1-9 | choisir le bloc |
| F (puis C pour descendre) | voler |
| F3 / F11 | informations / plein écran |
| Échap | menu |

## Ce qui marche
- Un monde généré à partir d'une graine : collines, mer, arbres, grottes, îles flottantes.
- Casser, poser, cycle jour et nuit, plantes qui brillent.
- Sauvegarde automatique et à la fermeture.

## Ce qui ne marche pas encore
- **Jouer à plusieurs**, amis, fusion des mondes.
- Inventaire, fabrication, culture, faim, créatures, magie, montures, villages, sons.
- Mise à jour automatique : pour l'instant, télécharge la nouvelle version à la main.
- Les grottes ne sont pas sombres.
- Problème vu une fois et pas encore expliqué : le décor lointain affiché de façon incomplète.

## Pour développer
- Il faut Godot 4.7 version **.NET** et le SDK .NET.
- `tools/lancer.sh` lance le jeu, `dotnet test` les tests, `tools/exporter.sh` fabrique les trois versions.
- `tools/galerie.sh` ouvre la galerie sur http://127.0.0.1:5080 (visible seulement depuis cet ordinateur).

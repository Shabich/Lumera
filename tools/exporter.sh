#!/bin/sh
# Lance les tests puis fabrique les versions macOS, Windows et Linux dans build/.
set -e
cd "$(dirname "$0")/.."
GODOT="${GODOT:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
dotnet test Lumera.sln
# repartir de zéro : d'anciens fichiers pourraient garder des chemins de cet ordinateur
rm -rf build game/.godot/mono/temp src/*/bin src/*/obj
mkdir -p build/macos build/windows build/linux build/dist
(cd game && dotnet build Lumera.csproj)
"$GODOT" --headless --path game --import
"$GODOT" --headless --path game --export-release macOS ../build/macos/Lumera.zip
"$GODOT" --headless --path game --export-release Windows ../build/windows/Lumera.exe
"$GODOT" --headless --path game --export-release Linux ../build/linux/Lumera.x86_64
cp build/macos/Lumera.zip build/dist/Lumera-macOS.zip
(cd build/windows && zip -qr ../dist/Lumera-Windows.zip .)
(cd build/linux && zip -qr ../dist/Lumera-Linux.zip .)
# le jeu par Internet : sa bibliothèque et ses clés doivent être dans chaque version (aucune valeur affichée)
if [ -d lib/eos/SDK ] && [ -f config/epic.json ] && grep -q '<LumeraEpicInReleases>true<' Directory.Build.props; then
  for z in build/dist/*.zip; do python3 -I tools/verifier_epic.py "$z" config/epic.json; done
else
  echo "ATTENTION : ces versions n'auront PAS le jeu par Internet (SDK, config/epic.json ou interrupteur absent)."
fi
# refuse de continuer si un fichier à publier contient le nom de l'utilisateur
for z in build/dist/*.zip; do
  d=$(mktemp -d)
  unzip -qq "$z" -d "$d"
  if LC_ALL=C grep -rlaF -e "$HOME" "$d"; then echo "ERREUR : chemin personnel dans $z"; exit 1; fi
  rm -rf "$d"
done
# liste signée des archives : le jeu n'installe que ce qui vient de la clé de l'auteur
# (la signature réécrit aussi chaque zip en blocs indépendants : le jeu ne télécharge que ce qui a changé)
if [ -f "$HOME/.lumera/release-key.pem" ]; then
  dotnet run --project tools/Signer -- sign build/dist
else
  echo "Pas de clé de signature : ces versions ne seront pas proposées en mise à jour."
fi
ls -l build/dist

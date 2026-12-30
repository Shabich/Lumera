#!/bin/sh
# Refait la vidéo de fond de la page de téléchargement (docs/fond.mp4). Des fenêtres de jeu s'ouvrent.
set -e
cd "$(dirname "$0")/.."
GODOT="${GODOT:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
TMP="$(mktemp -d)"
(cd game && dotnet build Lumera.csproj >/dev/null)
n=0
set --
# position | cap | heure | distance d'affichage (graine 1) | vol à dos de monture (voir GameFilm.cs :
#   Monture:Escorte+Escorte:angleDébut:angleFin:distance:hauteur:vitesse:marge au-dessus du sol)
# ESSAI=1 ne prend qu'une photo par scène, dans le dossier affiché à la fin.
while IFS='|' read -r at yaw time radius plan; do
  n=$((n+1)); mkdir "$TMP/$n"
  while ps ax -o command | grep -E 'Godot.*--path|Lumera.app/Contents' | grep -v -e '--capture' -e '--essais' -e grep >/dev/null; do sleep 30; done
  if [ -n "$ESSAI" ]; then film=; else film="--film=$TMP/$n --images=135"; fi
  "$GODOT" --path game --windowed --resolution 1920x1080 --fixed-fps 30 -- --capture="$TMP/$n.png" $film \
    --world="film-tmp-$n-$$" --seed=1 --photo=1 --at="$at" --yaw="$yaw" --time="$time" --radius="$radius" --wait=12 \
    --vol="$plan" </dev/null >"$TMP/$n.log" 2>&1 || true
  rm -rf "$HOME/Library/Application Support/Lumera/worlds/film-tmp-$n-$$"
  [ -n "$ESSAI" ] && { echo "scène $n"; continue; }
  echo "scène $n : $(ls "$TMP/$n" | wc -l | tr -d ' ') images"
  set -- "$@" "$TMP/$n"
done <<'LIST'
1360.5,250,-1007.5|0|0.33|14|FeeDragon:FeeDragon+FeeDragon+ColibriPrisme:1.9:1.1:12:3:9:14
1600.5,262,1648.5|4.712|0.33|12|LionAile:FeeDragon+AigleTonnerre+AigleTonnerre:-1.8:-0.8:8:2:9:36
3383.5,278,3383.5|5.498|0.33|12|AigleTonnerre:Dragon+FeeDragon+PapillonVitrail:0.3:1.4:12:3:9:40
440.5,262,599.5|2.749|0.33|14|RaieNuages:RaieNuages+RaieNuages+FeeDragon:2.5:1.7:12:3.5:8:14
216.5,226,456.5|3.534|0.33|14|FeeDragon:Dragon+LionAile+RaieNuages:-2.6:-1.7:14:3:10:14
-182.5,214,236.5|2.607|0.73|14|FeeDragon:FeeDragon+RaieNuages+Dragon:1.2:0.4:13:2:9:14
168.5,150,64.5|0|0.34|10|RaieManteau:RaieManteau+DauphinComete+TortueMarine:1.6:0.7:5:1.4:5:8
LIST
[ -n "$ESSAI" ] && { echo "$TMP"; exit 0; }

swiftc -O tools/video.swift -o "$TMP/video" 2>/dev/null
"$TMP/video" docs/fond.mp4 "$@"
rm -f docs/fond.mp4.sb-*
# Les images sont gardées si on le demande, pour les vérifier.
[ -n "$GARDER" ] && { echo "$TMP"; exit 0; }
rm -rf "$TMP"

#!/bin/sh
# Refait la vidéo de fond de la page de téléchargement (docs/fond.mp4). Des fenêtres de jeu s'ouvrent.
set -e
cd "$(dirname "$0")/.."
GODOT="${GODOT:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
TMP="$(mktemp -d)"
(cd game && dotnet build Lumera.csproj >/dev/null)
n=0
set --
# position | cap | inclinaison | heure | distance d'affichage (graine 1)
while IFS='|' read -r at yaw pitch time radius; do
  n=$((n+1)); mkdir "$TMP/$n"
  while ps ax -o command | grep -E 'Godot.*--path' | grep -v -e '--capture' -e '--essais' -e grep >/dev/null; do sleep 30; done
  "$GODOT" --path game --windowed --resolution 1920x1080 --fixed-fps 30 -- --capture="$TMP/$n.png" --film="$TMP/$n" --images=135 \
    --world="film-tmp-$n-$$" --seed=1 --photo=1 --at="$at" --yaw="$yaw" --pitch="$pitch" --time="$time" --radius="$radius" --wait=12 \
    </dev/null >"$TMP/$n.log" 2>&1 || true
  rm -rf "$HOME/Library/Application Support/Lumera/worlds/film-tmp-$n-$$"
  echo "scène $n : $(ls "$TMP/$n" | wc -l | tr -d ' ') images"
  set -- "$@" "$TMP/$n"
done <<'LIST'
390,300,800|3.14|0|0.4|20
168.5,145,64.5|0|-0.35|0.34|10
3383.5,249,3383.5|5.498|-0.28|0.33|12
109.5,158,141.5|5.105|-0.35|0.34|10
440.5,261,599.5|2.749|-0.28|0.33|14
216.5,217,456.5|3.534|-0.5|0.33|14
-261.5,226,-1437.5|3.534|-0.22|0.73|12
LIST
swiftc -O tools/video.swift -o "$TMP/video" 2>/dev/null
"$TMP/video" docs/fond.mp4 "$@"
rm -f docs/fond.mp4.sb-*
# Les images sont gardées si on le demande, pour les vérifier.
[ -n "$GARDER" ] && { echo "$TMP"; exit 0; }
rm -rf "$TMP"

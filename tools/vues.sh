#!/bin/sh
# Reprend les photos des paysages (dossier vues/). Une fenêtre s'ouvre pour chacune : ne pas jouer en même temps.
# Usage : ./tools/vues.sh            toutes les vues
#         ./tools/vues.sh jungle     seulement celles dont le nom contient « jungle »
set -e
cd "$(dirname "$0")/.."
GODOT="${GODOT:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
TMP="$(mktemp -d)"
(cd game && dotnet build Lumera.csproj >/dev/null)
# nom | position | cap | inclinaison | heure | distance d'affichage (facultatif)
while IFS='|' read -r name at yaw pitch time radius; do
  case "$name" in *"${1:-}"*) ;; *) continue ;; esac
  "$GODOT" --path game --windowed --resolution 1600x900 -- --capture="$TMP/$name.png" --world="vue-tmp-$name-$$" \
    --seed=1 --photo=1 --at="$at" --yaw="$yaw" --pitch="$pitch" --time="$time" --radius="${radius:-10}" --wait=18 $( [ "$name" = fonds-marins ] && echo --banc=1 ) $( [ "$name" = baleine-celeste ] && echo --baleine=1 ) \
    $( case "$name" in (navire-marchand) echo "--navire=24 --genre=Marchand";; (navire-pirate) echo "--navire=24 --genre=Pirate";; (barque-de-peche) echo "--navire=14 --genre=Peche";; esac ) </dev/null >/dev/null 2>&1 || true
  if [ -f "$TMP/$name.png" ]; then
    sips -s format jpeg -s formatOptions 82 "$TMP/$name.png" --out "vues/$name.jpg" >/dev/null
    echo "ok   $name"
  else
    echo "raté $name"
  fi
  # Le monde provisoire créé pour la photo.
  rm -rf "$HOME/Library/Application Support/Lumera/worlds/vue-tmp-$name-$$"
done <<'LIST'
baleine-celeste|312,300,330|0.3|-0.16|0.4
clairieres|-312,206,-470|0|0.02|0.36
grandes-forets|312,232,330|0|-0.3|0.33
jungle|920,222,425|0.15|-0.05|0.38
pics-de-brume|500,252,330|0|-0.06|0.34
canyons|92,212,472|3.14|-0.35|0.4
lacs-miroirs|-895,204,60|0|-0.16|0.3
ocean|44,206,80|0.3|-0.12|0.4
fonds-marins|-185,184,-49|0.6|-0.16|0.4
iles-volantes|-18,385,55|0|-0.03|0.35
crepuscule|312,232,330|1.2|-0.12|0.735
nuit-en-foret|-312,206,-470|0.4|0.08|0.02
village-orune|428,252,-371|-0.785|-0.62|0.36
ruine-des-veilleurs|72,222,376|0.45|0.0|0.36
arbre-monde|390,300,800|3.14|0|0.4|24
navire-marchand|50,202,-72|0.7|-0.14|0.36
navire-pirate|-257,202,256|0.7|-0.14|0.36
barque-de-peche|-73,200,133|0.7|-0.2|0.36
profondeurs|226,102,602|0|-0.05|0.5
LIST
rm -rf "$TMP"

#!/bin/sh
# Reprend les photos des vues (dossier vues/). Une fenêtre s'ouvre pour chacune ; si une partie est en cours,
# le script attend qu'elle soit fermée.
# Usage : ./tools/vues.sh            toutes les vues
#         ./tools/vues.sh jungle     seulement celles dont le nom contient « jungle »
#         ./tools/vues.sh jungle canyons     celles dont le nom contient l'un des mots
# Les titres, les textes et la rubrique de chaque photo sont dans vues/vues.json.
set -e
cd "$(dirname "$0")/.."
GODOT="${GODOT:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
TMP="$(mktemp -d)"
mkdir -p vues
(cd game && dotnet build Lumera.csproj >/dev/null)

playing() {
  ps ax -o command | grep -E 'Godot.*--path' | grep -v -e '--capture' -e '--essais' -e grep >/dev/null
}

# nom | position | cap | inclinaison | heure | distance d'affichage | options en plus
# Toutes les positions sont celles de la graine 1, au relief des nouveaux mondes.
while IFS='|' read -r name at yaw pitch time radius extra; do
  if [ $# -gt 0 ]; then
    keep=
    for word; do case "$name" in *"$word"*) keep=1 ;; esac; done
    [ -n "$keep" ] || continue
  fi
  while playing; do sleep 30; done
  # $extra n'est pas entre guillemets : chaque option doit rester un mot à part.
  "$GODOT" --path game --windowed --resolution 1600x900 -- --capture="$TMP/$name.png" --world="vue-tmp-$name-$$" \
    --seed=1 --photo=1 --at="$at" --yaw="$yaw" --pitch="$pitch" --time="$time" --radius="${radius:-10}" --wait=12 \
    $extra </dev/null >/dev/null 2>&1 || true
  if [ -f "$TMP/$name.png" ]; then
    sips -s format jpeg -s formatOptions 82 "$TMP/$name.png" --out "vues/$name.jpg" >/dev/null
    echo "ok   $name"
  else
    echo "raté $name"
  fi
  # Le monde provisoire créé pour la photo.
  rm -rf "$HOME/Library/Application Support/Lumera/worlds/vue-tmp-$name-$$"
done <<'LIST'
prairie-vue|1360.5,262,-1007.5|0|-0.28|0.33|14|
clairieres|-767.5,214,-1466.5|0.785|0.02|0.36|12|
prairie-detail|-540.5,206,-195.5|0.759|-0.389|0.34|10|
prairie-soir|-559.5,208,-254.5|0.785|-0.08|0.73|14|
prairie-nuit|1360.5,242,-991.5|0|0.06|0.02|10|
grandes-forets|1600.5,231,1648.5|4.712|-0.28|0.33|12|
foret-sol|1284.5,231,-1750.5|5.105|0.02|0.36|12|
foret-detail|-240.5,206.5,-1434.5|-1.365|-0.381|0.34|10|
crepuscule|-261.5,211,-1437.5|3.534|-0.08|0.73|12|
nuit-en-foret|1608.5,206,1632.5|2.356|0.06|0.02|10|
jungle|3383.5,249,3383.5|5.498|-0.28|0.33|12|
jungle-sol|-2262.5,208,4408.5|5.498|0.02|0.36|12|
jungle-detail|3363.5,213.5,3370.5|-1.797|-0.226|0.34|10|
jungle-soir|3383.5,219,3367.5|1.963|-0.08|0.73|12|
jungle-nuit|3369.5,215,3363.5|3.142|0.06|0.02|10|
pics-de-brume|440.5,261,599.5|2.749|-0.28|0.33|14|
brume-sol|-618.5,247,1593.5|1.178|0.02|0.36|12|
brume-detail|-267.5,269.227,1843.5|2.356|-0.613|0.34|10|
brume-soir|-221.5,234,1830.5|1.571|-0.08|0.73|14|
brume-nuit|448.5,220,623.5|4.32|0.06|0.02|10|
canyons|216.5,217,456.5|3.534|-0.28|0.33|14|
canyon-detail|94.5,198.5,610.5|-0.849|-0.66|0.34|10|
canyon-soir|93.5,218,584.5|5.105|-0.08|0.73|14|
canyon-nuit|160.5,206,434.5|1.963|0.06|0.02|10|
lacs-miroirs|1304.5,210,871.5|4.32|-0.28|0.33|12|
lac-rive|524.5,193,1556.5|2.356|0.02|0.36|12|
lac-soir|1304.5,199,871.5|5.105|-0.08|0.73|12|
lac-nuit|1320.5,195,863.5|2.356|0.06|0.02|10|
lac-detail|1340.5,196,852.5|-2.912|-0.382|0.34|10|
canyon-sol|216.5,197,448.5|3.534|0.18|0.36|12|
ocean|-162.5,214.8,281.5|1.035|-0.327|0.33|14|
ocean-soir|-182.5,203.8,236.5|2.607|-0.092|0.73|14|
ocean-large|-87.5,194,168.5|4.712|0|0.3|14|
ocean-nuit|78.5,197,78.5|0.785|-0.02|0.02|12|
fonds-marins|-185,184,-49|0.6|-0.16|0.4|10|--banc=1
corail-vue|168.5,145,64.5|0|-0.35|0.34|10|
corail-fond|-123.5,122,17.5|0.393|0.05|0.36|10|
corail-detail|162.5,121.144,-234.5|2.624|-0.534|0.34|10|
corail-soir|880.5,121,-1046.5|5.89|-0.15|0.71|10|
corail-remontee|160.5,133,56.5|0|0.55|0.36|10|
varech-vue|109.5,158,141.5|5.105|-0.35|0.34|10|
varech-fond|-131.5,121,-384.5|4.712|0.05|0.36|10|
varech-soir|2973.5,132,937.5|3.142|-0.15|0.71|10|
varech-remontee|141.5,148,133.5|2.356|0.55|0.36|10|
coquilles-vue|2056.5,119,168.5|1.178|-0.35|0.34|10|
coquilles-fond|2040.5,110,192.5|4.712|0.05|0.36|10|
coquilles-detail|2026.5,113.5,172.5|-0|-0.494|0.34|10|
coquilles-soir|2056.5,114,200.5|1.178|-0.15|0.71|10|
coquilles-remontee|2016.5,111,184.5|4.712|0.55|0.36|10|
jardins-vue|-5.5,119,-564.5|4.32|-0.35|0.34|10|
jardins-fond|1408.5,135,176.5|4.712|0.05|0.36|10|
jardins-soir|208.5,145,3064.5|3.534|-0.15|0.71|10|
jardins-remontee|2.5,111,-564.5|4.32|0.55|0.36|10|
fosse-vue|-25.5,119,22.5|5.89|-0.35|0.34|10|
fosse-soir|-34.5,116,-579.5|0.393|-0.15|0.71|10|
varech-detail|104.5,153.907,140.5|0.288|-0.431|0.34|10|
jardins-detail|-29.5,113.981,-537.5|-0.528|-0.484|0.34|10|
fosse-detail|-15.5,112.523,-35.5|2.138|-0.518|0.34|10|
fosse-fond|-109.5,112.799,152.5|2.068|-0.045|0.36|10|
fosse-remontee|62.5,115.558,-132.5|-2.361|-0.503|0.36|10|
station|-131.5,137,-86.5|-2.356|-0.414|0.36|10|
station-dedans|-122,126,-69|-1.279|0.05|0.36|10|
phare|-86.5,198,-87.5|2.356|-0.149|0.73|10|
galerie|-101.5,123,-70.5|-1.571|0|0.36|10|
galerie-dehors|-5.5,117,-63.5|1.03|-0.534|0.36|10|
refuge|143.5,126.5,-64.5|-2.915|-0.461|0.36|10|
galion|40.5,115,-35.5|0.785|-0.267|0.34|10|
epave-barque|-27.5,115,-45.5|3.111|-0.328|0.34|10|
nef|12.5,135,139.5|-1.833|-0.501|0.34|10|
voilier-du-ciel|-168.5,148,-114.5|-0.266|-0.597|0.34|10|
grand-mat|1940.5,196,-861.5|0.02|-0.186|0.72|12|
iles-volantes|-18,385,55|0|-0.03|0.35|10|
ile-dessus|-364.5,401,378.5|0.393|-0.08|0.35|12|
ile-dessous|300.5,299,-568.5|-0.785|0.614|0.34|12|
iles-soir|-328.5,406,278.5|2.88|-0.163|0.73|14|
iles-nuit|293.5,373,-640.5|-2.085|-0.263|0.02|14|
baleine-celeste|312,300,330|0.3|-0.16|0.4|10|--baleine=1
profondeurs|226,102,602|0|-0.05|0.5|10|
grotte-cristaux|463.5,119.5,194.5|2.096|-0.319|0.36|8|
grotte-champignons|267.5,115,482.5|3.142|-0.06|0.36|8|
grotte-racines|481.5,106,1261.5|5.498|-0.06|0.36|8|
grotte-fossiles|428.5,105.782,111.5|1.533|-0.306|0.36|8|
mine|324.5,185,645.5|4.712|-0.08|0.36|8|
bibliotheque|517.5,158,-266.5|0|-0.08|0.36|8|
sanctuaire-cristal|326.5,152,284.5|0.785|-0.08|0.36|8|
nid-guivre|695.5,184,-268.5|1.178|-0.08|0.36|8|
village-kitsa|1059.5,228,353.5|-1.309|-0.223|0.34|14|
village-kitsa-rue|1094.5,222,365.5|-0.255|-0.151|0.36|10|
village-kitsa-soir|1131.5,236,360.5|1.045|-0.457|0.76|12|
village-neli|467.5,213,-814.5|-0|-0.478|0.34|14|
village-neli-rue|460.5,196,-836.5|-0.528|-0.045|0.36|10|
village-neli-soir|467.5,207,-884.5|-3.142|-0.312|0.76|12|
village-orune|428,252,-371|-0.785|-0.62|0.36|10|
village-orune-rue|475.5,218,-417.5|2.356|-0.149|0.36|10|
village-orune-soir|483.5,232,-425.5|2.356|-0.462|0.76|12|
village-airan|79.5,417,888.5|-2.356|-0.608|0.34|14|
village-airan-rue|113.5,397,922.5|0.785|-0.251|0.36|10|
village-airan-soir|123.5,405,892.5|2.356|-0.39|0.76|12|
sanctuaire-dorrun|-1181.5,263,-938.5|-0|-0.144|0.34|18|
sanctuaire-dorrun-pres|-1181.5,225.9,-995.5|-0|0.118|0.36|14|
sanctuaire-dorrun-soir|-1103.5,268,-975.5|0.785|-0.194|0.74|16|
sanctuaire-yshael|1003.5,258,493.5|0.263|-0.231|0.34|18|
sanctuaire-yshael-pres|968.5,211.1,421.5|-0|0.084|0.36|14|
sanctuaire-yshael-soir|950.5,248,431.5|-0.259|-0.298|0.74|16|
sanctuaire-oume|762.5,237,-825.5|-0|-0.338|0.34|18|
sanctuaire-oume-pres|762.5,197.9,-857.5|-0|0.032|0.36|14|
sanctuaire-oume-soir|727.5,227,-854.5|-0.521|-0.298|0.74|16|
sanctuaire-seil|-416.5,486,434.5|-0.785|-0.336|0.34|18|
sanctuaire-seil-pres|-383.5,442,401.5|-0.785|-0.082|0.36|14|
sanctuaire-seil-soir|-352.5,462,440.5|-0|-0.108|0.74|16|
arbre-monde|390,300,800|3.14|0|0.4|24|
arbre-monde-pied|378.5,213,900.5|-2.889|0.18|0.36|14|
arbre-monde-soir|481.5,256,853.5|2.356|-0.013|0.74|20|
cimetiere-baleines|-784.5,227,-718.5|0.269|-0.233|0.34|14|
cimetiere-crane|-790.5,213,-770.5|0.785|-0.16|0.36|12|
cimetiere-soir|-827.5,223,-807.5|-2.356|-0.261|0.74|12|
ruine-des-veilleurs|72,222,376|0.45|0.0|0.36|10|
ruine-des-veilleurs-soir|72,222,376|0.45|0.02|0.74|10|
temple|-937.5,232,1327.5|1.571|-0.426|0.34|10|
cite-engloutie|65.5,123,64.5|-0.519|-0.448|0.34|10|
observatoire|-245.5,407,595.5|0.785|-0.515|0.3|12|
nid-dragons|423.5,393,745.5|-1.292|-0.524|0.35|12|
navire-marchand|50,202,-72|0.7|-0.14|0.36|10|--navire=24 --genre=Marchand
navire-marchand-soir|50,202,-72|0.7|-0.16|0.73|10|--navire=24 --genre=Marchand
navire-marchand-pont|50,202,-72|0.7|-0.38|0.33|10|--navire=8 --genre=Marchand
navire-pirate|-257,202,256|0.7|-0.14|0.36|10|--navire=24 --genre=Pirate
navire-pirate-soir|-257,202,256|0.7|-0.16|0.73|10|--navire=24 --genre=Pirate
navire-pirate-pont|-257,202,256|0.7|-0.3|0.33|10|--navire=17 --genre=Pirate
barque-de-peche|-73,200,133|0.7|-0.2|0.36|10|--navire=14 --genre=Peche
barque-de-peche-soir|-73,200,133|0.7|-0.16|0.73|10|--navire=14 --genre=Peche
nains-place|414.5,54,283.5|0|0|0.36|8|--alive=1 --horloge=215
nains-commune|397.5,54,370.5|1.0|-0.2|0.36|8|--alive=1 --horloge=750
nains-taverne|424.5,54,370.5|-1.5708|-0.2|0.36|8|--alive=1 --horloge=850
nains-dortoir|470.5,55,373.5|0|-0.55|0.36|8|--alive=1 --horloge=1140
nains-forge|366.5,55,255.5|1.5708|-0.1|0.36|8|--alive=1 --horloge=215
nains-mine|469.5,53,153.5|-1.5708|-0.05|0.36|8|--alive=1 --horloge=215
nains-boutiques|485.5,55,392|3.1416|-0.05|0.36|8|--alive=1 --horloge=200
nains-champignons|414.5,55,403.5|3.1416|-0.15|0.36|8|--alive=1 --horloge=200
nains-entrepot|339.5,55,385.5|0|-0.25|0.36|8|--alive=1 --horloge=200
golem-montagne|0,200,0|0|0|0.36|10|--golem=35 --loin=95 --haut=40 --ciel=1
legende-fee-dragon|0,200,0|0|0|0.36|10|--legende=0 --angle=80 --loin=24 --haut=15 --eveil=1
legende-drake|0,200,0|0|0|0.36|10|--legende=1 --angle=35 --loin=34 --haut=14 --eveil=1
legende-basilic|0,200,0|0|0|0.36|10|--legende=2 --angle=35 --loin=34 --haut=14 --eveil=1
legende-orque|0,200,0|0|0|0.36|10|--legende=3 --angle=35 --loin=34 --haut=14 --eveil=1
antre-hydre|355,212,-321|0|-0.45|0.36|10|--alive=1
antre-guivre|386,226,193|0|-0.45|0.36|10|--alive=1
antre-harpie|-496,225,-171|0|-0.45|0.36|10|--alive=1
antre-nuees|-420,221,34|0|-0.45|0.36|10|--alive=1
antre-leviathan|-159,146,-366|0|-0.45|0.36|10|--alive=1
LIST
rm -rf "$TMP"

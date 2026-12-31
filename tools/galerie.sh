#!/bin/sh
# Ouvre la galerie sur http://127.0.0.1:5080 et la garde à jour : dès que le code du jeu ou de la galerie
# change, elle se recompile et redémarre toute seule (il suffit de recharger la page). Ctrl+C pour l'arrêter.
cd "$(dirname "$0")/.." || exit 1
(sleep 4 && open http://127.0.0.1:5080) &
exec dotnet watch --no-hot-reload --project gallery run

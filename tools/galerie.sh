#!/bin/sh
# Ouvre la galerie sur http://127.0.0.1:5080
cd "$(dirname "$0")/.." || exit 1
(sleep 4 && open http://127.0.0.1:5080) &
exec dotnet run --project gallery

#!/bin/sh
# Lance le jeu depuis les sources. Il faut Godot 4.7 version .NET.
cd "$(dirname "$0")/.." || exit 1
GODOT="${GODOT:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
(cd game && dotnet build Lumera.csproj -v quiet) || exit 1
[ -d game/.godot/imported ] || "$GODOT" --headless --path game --import
exec "$GODOT" --path game "$@"

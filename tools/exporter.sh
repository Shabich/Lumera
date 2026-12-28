#!/bin/sh
# Lance les tests puis fabrique les versions macOS, Windows et Linux dans build/.
set -e
cd "$(dirname "$0")/.."
GODOT="${GODOT:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
dotnet test Lumera.sln
rm -rf build
mkdir -p build/macos build/windows build/linux build/dist
(cd game && dotnet build Lumera.csproj)
"$GODOT" --headless --path game --import
"$GODOT" --headless --path game --export-release macOS ../build/macos/Lumera.zip
"$GODOT" --headless --path game --export-release Windows ../build/windows/Lumera.exe
"$GODOT" --headless --path game --export-release Linux ../build/linux/Lumera.x86_64
cp build/macos/Lumera.zip build/dist/Lumera-macOS.zip
(cd build/windows && zip -qr ../dist/Lumera-Windows.zip .)
(cd build/linux && zip -qr ../dist/Lumera-Linux.zip .)
ls -l build/dist

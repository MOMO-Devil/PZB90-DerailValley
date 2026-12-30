#!/bin/bash
set -e
cd "$(dirname "$0")"; M=/mnt/user-data/uploads/Managed; K=/mnt/user-data/uploads/Mods
R=(); for d in "$M"/*.dll "$M"/UnityModManager/*.dll "$K"/DVSignals/Signals.*.dll "$K"/custom_item_mod/*.dll; do R+=("-r:$d"); done
mkdir -p out; dotnet /usr/lib/dotnet/sdk/8.0.134/Roslyn/bincore/csc.dll -nologo -noconfig -nostdlib -target:library -optimize -debug:embedded -langversion:8 -nowarn:1701,1702 -out:out/PZB90.dll "${R[@]}" src/*.cs
ls -la out

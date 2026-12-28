#!/bin/bash
# Runs the maths tests outside Unity and the game, and draws the icons to icons.pgm in the output folder.
P="$(cd "$(dirname "$0")/.." && pwd)"; O="${1:-$(mktemp -d)}"; mkdir -p "$O"
U=/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents
G="$HOME/Library/Application Support/Steam/steamapps/common/SimpleRockets2/SimpleRockets2.app/Contents/Resources/Data/Managed"
"$U/NetCoreRuntime/dotnet" exec "$U/DotNetSdkRoslyn/csc.dll" -noconfig -nologo -nostdlib+ -langversion:9.0 -nowarn:1701,1702 -out:"$O/GeometryTest.exe" \
  -r:"$G/mscorlib.dll" -r:"$G/System.dll" -r:"$G/System.Core.dll" -r:"$G/netstandard.dll" -r:"$G/ModApi.dll" -r:"$G/ModApi.Core.dll" -r:"$G/UnityEngine.CoreModule.dll" \
  "$P/tools/tests/GeometryTest.cs" "$P/Assets/Scripts/PlaceGeometry.cs" "$P/Assets/Scripts/IconArt.cs" "$P/Assets/Scripts/OperatedCamera.cs" "$P/Assets/Scripts/Composition.cs" || exit 1
MONO_PATH="$G" "$U/MonoBleedingEdge/bin/mono" "$O/GeometryTest.exe" "$O/icons.pgm"

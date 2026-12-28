#!/bin/bash
# Compiles the mod against the installed game and against ModTools, without Unity.
P="$(cd "$(dirname "$0")/.." && pwd)"; O="${1:-$(mktemp -d)}"; mkdir -p "$O"
U=/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents
G="$HOME/Library/Application Support/Steam/steamapps/common/SimpleRockets2/SimpleRockets2.app/Contents/Resources/Data/Managed"
T="$P/Assets/ModTools/Assemblies/EditorAssemblies"
rsp() { echo "-target:library -nologo -nostdlib+ -langversion:9.0 -warn:4 -nowarn:1701,1702 -out:\"$O/$1.dll\""
  for f in "$P"/Assets/Scripts/*.cs; do echo "\"$f\""; done
  for f in "$2"/*.dll; do case "$(basename "$f")" in *Editor*|*ProjectSetup*) ;; *) echo "-r:\"$f\"";; esac; done; }
rsp game "$G" > "$O/game.rsp"
{ rsp tools "$T"; for f in "$U"/NetStandard/ref/2.1.0/netstandard.dll "$U"/NetStandard/compat/2.1.0/shims/netfx/*.dll "$U"/Managed/UnityEngine/UnityEngine*.dll "$P"/Library/ScriptAssemblies/UnityEngine.UI.dll "$P"/Library/ScriptAssemblies/Unity.TextMeshPro.dll; do [ -f "$f" ] && echo "-r:\"$f\""; done; } > "$O/tools.rsp"
for n in game tools; do ( cd /; "$U/NetCoreRuntime/dotnet" exec "$U/DotNetSdkRoslyn/csc.dll" -noconfig "@$O/$n.rsp" > "$O/$n.txt" 2>&1; echo "$n exit $?" >> "$O/$n.txt" ) & done; wait
for n in game tools; do sort -u "$O/$n.txt" | cut -c1-300 | head -40; done

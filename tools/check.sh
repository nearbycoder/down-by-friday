#!/bin/bash
# Compiles all of the game's code in a few seconds, without the editor:  tools/check.sh       Needs a project that was opened once (DBF_LAB, or game/Library).
R="$(cd "$(dirname "$0")/.." && pwd)"; L="${DBF_LAB:-$HOME/idle8/work-dbf/lab}/Library/ScriptAssemblies"; [ -d "$L" ] || L="$R/game/Library/ScriptAssemblies"; V=7000.0.0b2
E="/Applications/Unity/Hub/Editor/$V/Unity.app/Contents/Resources/Scripting/Managed/UnityEngine"; [ -d "$E" ] || E="$HOME/Unity/Hub/Editor/$V/Editor/Data/Managed/UnityEngine"
exec "$R/tools/dotnet.sh" build "$R/tools/dev/compile/cc.csproj" -v q --nologo -p:Lib="$L" -p:Eng="$E" -o "$R/scratch/cc/bin" "$@" 2>&1 | grep -E "error|Warn|Elapsed" | sed "s#$R/##g" | sort -u | head -40

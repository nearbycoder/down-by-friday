#!/bin/bash
# Type-checks every script of the project in a few seconds, without starting Unity.   tools/check.sh [WEB|ANDROID|EDITOR]   (default: a desktop player)
# The project must have been opened by Unity once: it takes the package assemblies from Library/ScriptAssemblies. It does not see shaders, jslib files or assembly definitions.
. "$(dirname "$0")/os.sh"
set -e; H="$(cd "$(dirname "$0")" && pwd)"; R="$(dirname "$H")"; P="$R"; [ -d "$R/unity/Assets" ] && P="$R/unity"; [ -d "$R/game/Assets" ] && P="$R/game"; P="${PROJ:-$P}"
V=$(awk '/m_EditorVersion:/{print $2}' "$P/ProjectSettings/ProjectVersion.txt"); E="$(unity_data "$V")"; OS_=LINUX; [ -z "$MAC" ] || OS_=OSX; D="$E/DotNetSdk"; FW=$(ls -d "$D"/shared/Microsoft.NETCore.App/* | tail -1); K="${1:-}"; RSP=$(mktemp); trap 'rm -f "$RSP"' EXIT
case "$K" in WEB) DEF="UNITY_WEBGL";; ANDROID) DEF="UNITY_ANDROID";; EDITOR) DEF="UNITY_EDITOR;UNITY_EDITOR_$OS_;UNITY_STANDALONE";; *) DEF="UNITY_STANDALONE;UNITY_STANDALONE_$OS_";; esac
{ printf '%s\n' -nologo -target:library -unsafe -langversion:latest -nowarn:1701,1702,8632,0649,0414,0618,0612,0169,0067 "-define:UNITY_7000_0_OR_NEWER;UNITY_6000_0_OR_NEWER;ENABLE_INPUT_SYSTEM;$DEF" -out:/dev/null
  for r in "$FW"/System*.dll "$FW"/netstandard.dll "$FW"/mscorlib.dll "$E"/Managed/UnityEngine/*.dll "$P"/Library/ScriptAssemblies/Unity*.dll; do case "${r##*/}" in *Native*) ;; *Editor*) [ "$K" = EDITOR ] && echo "-r:\"$r\"";; *) echo "-r:\"$r\"";; esac; done
  if [ "$K" = EDITOR ]; then find "$P/Assets" -name '*.cs'; else find "$P/Assets" -name '*.cs' -not -path '*/Editor/*'; fi | sed 's/.*/"&"/'; } > "$RSP"
DOTNET_ROOT="$D" DOTNET_CLI_TELEMETRY_OPTOUT=1 "$D/dotnet" exec "$(ls -d "$D"/sdk/*/Roslyn/bincore/csc.dll | tail -1)" -noconfig "@$RSP" | sed "s#$P/##g" | sort -u | head -n "${MAX:-60}"; C=${PIPESTATUS[0]}; [ "$C" = 0 ] && echo "check: good"; exit "$C"

#!/bin/sh
# The .NET SDK that ships inside the Unity editor, on macOS or Linux. Usage: tools/dotnet.sh run --project headless/tests -c Release
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; export TMPDIR="$HOME/idle8/tmp/down-by-friday"; mkdir -p "$TMPDIR"
V=7000.0.0b2
for d in "${UNITY_ROOT:-/none}/Editor/Data/DotNetSdk" "/Applications/Unity/Hub/Editor/$V/Unity.app/Contents/Resources/Scripting/DotNetSdk" "$HOME/Unity/Hub/Editor/$V/Editor/Data/DotNetSdk"; do
  [ -x "$d/dotnet" ] && { DOTNET_ROOT="$d"; export DOTNET_ROOT; exec "$d/dotnet" "$@"; }
done
echo "no .NET SDK found: install Unity $V or set UNITY_ROOT"; exit 2

#!/bin/sh
# The .NET SDK that ships inside the Unity editor. Usage: tools/dotnet.sh run --project headless/tests -c Release
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1; export TMPDIR="$HOME/idle8/tmp/down-by-friday"; mkdir -p "$TMPDIR"
exec "${UNITY_ROOT:-$HOME/Unity/Hub/Editor/7000.0.0b2}/Editor/Data/DotNetSdk/dotnet" "$@"

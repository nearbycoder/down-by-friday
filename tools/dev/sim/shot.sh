#!/bin/sh
exec timeout 60 "$HOME/Sites/down-by-friday/tools/dotnet.sh" "$HOME/Sites/down-by-friday/scratch/sim/bin/simtests.dll" shot "$@"

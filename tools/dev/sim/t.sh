#!/bin/sh
exec timeout 100 "$HOME/Sites/down-by-friday/tools/dotnet.sh" "$HOME/Sites/down-by-friday/scratch/sim/bin/simtests.dll" "$@"

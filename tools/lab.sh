#!/bin/bash
# The second Unity slot, for specialists: syncs Assets into a separate lab project, waits its turn, runs one editor method.
#   tools/lab.sh DBF.EditorTools.GfxLab.Shots [args]      tools/lab.sh -   only compiles
R="$(cd "$(dirname "$0")/.." && pwd)"; L="$HOME/idle8/work-dbf/unity-lab"
exec 8>"$L.lock"; flock -w 900 8 || { echo "lab: gave up waiting"; exit 75; }
rsync -a --delete --exclude 'Kit/' "$R/game/Assets/" "$L/Assets/"; rsync -a "$R/game/Assets/Kit/" "$L/Assets/Kit/"; rsync -a "$R/game/Packages/" "$L/Packages/"; mkdir -p "$R/scratch/lab"
N=$(echo "${1:--}" | tr -c 'A-Za-z0-9._\n' _); PROJ="$L" LOG="$R/scratch/lab/$N.log" "$R/tools/unity.sh" "$@" 8>&-

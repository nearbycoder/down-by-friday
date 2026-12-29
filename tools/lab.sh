#!/bin/bash
# A frozen copy of the project for editor work, so that files saved meanwhile cannot restart a compile. Runs one editor method there.
#   tools/lab.sh DBF.EditorTools.GfxLab.Shots [args]      tools/lab.sh -   only compiles       DBF_LAB=<folder> another copy
. "$(dirname "$0")/os.sh"
R="$(cd "$(dirname "$0")/.." && pwd)"; L="${DBF_LAB:-$HOME/idle8/work-dbf/lab}"; mkdir -p "$L/Assets" "$R/scratch/lab"
exec 8>"$L.lock"; flock -w 1500 8 || { echo "lab: gave up waiting"; exit 75; }
[ "${SYNC:-1}" = 0 ] || { rsync -a --delete "$R/game/Assets/" "$L/Assets/"; rsync -a "$R/game/Packages/" "$L/Packages/"; rsync -a --ignore-existing "$R/game/ProjectSettings/" "$L/ProjectSettings/"; cp "$R/game/kit.json" "$L/"; }
N=$(echo "${1:--}" | tr -c 'A-Za-z0-9._\n' _); PROJ="$L" LOG="${LOG:-$R/scratch/lab/$N.log}" "$R/tools/heavy.sh" "$R/tools/unity.sh" "$@" 8>&-

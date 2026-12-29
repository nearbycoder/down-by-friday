#!/bin/bash
# The second Unity slot, for specialists: syncs Assets into a separate lab project, waits its turn, runs one editor method.
#   tools/lab.sh DBF.EditorTools.GfxLab.Shots [args]      tools/lab.sh -   only compiles
export TMPDIR="$HOME/idle8/tmp/down-by-friday"; mkdir -p "$TMPDIR"   # the shared temp folder can jam
R="$(cd "$(dirname "$0")/.." && pwd)"; L="${DBF_LAB:-$HOME/idle8/work-dbf/lab}"; mkdir -p "$L/Assets"
exec 8>"$L.lock"; flock -w 900 8 || { echo "lab: gave up waiting"; exit 75; }
rsync -a --delete --exclude 'Kit/' "$R/game/Assets/" "$L/Assets/"; rsync -a "$R/game/Assets/Kit/" "$L/Assets/Kit/"; rsync -a "$R/game/Packages/" "$L/Packages/"; rsync -a --ignore-existing "$R/game/ProjectSettings/" "$L/ProjectSettings/"; cp "$R/game/kit.json" "$L/"; mkdir -p "$R/scratch/lab"
grep -rqs "class FinalePlace" "$L/Assets/Gfx" && grep -rqs "class YardPlace" "$L/Assets/Gfx" || cp "$R/scratch/lead/cc/stub.cs" "$L/Assets/Game/ZStub.cs"
N=$(echo "${1:--}" | tr -c 'A-Za-z0-9._\n' _); PROJ="$L" LOG="$R/scratch/lab/$N.log" "$R/tools/unity.sh" "$@" 8>&-

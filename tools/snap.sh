#!/bin/bash
# Freezes the live project into the second Unity slot and runs one editor method there, so files saved meanwhile cannot restart the compile.
#   tools/snap.sh Kit.EditorTools.Setup.Run [args]
export TMPDIR="$HOME/idle8/tmp/down-by-friday"; mkdir -p "$TMPDIR"   # the shared temp folder can jam
R="$(cd "$(dirname "$0")/.." && pwd)"; L="${SNAP:-$HOME/idle8/work-dbf/lab}"; mkdir -p "$L/Assets" "$R/scratch/lead/logs"
exec 8>"$L.lock"; flock -w 1800 8 || { echo "snap: gave up waiting"; exit 75; }
rsync -a --delete "$R/game/Assets/" "$L/Assets/"; rsync -a "$R/game/Packages/" "$L/Packages/"; rsync -a --ignore-existing "$R/game/ProjectSettings/" "$L/ProjectSettings/"; [ -f "$R/game/kit.json" ] && cp "$R/game/kit.json" "$L/"
grep -rqs "class FinalePlace" "$L/Assets/Gfx" && grep -rqs "class YardPlace" "$L/Assets/Gfx" || cp "$R/scratch/lead/cc/stub.cs" "$L/Assets/Game/ZStub.cs"
PROJ="$L" LOG="$R/scratch/lead/logs/${NAME:-snap}.log" "$R/tools/unity.sh" "$@" 8>&-

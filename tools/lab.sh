#!/bin/bash
# A frozen copy of the project for editor work, so that files saved meanwhile cannot restart a compile. Runs one editor method there.
#   tools/lab.sh DBF.EditorTools.GfxLab.Shots [args]      tools/lab.sh -   only compiles       DBF_LAB=<folder> another copy      SYNC=0 leaves the copy as it is
#   What the editor makes itself (packed models and surfaces, the scene, new .meta files) stays in the copy; tools/lab.sh take brings the scene, the settings and the project settings home.
. "$(dirname "$0")/os.sh"
R="$(cd "$(dirname "$0")/.." && pwd)"; L="${DBF_LAB:-$HOME/idle8/work-dbf/lab}"; mkdir -p "$L/Assets" "$R/scratch/lab"
[ -n "${SYNC_ONLY:-}" ] || { exec 8>"$L.lock"; flock -w 1500 8 || { echo "lab: gave up waiting"; exit 75; }; }
metas() { rsync -a --ignore-existing --exclude '/Resources/Models***' --exclude '/Resources/Surfaces***' --include '*/' --include '*.meta' --exclude '*' --prune-empty-dirs "$L/Assets/" "$R/game/Assets/"; }
if [ "$1" = take ]; then for d in Scenes Settings; do [ -d "$L/Assets/$d" ] && mkdir -p "$R/game/Assets/$d" && rsync -a --delete "$L/Assets/$d/" "$R/game/Assets/$d/"; done; metas; rsync -a "$L/ProjectSettings/" "$R/game/ProjectSettings/"; rsync -a "$L/Packages/" "$R/game/Packages/"; echo "taken home"; exit; fi
if [ "${SYNC:-1}" != 0 ]; then
  rsync -a --delete --exclude '/Resources/Models/***' --exclude '/Resources/Surfaces/***' --exclude '/Scenes/***' --filter 'P *.meta' "$R/game/Assets/" "$L/Assets/"
  rsync -a "$R/game/Packages/" "$L/Packages/"; rsync -a --ignore-existing "$R/game/ProjectSettings/" "$L/ProjectSettings/"; cp "$R/game/kit.json" "$L/"
fi
[ -n "${SYNC_ONLY:-}" ] && { metas; exit 0; }
export NICE="${NICE-0}" KIT_NICE="${NICE-0}" POOL="${POOL-editor}" SLOTS="${SLOTS-2}" EDITORS="${EDITORS-5}"   # the one main editor runs at normal priority
N=$(echo "${1:--}" | tr -c 'A-Za-z0-9._\n' _); PROJ="$L" LOG="${LOG:-$R/scratch/lab/$N.log}" "$R/tools/heavy.sh" "$R/tools/unity.sh" "$@" 8>&-; C=$?
[ "$L" = "$HOME/idle8/work-dbf/lab" ] && metas; exit $C

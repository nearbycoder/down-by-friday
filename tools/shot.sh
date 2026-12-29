#!/bin/bash
# Pictures without a window, from the real graphics card.
# A camera of a scene, as it lies in the editor:
#   tools/shot.sh --scene Assets/Scenes/Main.unity --camera Main --out shots/main.png [--size 1920x1080] [--quality High]
#   --camera A,B or all: one picture each (out_A.png ...)      no --camera: the main one      no --scene: the first in the build list
#   --call Game.Shots.Act2 or Game.Shots.Fog:off   static methods run first (comma between several): dress the scene, turn a technique off
# The game running, in editor play mode, UI Toolkit included:
#   tools/shot.sh --play "until ready; wait 2; shot start; click #buy; shot bought; state; quit" --out shots/ [--scene ...] [--limit 600]
# PROJ=<copy of the project> as in unity.sh. SOFT=1 allows a software renderer. For true screen pictures with everything in them use play.sh.
. "$(dirname "$0")/os.sh"
set -uo pipefail; T="$(cd "$(dirname "$0")" && pwd)"; [ $# -gt 0 ] || { sed -n '2,10p' "$0"; exit 2; }
A=(); [ -n "$MAC" ] || A=(-force-vulkan); PLAY=""; OUT=""; while [ $# -gt 0 ]; do case "$1" in
  --play) PLAY="$2"; shift 2;; --out) OUT="$(realpath -m "$2")"; shift 2;; --limit) A+=(-testlimit "$2"); shift 2;; --scene|--camera|--call|--size|--quality) A+=("-${1#--}" "$2"); shift 2;; *) echo "unknown option $1"; exit 2;; esac; done
[ -n "$OUT" ] || OUT="$PWD/shots/shot.png"; [ "${SOFT:-0}" = 1 ] && A+=(-soft 1)
if [ -n "$PLAY" ]; then mkdir -p "$OUT"; export LOG="${LOG:-$OUT/editor.log}"; NOQUIT=1 "$T/unity.sh" Kit.Shot.Play "${A[@]}" -test "$PLAY" -testout "$OUT"; exit $?; fi
mkdir -p "$(dirname "$OUT")"; exec "$T/unity.sh" Kit.Shot.Run "${A[@]}" -out "$OUT"

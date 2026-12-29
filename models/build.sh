#!/bin/bash
# Builds one workshop group with Bloodshot:  models/build.sh props [names]     -> models/out/<name>.bsm
#   A group is a folder models/<group>/ with its .blood files and a main.blood. kit.blood and look.blood are shared by all of them.
#   BLOODSHOT=<checkout> picks the engine. Use your own copy when several people build at once (cp -Rc on a Mac, cp -a --reflink=auto on Linux).
#   models/build.sh props look piano out.png        photographs a model with the path tracer
set -e
R="$(cd "$(dirname "$0")/.." && pwd)"; B="${BLOODSHOT:-$HOME/idle8/work-dbf/bs-$1}"; O="$R/models/out"; G="$1"; shift || true; export DBF_ROOT="$R"
D="$B/src/examples/studies/dbf_$G"; T="$B/target/.new.$$"; mkdir -p "$D" "$O" "$B/target"   # only what changed is written: a second call must not spoil a build that is running
for f in "$D"/*.blood; do n="$(basename "$f")"; [ -f "$R/models/$G/$n" ] || [ "$n" = kit.blood ] || [ "$n" = look.blood ] || rm -f "$f"; done
for f in "$R"/models/kit.blood "$R"/models/look.blood "$R"/models/"$G"/*.blood; do [ -f "$f" ] && sed "s/namespace bloodshot\.dbf\b/namespace bloodshot.dbf_$G/" "$f" > "$T" && { cmp -s "$T" "$D/$(basename "$f")" && rm -f "$T" || mv -f "$T" "$D/$(basename "$f")"; }; done
new=0; [ -x "$B/target/dbf_$G" ] || new=1; for f in "$R"/models/kit.blood "$R"/models/look.blood "$R"/models/"$G"/*.blood; do [ "$f" -nt "$B/target/dbf_$G" ] && new=1; done
PIN="$R/tools/heavy.sh"   # at most two heavy jobs of this game at once
cd "$B"; [ $new = 0 ] || nice -n 12 $PIN ./scripts/bloodshot build "dbf_$G" || exit 1
if [ "$1" = look ]; then shift; exec nice -n 8 $PIN "./target/dbf_$G" look "$@"; fi
if [ $# -gt 0 ]; then printf "%s\n" "$@"; else "./target/dbf_$G" "$O" list 2>&1; fi | xargs -P 4 -n 1 nice -n 8 "$PIN" "./target/dbf_$G" "$O" 2>&1

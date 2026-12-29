#!/bin/bash
# Builds one workshop group with Bloodshot:  models/build.sh props [names]     -> models/out/<name>.bsm
#   A group is a folder models/<group>/ with its .blood files and a main.blood. kit.blood and look.blood are shared by all of them.
#   BLOODSHOT=<checkout> picks the engine. Use your own copy when several people build at once (cp -a --reflink=auto).
#   models/build.sh props look piano out.png        photographs a model with the path tracer
set -e
R="$(cd "$(dirname "$0")/.." && pwd)"; B="${BLOODSHOT:-$HOME/idle8/work-dbf/bloodshot}"; O="$R/models/out"; G="$1"; shift || true
D="$B/src/examples/studies/dbf_$G"; mkdir -p "$D" "$O"; rm -f "$D"/*.blood
for f in "$R"/models/kit.blood "$R"/models/look.blood "$R"/models/"$G"/*.blood; do [ -f "$f" ] && sed "s/namespace bloodshot\.dbf\b/namespace bloodshot.dbf_$G/" "$f" > "$D/$(basename "$f")"; done
new=0; [ -x "$B/target/dbf_$G" ] || new=1; for f in "$R"/models/kit.blood "$R"/models/look.blood "$R"/models/"$G"/*.blood; do [ "$f" -nt "$B/target/dbf_$G" ] && new=1; done
PIN=""; command -v taskset >/dev/null && PIN="taskset -c 16-31"   # Linux only: keeps half the cores free
cd "$B"; [ $new = 0 ] || nice -n 12 $PIN ./scripts/bloodshot build "dbf_$G" || exit 1
if [ "$1" = look ]; then shift; exec nice -n 8 $PIN "./target/dbf_$G" look "$@"; fi
if [ $# -gt 0 ]; then printf "%s\n" "$@"; else "./target/dbf_$G" "$O" list 2>&1; fi | xargs -P 4 -n 1 nice -n 8 "./target/dbf_$G" "$O" 2>&1

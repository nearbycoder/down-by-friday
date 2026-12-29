#!/bin/bash
# Paints every surface and sky:  models/surfaces/build.sh            everything, about a minute on six threads
#   models/surfaces/build.sh brick_red slate sky_1                   just these
#   PREV=<folder> also writes a lit picture of each surface, repeated 2x2.  BLOODSHOT=<checkout> picks the engine.
# It compiles against a cut-down Bloodshot (engine/mini.blood plus the sky baker and PNG writer from the checkout): seconds instead of minutes.
set -e
R="$(cd "$(dirname "$0")/../.." && pwd)"; B="${BLOODSHOT:-$HOME/idle8/work-dbf/bs-surfaces}"; O="$R/models/out/tex"; S="$R/models/surfaces"; W="$R/scratch/surfaces/build"
mkdir -p "$O" "$W/src/dbf"; [ -z "$PREV" ] || mkdir -p "$PREV"
new=0; [ -x "$W/dbf_surfaces" ] || new=1; for f in "$S"/*.blood "$S"/engine/*; do [ "$f" -nt "$W/dbf_surfaces" ] && new=1; done
if [ $new = 1 ]; then
  cp "$S/engine/workspace.txt" "$W/workspace.blood"; cp "$S/engine/package.txt" "$W/src/package.blood"; cp "$S/engine/mini.blood" "$W/src/"; rm -f "$W"/src/dbf/*; cp "$S"/*.blood "$W/src/dbf/"
  sed 's/ui\.clamp01/clamp01/g' "$B/src/shading/texture/sky_hdr.blood" > "$W/src/sky_hdr.blood"; cp "$B/src/shading/texture/sky_hdr_clouds.blood" "$W/src/"; awk '/^\/\/ ── Tests/{exit} {print}' "$B/src/verify/measure/measure_png.blood" > "$W/src/png.blood"
  C=("$B"/.toolchain/*/bin/blood); (cd "$W" && BLOOD_CACHE_DIR="$W/cache" "${C[0]}" build bloodshot.dbf_surfaces.main -o "$W/dbf_surfaces.new" && mv "$W/dbf_surfaces.new" "$W/dbf_surfaces")
fi
[ "$1" = compile ] && exit 0
EXTRA="noise_rgba dust_puff smoke_puff spark caustics ripple_normal clouds broken_edge sky_0 sky_1 sky_2 sky_3 sky_4 sky_5"
if [ $# = 0 ]; then set -- $("$W/dbf_surfaces" list 2>&1) $EXTRA; fi
T="$(mktemp -d "$O/.new.XXXX")"; trap 'rm -rf "$T"' EXIT
for n in "$@"; do case " $EXTRA " in *" $n "*) echo "extra $n";; *) echo "bake $n";; esac; done | xargs -P "${JOBS:-6}" -L 1 bash -c '"$0" "$3" "$1" "$2" "$4"' "$W/dbf_surfaces" "$T" "${PREV:--}" 2>&1
mv -f "$T"/*.png "$O"/

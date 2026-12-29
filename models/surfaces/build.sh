#!/bin/bash
# Paints every surface and sky:  models/surfaces/build.sh            everything
#   models/surfaces/build.sh brick_red slate sky_1                   just these
#   PREV=<folder> also writes a lit picture of each, repeated 2x2.  BLOODSHOT=<checkout> picks the engine.
set -e
R="$(cd "$(dirname "$0")/../.." && pwd)"; B="${BLOODSHOT:-$HOME/idle8/work-dbf/bs-surfaces}"; O="$R/models/out/tex"; D="$B/src/examples/studies/dbf_surfaces"; S="$R/models/surfaces"
mkdir -p "$O" "$D"; [ -n "$PREV" ] && mkdir -p "$PREV"
new=0; for f in "$S"/*.blood; do cmp -s "$f" "$D/$(basename "$f")" || { cp "$f" "$D/"; new=1; }; done; [ -x "$B/target/dbf_surfaces" ] || new=1
[ $new = 0 ] || (cd "$B" && ./scripts/bloodshot build dbf_surfaces) || { touch "$D/.stale"; rm -f "$D/main.blood"; exit 1; }
[ "$1" = compile ] && exit 0
EXTRA="noise_rgba dust_puff smoke_puff spark caustics ripple_normal clouds broken_edge sky_0 sky_1 sky_2 sky_3 sky_4 sky_5"
if [ $# = 0 ]; then set -- $("$B/target/dbf_surfaces" list 2>&1) $EXTRA; fi
T="$(mktemp -d "$O/.new.XXXX")"; trap 'rm -rf "$T"' EXIT
for n in "$@"; do case " $EXTRA " in *" $n "*) echo "extra $n";; *) echo "bake $n";; esac; done | xargs -P "${JOBS:-6}" -L 1 bash -c '"$0" "$3" "$1" "$2" "$4"' "$B/target/dbf_surfaces" "$T" "${PREV:--}" 2>&1
mv -f "$T"/*.png "$O"/

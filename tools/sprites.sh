#!/bin/bash
# Path-traced sprites from the .blood models: one atlas with matching colour, lit, normal, ORM (occlusion, roughness, metal), glow and thickness sheets.
#   tools/sprites.sh critters models/sprites/critters.txt        -> <project>/Assets/Sprites/critters.katlas + critters_*.png, picture in build/sprites/critters.jpg
# The list has one sprite per line:   name  model  yaw  pitch  pixels  [frames]  [key=value ...]      (# starts a comment)
#   toad_front  toad  0  5  256
#   lamp        lantern  20  8  256  8               eight frames, the model's own t from 0 to 1: lamp_0 .. lamp_7
#   radio_big   radio  30  10  512  1  zoom=1.1
# LENS=6 (degrees; small is flat like a 2D game)   SPP=64   WIDTH=2048 widest sheet   PPU=<pixels per unit> (default: true scale from the first sprite)   MOOD=studio
# Every run keeps its raw passes in a new folder under build/sprites (about 8 MB per 256 px sprite). Nothing is deleted for you.
. "$(dirname "$0")/os.sh"
set -uo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"; A="$1"; L="$(realpath "$2")"; [ -f "$L" ] || { echo "no list $L"; exit 2; }; if [ -z "${PROJ:-}" ]; then for d in "$R/unity" "$R/game" "$R"; do [ -d "$d/Assets" ] && { PROJ="$d"; break; }; done; fi
export BLOODSHOT="${BLOODSHOT:-$R/build/bloodshot}"; N="${NAME:-kitmodels}"; X="$BLOODSHOT/target/$N"; "$R/tools/models.sh" build || exit 1; T0=$(date +%s)
W="$R/build/sprites/$A-$(date +%m%d-%H%M%S)"; mkdir -p "$W" "$PROJ/Assets/Sprites"; LENS="${LENS:-6}"; SPP="${SPP:-64}"; : > "$W/list.tsv"
NOEXR=; [ -n "$MAC" ] && ! magick -list format | grep -qi "^ *EXR" && NOEXR=1
shot() { # out, aovs, size, args...
  local o="$1" a="$2" s="$3"; shift 3; (cd "$BLOODSHOT" && BLOODSHOT_AOV_DIR="$o.d" BLOODSHOT_AOV="$a" "$X" --still "$o.png" --at f0 --size "${s}x$s" --scale 1 --set floor=false --set lens="$LENS" --set mood="${MOOD:-studio}" "$@" > "$o.log" 2>&1 < /dev/null) || { echo "sprites: $o failed: $(tail -1 "$o.log")"; return 1; }
  for f in "$o.d"/*.exr; do local k="${f##*_}"; if [ -n "$NOEXR" ]; then python3 -I "$R/tools/exr.py" "$f" "$o.${k%.exr}.f32"; else magick "$f" -alpha off -depth 32 -define quantum:format=floating-point rgb:"$o.${k%.exr}.f32"; fi; done
}
while read -r name model yaw pitch px frames extra; do
  [ -z "${name:-}" ] || [ "${name:0:1}" = "#" ] && continue; frames="${frames:-1}"; sets=(); for e in ${extra:-}; do sets+=(--set "$e"); done; info=$(cd "$BLOODSHOT" && "$X" info "$model" 2>&1 < /dev/null | tail -1)
  for ((f = 0; f < frames; f++)); do id="$name"; t=0; [ "$frames" -gt 1 ] && { id="${name}_$f"; t=$(awk "BEGIN{printf \"%.5f\", $f/$frames}"); }; o="$W/$id"; b=(--set model="$model" --set pitch="$pitch" --set t="$t" "${sets[@]}")
    back=$(awk "BEGIN{y=$yaw+180; if (y>720) y-=360; print y}"); neg=$(awk "BEGIN{print -1*($pitch)}")
    shot "$o.beauty" albedo,normal,roughness,depth "$px" "${b[@]}" --set yaw="$yaw" --set spp="$SPP" || continue
    shot "$o.matte" albedo "$px" "${b[@]}" --set yaw="$yaw" --set pass=matte --set spp=32 &
    shot "$o.glow" albedo "$px" "${b[@]}" --set yaw="$yaw" --set pass=emission --set spp=16 &
    shot "$o.metal" albedo "$px" "${b[@]}" --set yaw="$yaw" --set pass=metal --set spp=16 &
    shot "$o.ao" diffuse "$px" "${b[@]}" --set yaw="$yaw" --set pass=ao --set spp="$SPP" &
    shot "$o.back" depth "$px" --set model="$model" --set t="$t" "${sets[@]}" --set yaw="$back" --set pitch="$neg" --set pass=matte --set spp=8 & wait
    magick "$o.beauty.png" -depth 8 rgb:"$o.lit.rgb"; printf '%s\t%s\t%s\t%s\t%s\t%s\n' "$id" "$px" "$yaw" "$pitch" "$LENS" "$info" >> "$W/list.tsv"; echo "$id"
  done
done < "$L"
node "$R/tools/sprites.mjs" "$W" "$PROJ/Assets/Sprites/$A" "${WIDTH:-2048}" "${PPU:-0}" || exit 1
S="$PROJ/Assets/Sprites/$A"; for k in color lit normal orm glow thickness; do magick "${S}_$k.png" -background '#30343c' -flatten -resize 900x900 "$W/_$k.png"; done
magick montage "$W"/_{color,lit,normal,orm,glow,thickness}.png -tile 3x -geometry +4+4 "$R/build/sprites/$A.jpg"
echo "$R/build/sprites/$A.jpg"; echo "sprites: $(wc -l < "$W/list.tsv") sprites in $(($(date +%s) - T0)) s"

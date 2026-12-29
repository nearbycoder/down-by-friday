#!/bin/bash
# Compile the .blood models in models/ against bloodshot, export GLBs into the Unity project and photograph them.
#   tools/models.sh                      all models: build, export to Assets/Models, one contact sheet
#   tools/models.sh radio toad           only these
#   tools/models.sh look radio           pictures only (4 sides, path traced)     VIEWS="30,14 210,14 30,60"  SIZE=640  SPP=64  ZOOM=2  MOOD=golden  ONLY=<part>
#   tools/models.sh export radio         GLB only (no GPU, seconds)
#   tools/models.sh textures [names]     PBR sets into Assets/Textures            PX=2048
#   tools/models.sh skies                HDR environments into Assets/Skies
#   tools/models.sh sheet [names]        how they look in Unity with the game's shaders (build/models/unity.jpg)
#   tools/models.sh build                only compile            tools/models.sh list
# BLOODSHOT=<checkout> picks the checkout (default build/bloodshot, copied from ~/idle8/bloodshot the first time). PROJ=<unity project>. NAME=<slug> if several games share a checkout.
. "$(dirname "$0")/os.sh"
set -uo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"; if [ -z "${PROJ:-}" ]; then for d in "$R/unity" "$R/game" "$R"; do [ -d "$d/Assets" ] && { PROJ="$d"; break; }; done; fi; PROJ="${PROJ:-$R/unity}"
B="${BLOODSHOT:-$R/build/bloodshot}"; W="$R/build/models"; mkdir -p "$W/shots" "$R/build"; N="${NAME:-kitmodels}"
if [ ! -d "$B" ]; then for s in "$HOME/idle8/bloodshot"; do [ -d "$s" ] && { echo "copying $s to $B"; clone "$s" "$B"; break; }; done; [ -d "$B" ] || { git clone --depth 1 https://github.com/anomalyco/bloodshot "$B" && (cd "$B" && ./scripts/bloodshot setup); }; fi
CMD=all; case "${1:-}" in look|export|textures|skies|build|list|sheet) CMD="$1"; shift;; esac; T0=$(date +%s)
X="$B/target/$N"; D="$B/src/examples/studies/$N"
build() {
  mkdir -p "$D"; rsync -rc --delete --include '*.blood' --exclude '*' "$R/models/" "$D/"; [ "$N" = kitmodels ] || sed -i "s/namespace bloodshot\.kitmodels/namespace bloodshot.$N/" "$D"/*.blood
  local h; h=$(cat "$D"/*.blood | sha1sum); [ -x "$X" ] && [ "$h" = "$(cat "$X.sha" 2>/dev/null)" ] && return 0
  (cd "$B" && ./scripts/bloodshot build "$N") || { echo "models: build failed"; exit 1; }; echo "$h" > "$X.sha"
}
if [ $CMD = sheet ]; then O="$W/unity.png"; PROJ="$PROJ" "$R/tools/unity.sh" Kit.EditorTools.AssetSheet.Run -out "$O" ${1:+-names "$(IFS=,; echo "$*")"} && magick "$O" -quality 90 "$W/unity.jpg" && echo "$W/unity.jpg"; exit; fi
build; [ $# -gt 0 ] && names=("$@") || mapfile -t names < <("$X" list 2>&1)
export_() { mkdir -p "$PROJ/Assets/Models" "$W/glb"; printf '%s\n' "${names[@]}" | xargs -P 6 -I{} "$X" export "$W/glb" {}; local bad=0; for n in "${names[@]}"; do [ -f "$W/glb/$n.glb" ] || { bad=1; continue; }; cmp -s "$W/glb/$n.glb" "$PROJ/Assets/Models/$n.glb" || install -m 644 "$W/glb/$n.glb" "$PROJ/Assets/Models/$n.glb"; done; return $bad; }
look() {
  local s="${SIZE:-480}" views=(${VIEWS:-28,14 118,14 208,14 28,65}) all=(); for n in "${names[@]}"; do local row=(); for v in "${views[@]}"; do local o="$W/shots/${n}_${v/,/_}.png"; rm -f "$o"
      (cd "$B" && "$X" --still "$o" --at f0 --size "${s}x$s" --scale 1 --set model="$n" --set yaw="${v%,*}" --set pitch="${v#*,}" --set spp="${SPP:-48}" --set zoom="${ZOOM:-1}" --set mood="${MOOD:-studio}" --set only="${ONLY:-all}" 2>&1 | grep -v "^still:"); [ -f "$o" ] && row+=("$o"); done
    [ ${#row[@]} -gt 0 ] && { magick montage "${row[@]}" -tile "${#row[@]}x" -geometry +3+3 -background '#101114' "$W/shots/$n.jpg"; echo "$W/shots/$n.jpg"; all+=("$W/shots/$n.jpg"); }; done
  [ ${#all[@]} -gt 1 ] && { magick montage "${all[@]}" -tile 1x -geometry +2+2 -background '#101114' "$W/shots/_sheet.jpg"; echo "$W/shots/_sheet.jpg"; }; return 0
}
case "$CMD" in
  build|list) [ $CMD = list ] && printf '%s\n' "${names[@]}";;
  export) export_ || exit 1;;
  look) look;;
  textures) O="$PROJ/Assets/Textures"; mkdir -p "$O" "$W/tex"; [ $# -gt 0 ] || names=(); "$X" textures "$W/tex" "${names[@]}" "${PX:-1024}" 2>&1 | tee "$W/tex/sizes.txt"
    [ "${PIPESTATUS[0]}" = 0 ] || exit 1; while read -r n _; do
      for m in albedo normal height thickness; do e=pam; [ $m = height ] || [ $m = thickness ] && e=pgm; magick "$W/tex/${n}_$m.$e" -alpha off -depth 8 -define png:compression-level=6 "$O/${n}_$m.png" & done
      # R occlusion, G roughness, B metal: the packing Kit/Lit wants. The separate files stay in build/models/tex.
      magick "$W/tex/${n}_ao.pgm" "$W/tex/${n}_rough.pgm" -size "${PX:-1024}x${PX:-1024}" xc:black -combine -set colorspace sRGB -depth 8 "$O/${n}_orm.png" & wait; done < "$W/tex/sizes.txt"
    magick montage "$O"/*_albedo.png -tile 7x -geometry 256x256+2+2 "$W/tex/_albedo.jpg"; echo "$W/tex/_albedo.jpg";;
  skies) mkdir -p "$PROJ/Assets/Skies"; "$X" skies "$PROJ/Assets/Skies";;
  all) export_ || exit 1; look;;
esac
echo "models: $CMD done in $(($(date +%s) - T0)) s"

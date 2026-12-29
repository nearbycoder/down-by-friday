#!/bin/bash
# Turns captures into the site's pictures and films.   site/build_media.sh [captures folder] [--press]
# Reads (png or jpg, mp4 or webm; anything missing is skipped and the old file stays):
#   scratch/captures/hero.mp4  hero.png            10 to 20 s of play at 1920x1080. Keep the building and the ball in the right two thirds: the title sits on the left
#   scratch/captures/town-0.png .. town-4.png      one per town      yard.png  the yard at dusk
#   scratch/captures/lab-1-off.png lab-1-on.png .. lab-12-*   one view twice, in the order of docs/GRAPHICS.md. Also found in docs/graphics (01-...-off.jpg)
#   trailer/out/trailer.mp4 (made by trailer/cut.sh) or scratch/captures/trailer.mp4, trailer.png for its poster
#   dist/*.zip and *.apk                           true sizes for media/sizes.json and press/game.json
# --press also writes press/card.jpg, loop.mp4, shot-1..4.jpg (from shot-1.png .. or the towns), logo.svg and docs/cover.jpg for the README.
. "$(cd "$(dirname "$0")/.." && pwd)/tools/os.sh"
set -euo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"; cd "$R"; C="scratch/captures"; PRESS=0; for a in "$@"; do [ "$a" = --press ] && PRESS=1 || C="$a"; done
M=site/media; W="$(mktemp -d)"; trap 'rm -rf "$W"' EXIT; mkdir -p "$M"; J="${THREADS:-6}"
find1() { local f; for f in "$@"; do for e in png jpg jpeg webp; do [ -f "$f.$e" ] && { echo "$f.$e"; return; }; done; done; return 0; }
film() { local f; for f in "$@"; do for e in mp4 webm mov mkv; do [ -f "$f.$e" ] && { echo "$f.$e"; return; }; done; done; return 0; }
pic() { magick -limit thread "$J" "$1" -auto-orient -strip -resize "$3^" -gravity "${5:-center}" -extent "$3" -sampling-factor 4:2:0 -interlace Plane -quality "${4:-82}" "$W/p.jpg"; mv "$W/p.jpg" "$2"; echo "$2  $(du -h --apparent-size "$2" | cut -f1)"; }
vid() { # in out width crf maxrate extra...
  local i="$1" o="$2" w="$3" q="$4" r="$5"; shift 5; ffmpeg -v error -y -i "$i" -threads "$J" -vf "scale=$w:-2:flags=lanczos,format=yuv420p" -c:v libx264 -preset slow -profile:v high -crf "$q" -maxrate "$r" -bufsize "$((2 * ${r%k}))k" -movflags +faststart "$@" "$W/v.mp4"; mv "$W/v.mp4" "$o"; echo "$o  $(du -h --apparent-size "$o" | cut -f1)"; }
# hero: silent, loops, at most 16 s
H="$(film "$C/hero")"; [ -n "$H" ] && vid "$H" $M/hero.mp4 1600 27 3400k -an -t 16
P="$(find1 "$C/hero")"; if [ -z "$P" ] && [ -n "$H" ]; then ffmpeg -v error -y -ss 0.1 -i "$H" -frames:v 1 "$W/hero.png"; P="$W/hero.png"; fi; [ -n "$P" ] && pic "$P" $M/hero.jpg 1920x1080 78
for i in 0 1 2 3 4; do f="$(find1 "$C/town-$i" "$C/town$i")"; [ -n "$f" ] && pic "$f" $M/town-$i.jpg 1120x700; done; f="$(find1 "$C/yard")"; [ -n "$f" ] && pic "$f" $M/yard.jpg 1440x810
# before and after
for n in $(seq 12); do p="$(printf %02d "$n")"; for s in off on; do f="$(find1 "$C/lab-$n-$s" "$C/lab-$p-$s")"; [ -z "$f" ] && f="$(find docs/graphics \( -name "$p*$s.*" -o -name "$n-*$s.*" \) 2>/dev/null | head -1 || true)"; [ -n "$f" ] && pic "$f" $M/lab-$n-$s.jpg 1440x810 80; done; done
# trailer
T="$(film trailer/out/trailer "$C/trailer")"; if [ -n "$T" ]; then vid "$T" $M/trailer.mp4 1920 23 6500k -c:a aac -b:a 160k -ac 2; P2="$(find1 "$C/trailer" trailer/out/poster)"; [ -z "$P2" ] && P2="$P"; [ -n "$P2" ] && pic "$P2" $M/trailer.jpg 1600x900 80; fi
# share image: the game with its sign on
if [ -n "$P" ]; then trailer/card.sh share "$W/share.png" 1200x630 "${SHARE:-$P}" && pic "$W/share.png" $M/share.jpg 1200x630 86; fi
# sizes
node -e '
const fs=require("fs"),v=process.env.VERSION||"1.0.0",s="down-by-friday",N={windows:"windows.zip",mac:"mac.zip",linux:"linux.zip",android:"android.apk"},files={},bytes={};
for(const k in N){files[k]=`${s}-${v}-${N[k]}`;try{bytes[k]=fs.statSync("dist/"+files[k]).size}catch{}}
if(!Object.keys(bytes).length)try{const o=JSON.parse(fs.readFileSync("site/media/sizes.json"));if(o.version===v)Object.assign(bytes,o.bytes)}catch{}
fs.writeFileSync("site/media/sizes.json",JSON.stringify({version:v,base:`https://github.com/nearbycoder/${s}/releases/download/v${v}/`,files,bytes})+"\n");
const g=JSON.parse(fs.readFileSync("press/game.json"));g.version=v;for(const k in N)g.downloads[k]={file:files[k],bytes:bytes[k]??null};fs.writeFileSync("press/game.json",JSON.stringify(g,null,2)+"\n");
console.log("sizes: "+(Object.entries(bytes).map(([k,b])=>k+" "+(b/1e6).toFixed(0)+" MB").join(", ")||"nothing in dist/ yet"))'
if [ $PRESS = 1 ]; then mkdir -p press docs
  K="$(find1 "$C/card" "$C/hero")"; [ -z "$K" ] && K="$P"; [ -n "$K" ] && pic "$K" press/card.jpg 1600x900 86; if [ -n "$P" ]; then trailer/card.sh cover "$W/cover.png" 1600x800 "${COVER:-$P}" && pic "$W/cover.png" docs/cover.jpg 1600x800 86; fi
  L="$(film "$C/loop" "$C/hero")"; [ -n "$L" ] && vid "$L" press/loop.mp4 1280 27 3000k -an -t 9
  for i in 1 2 3 4; do f="$(find1 "$C/shot-$i" "$C/town-$i")"; [ -n "$f" ] && pic "$f" press/shot-$i.jpg 1920x1080 86; done; cp site/img/logo.svg press/logo.svg 2>/dev/null || true; fi
BIG="$(find "$M" -size +24M)"; [ -z "$BIG" ] || { echo "too big for a web page: $BIG"; exit 1; }; echo "done. Now: node site/check.mjs"

# props.sh: cut-outs of the game's own models for the rooms of the site. name:az:el:width:height
cd "$(dirname "$0")/../.."; mkdir -p site/img
for p in "$@"; do IFS=: read n az el w h <<< "$p"; [ -f models/out/$n.bsm ] || { echo "no $n"; continue; }; scratch/site/cut scratch/site/$n.pam $w $h $az $el 1 models/out/$n.bsm 2>/dev/null; magick scratch/site/$n.pam -trim +repage -quality 82 -define webp:alpha-quality=90 site/img/p-$n.webp; echo "$n $(magick identify -format '%wx%h %b' site/img/p-$n.webp)"; done

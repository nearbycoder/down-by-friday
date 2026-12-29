#!/bin/bash
# Cuts the 35 second trailer from the clips in scratch/captures/trailer.   trailer/cut.sh [--draft] [clips folder]
# Writes trailer/out/trailer.mp4 and trailer/out/poster.png; a draft with slates in it is called draft.mp4, so that it cannot end up on the website. The plan is in shots.md. FPS=60 SIZE=1920x1080 THREADS=6 CRF=17
. "$(cd "$(dirname "$0")/.." && pwd)/tools/os.sh"
set -euo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"; cd "$R"; C=scratch/captures/trailer; DRAFT=0; for a in "$@"; do [ "$a" = --draft ] && DRAFT=1 || C="$a"; done
A=game/Assets/Audio/Resources/Audio; O=trailer/out; mkdir -p "$O/cards"; FPS="${FPS:-60}"; SIZE="${SIZE:-1920x1080}"; W=${SIZE%x*}; H=${SIZE#*x}; J="${THREADS:-6}"; T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
BAR=2.857143; TAIL=1.2      # mus_row: 84 beats a minute, 4/4
# clip | bars | in point in the clip | speed | card | card comes in after (s) | punch: 1 adds a short push-in on the cut
SHOTS=(
 "01-shed|1|0.5|1|one|0.7|0"
 "02-swing|1|0.5|1|two|0.5|0"
 "03-hit|1|0.5|1|||1"
 "04-row|1|0.5|1|wall|0.5|0"
 "05-wall|1|0.5|1|wait|1.3|1"
 "06-fall|1|0.5|1|||1"
 "07-yard|1|0.5|1|yard|0.5|0"
 "08-sea|0.5|0.5|1|||1"
 "09-goose|0.5|0.5|1|goose|0.25|0"
 "10-works|0.5|0.5|1|||1"
 "11-tower|0.5|0.5|1|||0"
 "12-city|1|0.5|1|storeys|0.5|0"
 "13-pause|1|0.5|1|friday|0.9|1"
 "14-end|1|0.5|1|end|0.35|0"
)
# sound | at (s) | gain. The first file that exists is used
SOUNDS=(
 "engine_start_1|0|0.5" "loop_engine_idle|0.6|0.35" "loop_chain_run|3.0|0.3" "chain_taut_1|4.4|0.7" "swoosh_2|5.3|0.8" "hit_timber_1|5.71|1.0" "break_timber_1|5.75|0.9" "collapse_small_1|6.9|0.9"
 "swoosh_3|11.0|0.8" "hit_brick_1|11.43|1.0" "break_brick_1|11.47|0.9" "tick_stress_1|12.2|0.8" "creak_timber_1|12.6|0.9" "tick_stress_3|13.1|0.8" "crack_concrete_1|13.7|0.7" "collapse_medium_1|14.29|1.0" "thud_heavy_2|14.9|0.9" "piano_smash_1|16.2|0.9"
 "purchase_1|18.6|0.8" "piano_smash_2|20.0|1.0" "honk_1|21.9|0.9" "dynamite_1|22.86|1.0" "groan_steel_1|24.2|0.7" "collapse_medium_2|24.5|0.8" "hit_glass_1|28.57|0.9" "thud_heavy_1|28.57|1.0" "groan_steel_2|29.4|0.8" "tick_stress_4|30.4|0.8" "kettle_1|32.0|0.3"
)
NAME=trailer; miss=(); for s in "${SHOTS[@]}"; do n="${s%%|*}"; [ -f "$C/$n.mp4" ] || miss+=("$n.mp4"); done
if [ ${#miss[@]} -gt 0 ]; then echo "missing in $C: ${miss[*]}"; [ $DRAFT = 1 ] || { echo "film them (trailer/shots.md) or use --draft"; exit 1; }; NAME=draft; fi
at=0; : > "$T/list"; i=0; N=${#SHOTS[@]}
for s in "${SHOTS[@]}"; do IFS='|' read -r n bars in speed card after punch <<< "$s"; i=$((i + 1))
  # whole frames, counted from the start, so that nothing drifts away from the music
  read -r f0 f1 at < <(awk -v a="$at" -v b="$bars" -v B=$BAR -v F="$FPS" -v l="$([ $i = "$N" ] && echo $TAIL || echo 0)" 'BEGIN{z=a+b*B+l;printf "%d %d %.6f\n",a*F+.5,z*F+.5,z}'); F=$((f1 - f0)); D=$(awk -v f=$F -v r="$FPS" 'BEGIN{printf "%.4f",f/r}')
  if [ -f "$C/$n.mp4" ]; then IN=(-ss "$in" -i "$C/$n.mp4"); else IN=(-f lavfi -i "gradients=s=${SIZE}:r=$FPS:c0=0x6b5a45:c1=0x241c16:x0=0:y0=0:x1=$W:y1=$H:d=20"); fi
  V="[0:v]setpts=(PTS-STARTPTS)/$speed,fps=$FPS,scale=$W:$H:force_original_aspect_ratio=increase:flags=lanczos,crop=$W:$H,tpad=stop_mode=clone:stop_duration=6"
  [ "$punch" = 1 ] && V="$V,zoompan=z='1+0.05*max(0,1-on/($FPS*0.35))':x='iw/2-iw/zoom/2':y='ih/2-ih/zoom/2':d=1:s=${SIZE}:fps=$FPS"
  [ $i = 1 ] && V="$V,fade=t=in:st=0:d=0.5"; [ $i = "$N" ] && V="$V,fade=t=out:st=$(awk -v d="$D" 'BEGIN{print d-0.7}'):d=0.7"
  if [ -n "$card" ]; then P="$O/cards/$card-$SIZE.png"; { [ -s "$P" ] && [ "$P" -nt trailer/cards.html ]; } || trailer/card.sh "$card" "$P" "$SIZE"
    IN+=(-loop 1 -framerate "$FPS" -t "$D" -i "$P"); out=$(awk -v d="$D" 'BEGIN{print d-0.18}'); [ $i = "$N" ] && out=99
    V="$V[v];[1:v]format=rgba,fade=t=in:st=$after:d=0.12:alpha=1,fade=t=out:st=$out:d=0.14:alpha=1[c];[v][c]overlay=x=0:y='if(lt(t,$after),40,40*pow(max(0,1-(t-$after)/0.22),3))':eval=frame:format=auto"; fi
  ffmpeg -v error -y "${IN[@]}" -filter_complex "$V,format=yuv420p[o]" -map '[o]' -an -frames:v "$F" -threads "$J" -c:v libx264 -preset veryfast -crf 12 "$T/$i.mp4"; echo "file '$T/$i.mp4'" >> "$T/list"; echo "  $n  $D s${card:+  card: $card}"
done
ffmpeg -v error -y -f concat -safe 0 -i "$T/list" -c copy "$T/v.mp4"; L=$at
# music in layers, then the noises
snd() { local x; for x in $1; do [ -f "$A/$x.ogg" ] && { echo "$A/$x.ogg"; return; }; done; return 0; }
IN=(); G=""; M=""; k=0; add() { IN+=(-i "$1"); G="$G[$k:a]aformat=sample_rates=48000:channel_layouts=stereo,$2[a$k];"; M="$M[a$k]"; k=$((k + 1)); }
b() { awk -v n="$1" -v B=$BAR 'BEGIN{printf "%.4f",n*B}'; }
[ -f "$A/mus_row_bed.ogg" ] || { echo "no music yet: $A/mus_row_bed.ogg"; exit 1; }
add "$A/mus_row_bed.ogg" "volume=1.5"; add "$A/mus_row_rhythm.ogg" "volume='if(lt(t,$(b 2)),0,if(lt(t,$(b 10)),1.5,if(lt(t,$(b 11)),0,1.2)))':eval=frame"; add "$A/mus_row_melody.ogg" "volume='if(lt(t,$(b 5)),0,if(lt(t,$(b 10)),1.5,if(lt(t,$(b 11)),0,1.4)))':eval=frame"
for s in "${SOUNDS[@]}"; do IFS='|' read -r f t g <<< "$s"; p="$(snd "$f")"; [ -n "$p" ] || { echo "  no sound: $f"; continue; }; ms=$(awk -v t="$t" 'BEGIN{printf "%d",t*1000}'); add "$p" "atrim=0:2.6,afade=t=out:st=2:d=0.6,volume=$g,adelay=$ms:all=1"; done
ffmpeg -v error -y "${IN[@]}" -filter_complex "$G${M}amix=inputs=$k:normalize=0:duration=longest,atrim=0:$L,afade=t=out:st=$(awk -v l="$L" 'BEGIN{print l-1.4}'):d=1.4,loudnorm=I=-15:TP=-1.5:LRA=9,aresample=48000[o]" -map '[o]' -c:a pcm_s16le "$T/a.wav"
ffmpeg -v error -y -i "$T/v.mp4" -i "$T/a.wav" -map 0:v -map 1:a -threads "$J" -c:v libx264 -preset medium -crf "${CRF:-17}" -profile:v high -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart -shortest "$O/$NAME.mp4"
ffmpeg -v error -y -ss "${POSTER:-15.6}" -i "$O/$NAME.mp4" -frames:v 1 "$O/$([ $NAME = draft ] && echo draft || echo poster).png"
echo "$O/$NAME.mp4  $(ffprobe -v error -show_entries format=duration -of csv=p=0 "$O/$NAME.mp4") s  $(du -h --apparent-size "$O/$NAME.mp4" | cut -f1)"

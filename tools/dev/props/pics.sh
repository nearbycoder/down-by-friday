#!/bin/bash
# pics.sh sheet name... : photographs and a contact sheet, no build
cd $HOME/Sites/down-by-friday; export LOOK_SIZE=${LOOK_SIZE:-480x420} LOOK_SPP=${LOOK_SPP:-12}; sh=$1; shift
f=(); for n in "$@"; do f+=(/dev/shm/dbf-props-tmp/$n.png); done; rm -f "${f[@]}"
printf "%s\n" "$@" | xargs -P 6 -I{} sh -c "/dev/shm/dbf-props2/target/dbf_props look {} /dev/shm/dbf-props-tmp/{}.png ${VIEW:-20 8} >/dev/null 2>&1"
magick montage "${f[@]}" -tile ${TILE:-5}x -geometry +2+2 -quality 90 scratch/props/$sh.jpg; date

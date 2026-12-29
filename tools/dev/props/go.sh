#!/bin/bash
# go.sh name... : build, photograph each, contact sheet scratch/props/sheet.jpg
cd $HOME/Sites/down-by-friday; export BLOODSHOT=/dev/shm/dbf-props2 BLOOD_CACHE_DIR=/dev/shm/dbf-props-cache2 XDG_CACHE_HOME=/dev/shm/dbf-props-xdg TMPDIR=/dev/shm/dbf-props-tmp LOOK_SIZE=${LOOK_SIZE:-640x520} LOOK_SPP=${LOOK_SPP:-24}
sh=$1; shift
models/build.sh props "$@" 2>&1 | grep -v "^ *|$" | cut -c1-420 | head -60
f=(); for n in "$@"; do f+=(scratch/props/$n.png); done; rm -f "${f[@]}"
printf "%s\n" "$@" | xargs -P 5 -I{} sh -c "$BLOODSHOT/target/dbf_props look {} scratch/props/{}.png ${VIEW:-22 12} >/dev/null 2>&1"
magick montage -label '%t' "${f[@]}" -tile ${TILE:-4}x -geometry 480x+3+3 scratch/props/$sh.jpg; date

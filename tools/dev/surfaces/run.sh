#!/bin/bash
# run.sh <binary> <jobs> names...   bakes to a side folder and moves each finished set into place
cd ~/Sites/down-by-friday/scratch/surfaces; B=$1; J=$2; shift 2; O=~/Sites/down-by-friday/models/out/tex; T=$(mktemp -d ./t.XXXX); export B O T
one() { n=$1; case $n in noise_rgba|dust_puff|smoke_puff|spark|caustics|ripple_normal|clouds|broken_edge|sky_*) k=extra;; *) k=bake;; esac; ./$B $k $T prev $n 2>&1 && mv -f $T/${n}_*.png $T/$n.png $O/ 2>/dev/null; }
export -f one; printf "%s\n" "$@" | xargs -P $J -I{} bash -c 'one {}'; rm -rf $T; echo ALLDONE

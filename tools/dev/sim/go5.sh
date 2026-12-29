#!/bin/sh
cd "$HOME/Sites/down-by-friday"; rm -f scratch/sim/go5.done; scratch/sim/build.sh > scratch/sim/go5.log 2>&1
s() { scratch/sim/shot.sh "$@" >> scratch/sim/go5.log 2>&1; }
scratch/sim/t.sh --secs 120 --threads 5 > scratch/sim/tests.log 2>&1 &
s --bp row --out scratch/sim/d3.png --from 1 --to 24 --n 12 --tip 10.5 --ball .84,4 --cols 3 --w 560 &
wait
touch scratch/sim/go5.done

#!/bin/sh
cd "$HOME/Sites/down-by-friday"; rm -f scratch/sim/go3.done; scratch/sim/build.sh > scratch/sim/go3.log 2>&1
s() { scratch/sim/shot.sh "$@" >> scratch/sim/go3.log 2>&1; }
s --bp stack --input none --cut "-1,-1,1,1.5@1" --out scratch/sim/b4.png --from 1 --to 8 --n 12 &
s --bp tower8 --input none --cut "-1,-1,1,2.5@1" --tip 22 --stress --out scratch/sim/b8.png --from .5 --to 6 --n 12 &
s --bp row --out scratch/sim/b3.png --from 1 --to 24 --n 12 --tip 10.5 --ball .84,4 --cols 3 --w 560 &
s --bp shed --out scratch/sim/b1.png --from 1 --to 15 --n 12 --log &
wait
scratch/sim/t.sh --secs 120 --threads 5 > scratch/sim/tests.log 2>&1
touch scratch/sim/go3.done

#!/bin/sh
cd "$HOME/Sites/down-by-friday"; rm -f scratch/sim/go4.done; scratch/sim/build.sh > scratch/sim/go4.log 2>&1
s() { scratch/sim/shot.sh "$@" >> scratch/sim/go4.log 2>&1; }
scratch/sim/t.sh --secs 120 --threads 4 > scratch/sim/tests.log 2>&1 &
s --bp stack --input none --cut "-1,-1,1,1.5@1" --out scratch/sim/c4.png --from 1 --to 8 --n 12 &
s --bp tower8 --input none --cut "-1,-1,1,2.5@1" --tip 22 --stress --out scratch/sim/c8.png --from .5 --to 6 --n 12 &
wait
s --bp row --out scratch/sim/c3.png --from 1 --to 24 --n 12 --tip 10.5 --ball .84,4 --cols 3 --w 560 &
s --bp office --out scratch/sim/c2.png --from 1 --to 24 --n 12 --tip 24 --ball 1.36,17 --set "Winch=true,WinchSpeed=6,TipSpeed=9,TipAccel=18" --cols 6 &
wait
touch scratch/sim/go4.done

#!/bin/sh
cd "$HOME/Sites/down-by-friday"; scratch/sim/build.sh > scratch/sim/go1.log 2>&1
(scratch/sim/shot.sh --bp chimney --input none --cut "-1,-1,1,1.5@1" --out scratch/sim/ch.png --from 0 --to 9 --n 12 >> scratch/sim/go1.log 2>&1) &
(scratch/sim/shot.sh --bp tower8 --input none --tip 22 --cut "-1,-1,1,2.5@1" --out scratch/sim/t8.png --from 0.5 --to 10 --n 12 >> scratch/sim/go1.log 2>&1) &
scratch/sim/t.sh --secs 60 --threads 5 > scratch/sim/tests.log 2>&1
wait; echo done >> scratch/sim/go1.log

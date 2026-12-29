#!/bin/sh
cd "$HOME/Sites/down-by-friday"; rm -f scratch/sim/go2.done; scratch/sim/build.sh > scratch/sim/go2.log 2>&1
s() { scratch/sim/shot.sh "$@" >> scratch/sim/go2.log 2>&1; }
s --bp chapel --out scratch/sim/a1.png --from 0 --to 12 --n 8 --tip 14 --ball .7,2.2 &
s --bp endhouse --out scratch/sim/a2.png --from 1 --to 12 --n 12 --tip 10.5 --ball .68,2.2 &
s --bp row --out scratch/sim/a3.png --from 1 --to 12 --n 12 --tip 10.5 --ball .68,2.2 --cols 3 --w 560 &
wait
s --bp chimney --input none --cut "-1,-1,1,1.5@1" --out scratch/sim/a4.png --from 1 --to 8 --n 12 &
s --bp cooling --out scratch/sim/a5.png --from 1 --to 16 --n 12 --tip 24 --ball 1.16,10.5 --set "Winch=true,WinchSpeed=6" &
scratch/sim/t.sh --secs 60 --threads 4 > scratch/sim/tests.log 2>&1 &
wait; touch scratch/sim/go2.done

#!/bin/bash
# One editor that stays open on the frozen copy, for quick pictures and checks.
#   tools/labd.sh start                     opens it in the background (log: scratch/lab/server.log)
#   tools/labd.sh run <Type.Method> [args]  brings the copy up to date, compiles, runs the method, prints what it said.   SYNC=0 leaves the copy as it is.   WAIT=600 seconds
#   tools/labd.sh stop
. "$(dirname "$0")/os.sh"
R="$(cd "$(dirname "$0")/.." && pwd)"; L="${DBF_LAB:-$HOME/idle8/work-dbf/lab}"; O="$L/LabOrders"; mkdir -p "$O/in" "$O/out" "$R/scratch/lab"
order() { local id; id="$(date +%s)-$$-$1"; shift; printf '%s\n' "$@" > "$O/in/.$id"; mv "$O/in/.$id" "$O/in/$id.txt"; local t=0; while [ ! -f "$O/out/$id.txt" ]; do sleep .3; t=$((t + 1)); [ $t -gt $((${WAIT:-600} * 3)) ] && { echo "no answer"; rm -f "$O/in/$id.txt"; return 9; }; [ $((t % 20)) = 0 ] && ! pgrep -f "projectPath $L .*-labServer" >/dev/null && { echo "the lab editor is not running"; tail -5 "$R/scratch/lab/server.log"; rm -f "$O/in/$id.txt"; return 8; }; done; cat "$O/out/$id.txt"; tail -1 "$O/out/$id.txt" | grep -q "^ok"; local c=$?; rm -f "$O/out/$id.txt"; return $c; }
case "$1" in
  start) pgrep -f "projectPath $L .*-labServer" >/dev/null && { echo "already open"; exit; }; rm -f "$O"/in/* "$O"/out/* "$O/alive"; SYNC_ONLY=1 "$R/tools/lab.sh" || exit 1; NOQUIT=1 SYNC=0 LOG="$R/scratch/lab/server.log" python3 -c 'import subprocess,sys,os; subprocess.Popen(sys.argv[2:],stdout=open(sys.argv[1],"w"),stderr=subprocess.STDOUT,stdin=subprocess.DEVNULL,start_new_session=True)' "$R/scratch/lab/server.txt" "$R/tools/lab.sh" DBF.EditorTools.LabServer.Start -labServer; echo "opening";;
  run) shift; [ "${SYNC:-1}" = 0 ] || { SYNC_ONLY=1 "$R/tools/lab.sh" || exit 1; order a refresh || exit 1; }; order b "$@";;
  stop) order c quit;;
  *) sed -n 2,6p "$0"; exit 2;;
esac

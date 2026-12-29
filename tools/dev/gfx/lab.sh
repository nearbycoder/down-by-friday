#!/bin/bash
# like tools/lab.sh, but only the parts the building pictures need, so nobody's half-written file stops it
R=$HOME/Sites/down-by-friday; L="/dev/shm/dbf-unity/lab"; exec 8>"$L.lock"; echo "wait $(date +%T)"; flock -w 1800 8 || exit 75; echo "got lock $(date +%T)"
while [ ! -d $L/Library ] || { [ -f $L/Temp/UnityLockfile ] && fuser -s $L/Temp/UnityLockfile 2>/dev/null; }; do sleep 1; done; echo "free $(date +%T)"
rsync -a --delete --exclude '/Kit/' --exclude '*.gen.csproj' $R/game/Assets/ $L/Assets/; rsync -a --exclude '*.gen.csproj' $R/game/Assets/Kit/ $L/Assets/Kit/
rm -rf $L/Assets/Game/{Game,Pilot,Sound,CraneView,Controls,ZStub}.cs* $L/Assets/UI $L/Assets/UI.meta $L/Assets/Gfx/Place* $L/Assets/Gfx/{Fx,Light}* ; for f in $L/Assets/Editor/*.cs; do case $f in */GfxLab.cs|*/ModelBake.cs|*/SurfacePack.cs) ;; *) rm -f $f $f.meta;; esac; done
PROJ="$L" LOG=/dev/shm/dbf-unity/gfx/lab.log $R/tools/unity.sh "$@" 8>&-; echo "done $(date +%T)"

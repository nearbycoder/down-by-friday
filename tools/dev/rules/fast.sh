#!/bin/sh
# fast.sh [site]: compile the bot straight with csc, no msbuild. Output scratch/rules/out/bot.dll
cd $HOME/Sites/down-by-friday || exit 1
D=$HOME/Unity/Hub/Editor/7000.0.0b2/Editor/Data/DotNetSdk; CSC=$HOME/Unity/Hub/Editor/7000.0.0b2/Editor/Data/DotNetSdk/sdk/10.0.303/Roslyn/bincore/csc.dll; FW=$HOME/Unity/Hub/Editor/7000.0.0b2/Editor/Data/DotNetSdk/shared/Microsoft.NETCore.App/10.0.11
SRC="headless/bot/*.cs game/Assets/Rules/*.cs game/Assets/Sim/Contract.cs"; DEF=""; OUT=scratch/rules/out/bot.dll
[ "$1" = site ] && { SRC="headless/bot/*.cs game/Assets/Rules/*.cs game/Assets/Sim/*.cs"; DEF="-d:WITH_SITE"; OUT=scratch/rules/out/botsite.dll; }
R=""; for f in $FW/System*.dll $FW/netstandard.dll $FW/mscorlib.dll; do case $f in *Native*) ;; *) R="$R -r:$f";; esac; done
$D/dotnet $CSC -nologo -noconfig -nostdlib -o+ -unsafe -langversion:latest -nowarn:CS1591,CS8632,CS0436,CS1701 $DEF -out:$OUT $R $SRC 2>&1 | grep -E "error" | sort -u | cut -c1-240 | head -${ERR:-10}
V=$(basename $FW); echo "{\"runtimeOptions\":{\"tfm\":\"net10.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$V\"}}}" > ${OUT%.dll}.runtimeconfig.json
ls -la --time-style=+%H:%M:%S $OUT

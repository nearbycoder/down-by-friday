#!/bin/sh
# straight to the compiler: msbuild is too slow on a busy machine
cd "$HOME/Sites/down-by-friday"; U="$HOME/Unity/Hub/Editor/7000.0.0b2/Editor/Data/DotNetSdk"; R=$(ls -d $U/packs/Microsoft.NETCore.App.Ref/*/ref/net10.0)
refs=""; for r in System.Runtime System.Collections System.Collections.Concurrent System.Linq System.Console System.IO.Compression System.Threading System.Threading.Tasks.Parallel System.Memory System.Runtime.Extensions System.Diagnostics.Process System.Threading.Thread System.Runtime.InteropServices; do [ -f $R/$r.dll ] && refs="$refs -r:$R/$r.dll"; done
O=scratch/sim/bin; $U/dotnet $U/sdk/*/Roslyn/bincore/csc.dll -nologo -noconfig -nostdlib+ -optimize+ -unsafe+ -langversion:latest -nowarn:CS0649,CS0414,CS8632 -main:Program -out:$O/new.dll $refs game/Assets/Sim/*.cs headless/shot/*.cs headless/tests/*.cs < /dev/null > scratch/sim/build.log 2>&1
grep -E "error" scratch/sim/build.log | sort -u | head -20; grep -q error scratch/sim/build.log || { mv $O/new.dll $O/simtests.dll; echo ok; }

#!/bin/sh
# quick compile without msbuild: fast.sh <out.dll> files...
SDK="$HOME/Unity/Hub/Editor/7000.0.0b2/Editor/Data/DotNetSdk"; CSC=$(ls $SDK/sdk/*/Roslyn/bincore/csc.dll | head -1); FW=$(ls -d $SDK/shared/Microsoft.NETCore.App/* | head -1); O=$1; shift
REFS=""; for r in System.Private.CoreLib System.Runtime System.Collections System.Linq System.Console System.Threading System.Threading.Tasks.Parallel System.Diagnostics.Process System.Runtime.Extensions System.ComponentModel.Primitives System.Memory System.Collections.Concurrent System.Runtime.InteropServices System.Text.Encoding.Extensions System.IO.Compression; do REFS="$REFS -r:$FW/$r.dll"; done
$SDK/dotnet exec $CSC -nologo -noconfig -nostdlib -unsafe -optimize+ -langversion:latest -nowarn:CS1591,CS8632,CS0649,CS0414,CS1701 -out:$O $REFS "$@" && cat > ${O%.dll}.runtimeconfig.json <<X
{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"},"configProperties":{"System.Globalization.Invariant":true}}}
X

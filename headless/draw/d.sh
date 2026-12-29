#!/bin/sh
# Build and draw. Same arguments as the program: ./d.sh [ids...] [--check] [--overtime n]
cd "$(dirname "$0")" && ../../tools/dotnet.sh build . -c Release -v q 2>&1 | grep -E " error |rror\(s\)" | sort -u | grep -v "0 Error" | head -20
exec ../../tools/dotnet.sh bin/Release/net10.0/dbf-draw.dll "$@"

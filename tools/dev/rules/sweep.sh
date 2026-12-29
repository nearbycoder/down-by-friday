#!/bin/sh
# sweep.sh <ids> <settings>
cd "$(dirname "$0")/../../headless/bot" || exit 1
[ "$3" = nobuild ] || nice -n 5 timeout 100 ../../tools/dotnet.sh build -c Release -p:WithSite=true -o bin/site 2>&1 | grep -E "error" | sort -u | cut -c1-200 | head -5
timeout 75 ../../tools/dotnet.sh bin/site/DBF.Bot.dll sweep "$1" "$2" | sort; date

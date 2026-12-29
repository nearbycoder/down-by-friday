#!/bin/sh
# shot.sh page.html out.png w h
d=$(mktemp -d); google-chrome-stable --headless=new --disable-gpu --no-first-run --user-data-dir=$d --allow-file-access-from-files --hide-scrollbars --force-device-scale-factor=1 --default-background-color=00000000 --window-size=$3,$4 --screenshot=$2 --virtual-time-budget=2500 file://$(realpath $1) >/dev/null 2>&1; rm -rf $d; ls -la $2

#!/bin/bash
# One card as a picture:   trailer/card.sh <name> <out.png> [WIDTHxHEIGHT] [background picture]
# Names: title share cover monday tuesday wednesday thursday friday one two wall wait yard goose storeys end. Without a background the PNG is transparent.
. "$(cd "$(dirname "$0")/.." && pwd)/tools/os.sh"
set -euo pipefail; T="$(cd "$(dirname "$0")" && pwd)"; S="${3:-1920x1080}"; O="$(realpath -m "$2")"; Q="card=$1"; [ -n "${4:-}" ] && Q="$Q&bg=file://$(realpath "$4")"
P="$(mktemp -d)"; trap 'rm -rf "$P" 2>/dev/null || true' EXIT; rm -f "$O"; mkdir -p "$(dirname "$O")"
C0=google-chrome-stable; [ -x "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" ] && C0="/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
"${CHROME:-$C0}" --headless=new --user-data-dir="$P" --no-first-run --hide-scrollbars --allow-file-access-from-files --default-background-color=00000000 --virtual-time-budget=2500 --window-size="${S/x/,}" --screenshot="$O" "file://$T/cards.html?$Q" >/dev/null 2>&1 & C=$!
# Chrome sometimes writes the picture and then does not leave
for _ in $(seq 300); do sleep 0.3; if [ -s "$O" ]; then sleep 0.4; break; fi; kill -0 $C 2>/dev/null || break; done; kill $C 2>/dev/null || true; wait $C 2>/dev/null || true
[ -s "$O" ] || { echo "card $1 failed"; exit 1; }

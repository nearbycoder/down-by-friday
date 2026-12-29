#!/bin/sh
# Makes every sound in the game from nothing. Needs uv and ffmpeg. About two minutes on a quiet machine.
# Results go to game/Assets/Audio/Resources/Audio; the list of loop lengths the player needs is music.txt.
set -e
cd "$(dirname "$0")"
V=../scratch/audio/venv
[ -x $V/bin/python ] || { mkdir -p ../scratch/audio; uv venv -q --python 3.12 $V; uv pip install -q --python $V/bin/python numpy scipy soundfile numba pillow; }
export OMP_NUM_THREADS=1 OPENBLAS_NUM_THREADS=1
$V/bin/python sfx.py "$@"
[ $# -gt 0 ] || $V/bin/python music.py
$V/bin/python check.py

#!/bin/bash
# Development only: takes over newer pieces of the owner's private starter kit. The copy in this repo is what builds.
K="${1:-$HOME/idle8/kit}"; R="$(cd "$(dirname "$0")/.." && pwd)"
rsync -a --exclude 'Scenes' "$K/unity/Assets/Kit/" "$R/game/Assets/Kit/"; [ -d "$K/unity/Assets/WebGLTemplates" ] && rsync -a "$K/unity/Assets/WebGLTemplates/" "$R/game/Assets/WebGLTemplates/"; [ -d "$K/unity/Assets/Plugins" ] && rsync -a "$K/unity/Assets/Plugins/" "$R/game/Assets/Plugins/"
rsync -a --exclude kit_sync.sh --exclude lab.sh --exclude dotnet.sh "$K/tools/" "$R/tools/"

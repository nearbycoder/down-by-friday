#!/bin/bash
# Hands a group's finished models over: commits only that group's sources and the named exports, brings the branch up to date and pushes. Safe to run from several places in one checkout.
#   models/give.sh <group> "<what is new, in plain words>" <name> [name...]        names of models/out/<name>.bsm
set -euo pipefail; cd "$(dirname "$0")/.."; G=$1; M=$2; shift 2; F=("models/$G"); for n in "$@"; do [ -s "models/out/$n.bsm" ] || { echo "models/out/$n.bsm is missing"; exit 2; }; F+=("models/out/$n.bsm"); done
exec 9>"$(git rev-parse --git-dir)/give.lock"; if command -v flock >/dev/null; then flock 9; else perl -e 'open(my $f, ">&=9"); flock($f, 2)'; fi
git add -A -- "${F[@]}"; git diff --cached --quiet -- "${F[@]}" && { echo "nothing new"; exit 0; }
git commit -q -m "$M" -m "Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>" -- "${F[@]}"
# a merge, not a rebase: a rebase would lift the unfinished work of everyone else in this folder off the disk for a moment
for i in 1 2 3; do git fetch -q && git merge -q --no-edit FETCH_HEAD && git push -q && { git log --oneline -1; exit 0; }; sleep 2; done; echo "could not push"; exit 1

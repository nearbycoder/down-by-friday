#!/bin/bash
export BLOODSHOT=/dev/shm/dbf-props2 BLOOD_CACHE_DIR=/dev/shm/dbf-props-cache2 XDG_CACHE_HOME=/dev/shm/dbf-props-xdg TMPDIR=/dev/shm/dbf-props-tmp; mkdir -p $BLOOD_CACHE_DIR $XDG_CACHE_HOME $TMPDIR
cd $HOME/Sites/down-by-friday; models/build.sh props "$@" > scratch/props/b2.log 2>&1; date >> scratch/props/b2.log

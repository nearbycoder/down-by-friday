#!/bin/bash
# go.sh names...  build then look at each
export BLOODSHOT=/dev/shm/dbf-crane; R=~/Sites/down-by-friday; cd $R/models
./build.sh crane "$@" > $R/scratch/crane/b.log 2>&1; grep -v "^ok" $R/scratch/crane/b.log | tail -30

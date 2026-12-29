#!/bin/bash
cd $HOME/Sites/down-by-friday; export BLOODSHOT=/dev/shm/dbf-keeps/bs BLOOD_CACHE_DIR=/dev/shm/dbf-keeps/blood TMPDIR=/dev/shm/dbf-keeps
rm -f scratch/keeps/done; date > scratch/keeps/b2.log; models/build.sh keeps "$@" >> scratch/keeps/b2.log 2>&1; echo "exit $?" >> scratch/keeps/b2.log; date >> scratch/keeps/b2.log; touch scratch/keeps/done

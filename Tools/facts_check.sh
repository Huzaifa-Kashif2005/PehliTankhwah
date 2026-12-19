#!/bin/bash
# Plays only the ending, N times, and reports any freeze:  bash Tools/facts_check.sh 3
cd "$(dirname "$0")/.."; R=$(cygpath -w "$PWD")
for i in $(seq 1 "$1"); do
  timeout 480 ./Build/Test/PehliTankhwah.exe -autoplay give -from 9 -shots "$R\\Logs\\facts$i" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "$R\\Logs\\facts$i.log" >/dev/null 2>&1; echo "run $i exit $?"
  grep -E "^\[AutoPlay|^Footage|Exception" "Logs/facts$i.log"
done

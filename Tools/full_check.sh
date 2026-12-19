#!/bin/bash
# Rebuild box scenes, run all tests, build the test .exe and let it play itself. Usage: full_check.sh give|refuse
cd "$(dirname "$0")/.."; PY="/c/Program Files/Python312/python.exe"; R=$(cygpath -w "$PWD")
bash Tools/unity.sh method PehliTankhwah.EditorTools.GreyBoxBuilder.BuildAll; grep -E "error CS|grey-box scenes built" Logs/build.log | sort -u
bash Tools/unity.sh tests; "$PY" Tools/report.py; grep -E "^\[ChaseTest" Logs/tests.log
bash Tools/unity.sh method PehliTankhwah.EditorTools.GameBuild.Test; grep -E "error CS|^Build (Succeeded|Failed)" Logs/build.log
rm -rf Logs/shots
timeout 900 ./Build/Test/PehliTankhwah.exe -autoplay "$1" -shots "$R\\Logs\\shots" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "$R\\Logs\\play.log"; echo "play exit $?"
grep -E "^\[AutoPlay|Exception|Sound not found" Logs/play.log
"$PY" Tools/sheet.py | tail -1

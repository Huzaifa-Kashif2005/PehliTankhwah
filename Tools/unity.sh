#!/bin/bash
# Usage: Tools/unity.sh method Class.Method | tests
cd "$(dirname "$0")/.."; R=$(cygpath -w "$PWD"); U="/c/Program Files/Unity/Hub/Editor/6000.6.11f1/Editor/Unity.exe"
if [ "$1" = tests ]; then
  "$U" -batchmode -projectPath "$R" -runTests -testPlatform PlayMode -testResults "$R\\Logs\\tests.xml" -logFile "$R\\Logs\\tests.log" > /dev/null 2>&1; echo "exit $?"
else
  "$U" -batchmode -quit -projectPath "$R" -executeMethod "$2" -logFile "$R\\Logs\\build.log" > /dev/null 2>&1; echo "exit $?"
fi

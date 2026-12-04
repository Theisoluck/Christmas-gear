#!/bin/bash
# Uso: run-tests.sh EditMode|PlayMode
R="$(cd "$(dirname "$0")/.." && pwd -W)"
W="$R/.superpowers/sdd/2026-11-24-nivel-bosque-jugable"
"/c/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Unity.exe" -batchmode -projectPath "$R" -runTests -testPlatform "$1" -testResults "$W/$1.xml" -logFile "$W/$1.log" < /dev/null
code=$?
echo "exit=$code"
grep -o 'total="[0-9]*" passed="[0-9]*" failed="[0-9]*"' "$W/$1.xml" 2>/dev/null | head -1
grep -E "error CS" "$W/$1.log" | sort -u | head -20
exit $code

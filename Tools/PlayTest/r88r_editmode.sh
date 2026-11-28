#!/usr/bin/env bash
# Round 88r: EditMode test classes one at a time on the STAGE's editor (never the open one); prints each summary and
# the failures. Usage (from the stage): bash Tools/PlayTest/r88r_editmode.sh <Class> [Class ...]
set -u
cd "$(dirname "$0")/../.." || exit 1
export MSYS_NO_PATHCONV=1
grep -q '^  productName: Tower defense stage' ProjectSettings/ProjectSettings.asset || { echo "not the stage" >&2; exit 1; }
here="$(cygpath -w "$(pwd)")"
u() { UNITY_PROJECT_PATH="$here" unity command "$@" 2>&1; }
for cls in "$@"; do
  u run_tests --mode EditMode --filter "$cls" --async_tests true --result-only >/dev/null
  sleep 4
  for i in $(seq 1 240); do
    s=$(u test_status --result-only)
    echo "$s" | grep -q '"status": "completed"' && break
    sleep 3
  done
  echo "== $cls: $(echo "$s" | tr -d '\n ' | grep -o '"summary":{[^}]*}' | cut -c1-160)"
  echo "$s" | grep -B2 -A3 '"Status": "Failed"' | grep '"FullName"\|"Message"' | cut -c1-500
done

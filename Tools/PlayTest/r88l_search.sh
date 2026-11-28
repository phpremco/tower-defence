#!/usr/bin/env bash
# Round 88l: the plan search of one campaign node on the stage's editor, with the round 88k pitfall handled: the search
# hangs the editor after it has written its plans, so this waits for plans_summary.txt, stops the stage's editor and the
# run_tests client, and starts the editor again (with graphics, for stills).
#   bash Tools/PlayTest/r88l_search.sh <node> <LevelKey>
set -u
cd "$(dirname "$0")/../.." || exit 1
node=$1; key=$2
rm -f Tools/PlayTest/Plans/Level_${key}_*
echo "levels=$node" > Tools/PlayTest/probe_arg.txt
before=$(stat -c %Y Tools/PlayTest/plans_summary.txt 2>/dev/null || echo 0)
(bash Tools/PlayTest/stage.sh cmd run_tests --mode EditMode --filter PlanSearchTests --timeout 900 > ../r88l_search_$key.out 2>&1 &)
n=0
until [ "$(stat -c %Y Tools/PlayTest/plans_summary.txt 2>/dev/null || echo 0)" -gt "$before" ] || grep -q "passed\|failed" ../r88l_search_$key.out 2>/dev/null || [ $n -ge 120 ]; do sleep 5; n=$((n + 1)); done
sleep 8
rm -f Tools/PlayTest/probe_arg.txt
if ! grep -q "passed\|failed" ../r88l_search_$key.out 2>/dev/null; then
  bash Tools/PlayTest/stage.sh stop
  powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='unity.exe'\" | Where-Object { \$_.CommandLine -like '*run_tests*PlanSearchTests*' } | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force; 'stopped client ' + \$_.ProcessId }"
  sleep 3
  TD_STAGE_GRAPHICS=1 bash Tools/PlayTest/stage.sh start > /dev/null
  n=0; until bash Tools/PlayTest/stage.sh cmd editor_status 2>/dev/null | grep -q '"status":"ready"' || [ $n -ge 60 ]; do sleep 5; n=$((n + 1)); done
fi
grep "Level_$key" Tools/PlayTest/plans_summary.txt | cut -c1-200
ls Tools/PlayTest/Plans | grep -c "Level_${key}_.*json"

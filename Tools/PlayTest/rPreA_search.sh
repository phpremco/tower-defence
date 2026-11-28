#!/usr/bin/env bash
# Round S5 Pre-A: the plan search of chosen difficulties of several campaign nodes in one run on the stage's editor
# (r88l_search.sh searches every difficulty of one node and drops all its plans). Only the plans of the searched cells
# are removed first; the others stay. The search hangs the editor after it has written its plans (round 88k), so this
# waits for plans_summary.txt, stops the stage's editor and the run_tests client, and starts the editor again.
#   bash Tools/PlayTest/rPreA_search.sh "<nodes, e.g. 0,1,2>" "<difficulties, e.g. 2,3>"
set -u
cd "$(dirname "$0")/../.." || exit 1
grep -q '^  productName: Tower defense stage' ProjectSettings/ProjectSettings.asset || { echo "not the stage" >&2; exit 1; }
nodes=$1; diffs=$2
# S5 round C: the key of a node is two digits (node 9 is Level_C1_10).
for n in ${nodes//,/ }; do key=$(printf 'C1_%02d' $((n + 1))); for d in ${diffs//,/ }; do rm -f Tools/PlayTest/Plans/Level_${key}_${d}_strategy*.json Tools/PlayTest/Plans/Level_${key}_${d}.txt; done; done
printf 'levels=%s\ndifficulties=%s\n' "$nodes" "$diffs" > Tools/PlayTest/probe_arg.txt
before=$(stat -c %Y Tools/PlayTest/plans_summary.txt 2>/dev/null || echo 0)
out=../rPreA_search.out
rm -f "$out"
(bash Tools/PlayTest/stage.sh cmd run_tests --mode EditMode --filter PlanSearchTests.Search_WritesPlansForEveryCell --timeout 3600 > "$out" 2>&1 &)
n=0
until [ "$(stat -c %Y Tools/PlayTest/plans_summary.txt 2>/dev/null || echo 0)" -gt "$before" ] || grep -q "passed\|failed" "$out" 2>/dev/null || [ $n -ge 480 ]; do sleep 5; n=$((n + 1)); done
sleep 8
rm -f Tools/PlayTest/probe_arg.txt
if ! grep -q "passed\|failed" "$out" 2>/dev/null; then
  bash Tools/PlayTest/stage.sh stop
  powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='unity.exe'\" | Where-Object { \$_.CommandLine -like '*run_tests*PlanSearchTests*' } | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force; 'stopped client ' + \$_.ProcessId }"
  sleep 3
  bash Tools/PlayTest/stage.sh start > /dev/null
  n=0; until bash Tools/PlayTest/stage.sh cmd editor_status 2>/dev/null | grep -q '"status":"ready"' || [ $n -ge 60 ]; do sleep 5; n=$((n + 1)); done
fi
cat Tools/PlayTest/plans_summary.txt | cut -c1-200
ls Tools/PlayTest/Plans | grep -c "strategy.*json"

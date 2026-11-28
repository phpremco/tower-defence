#!/usr/bin/env bash
# Round 88l: one level's ground baked again after a painter or theme change, then stills (stage, graphics). A changed
# VisualTheme default only reaches the loaded theme after an editor restart, so this restarts the stage's editor first.
#   bash Tools/PlayTest/r88l_look.sh C1_03 2 [stills script]     # level key, campaign node
set -u
cd "$(dirname "$0")/../.." || exit 1
key=${1:-C1_03}; node=${2:-2}; stills=${3:-r88i_stills.sh}
bash Tools/PlayTest/stage.sh stop; sleep 3
TD_STAGE_GRAPHICS=1 bash Tools/PlayTest/stage.sh start
n=0; until bash Tools/PlayTest/stage.sh cmd editor_status 2>/dev/null | grep -q '"status":"ready"' || [ $n -ge 60 ]; do sleep 5; n=$((n + 1)); done
sleep 10
bash Tools/PlayTest/stage.sh compile | tail -3
echo "$key" > Tools/PlayTest/relayout_arg.txt
bash Tools/PlayTest/stage.sh run RebakeTerrain.cs RebakeTerrain.Run 2>&1 | grep -o '"result":"[^"]*' | cut -c1-300
OUT=${OUT:-Logs/r88l} bash "Tools/PlayTest/$stills" "$node" 2 2>&1 | tail -6

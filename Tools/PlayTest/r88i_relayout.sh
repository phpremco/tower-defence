#!/usr/bin/env bash
# Round 88i: Shard Ridge's map again from its spec, in the STAGE only (never the full generator), then the text map.
#   bash Tools/PlayTest/r88i_relayout.sh [key]        # default C1_03; prints the relayout line and the level's map
set -u
cd "$(dirname "$0")/../.." || exit 1
export MSYS_NO_PATHCONV=1
grep -q '^  productName: Tower defense stage' ProjectSettings/ProjectSettings.asset || { echo "not the stage: run this from the stage copy" >&2; exit 1; }
key=${1:-C1_03}
bash Tools/PlayTest/stage.sh cmd editor_status | grep -q '"playMode":"stopped"' || { echo "STAGE NOT STOPPED - abort"; exit 1; }
bash Tools/PlayTest/stage.sh compile | tail -4
echo "$key" > Tools/PlayTest/relayout_arg.txt
bash Tools/PlayTest/stage.sh run RelayoutLevel.cs RelayoutLevel.Run 2>&1 | grep -o '"result":"[^"]*\|"message":"[^"]*\|error[^"]*' | cut -c1-1500
bash Tools/PlayTest/stage.sh cmd eval_file --file Tools/PlayTest/dump_map.cs 2>&1 | sed 's/\\r\\n/\n/g; s/\\n/\n/g' | sed -n "/== Level_$key /,/^   0123456789/p"

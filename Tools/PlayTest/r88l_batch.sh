#!/usr/bin/env bash
# Round 88l: one level's bot batch from the stage: every searched strategy of the level (Tools/PlayTest/Plans) and the
# sensible rung, seeds 1 and 2, on two worker clones (Remco may be playing: never more than two, BelowNormal priority).
#   bash Tools/PlayTest/r88l_batch.sh <node> <LevelKey> <name> [multiples] [difficulties] [policies]
#   e.g. bash Tools/PlayTest/r88l_batch.sh 2 C1_03 r88l_a           # x1, all four difficulties, all strategies + sensible
#        bash Tools/PlayTest/r88l_batch.sh 2 C1_03 r88l_b 1 3 "strategy1 sensible"
# Records: Tools/PlayTest/pressure_<name>_records.txt, read with r88k_table.py. PR_KEEPTRACE=1 keeps the traces.
set -u
cd "$(dirname "$0")/../.." || exit 1
node=$1; key=$2; name=$3; multiples=${4:-1}; diffs=${5:-"0 1 2 3"}; policies=${6:-}
units=()
for s in ${R88L_SEEDS:-1 2}; do
  for d in $diffs; do
    if [ -n "$policies" ]; then list=$policies; else
      list="sensible $(ls Tools/PlayTest/Plans/Level_${key}_${d}_strategy*.json 2>/dev/null | sed 's/.*_\(strategy[0-9]*\)\.json/\1/' | tr '\n' ' ')"
    fi
    for p in $list; do units+=("$node:$d:$p:$s"); done
  done
done
rm -f "Tools/PlayTest/pressure_${name}_records.txt"
PR_RECORDS="Tools/PlayTest/pressure_${name}_records.txt" PR_MULTIPLES="$multiples" PR_UNITS="$(IFS=,; echo "${units[*]}")" PR_WORKERS=${R88L_WORKERS:-2} \
  bash Tools/PlayTest/pressure.sh "$node" "0,1,2,3" > "../pressure_${name}_outer.log" 2>&1
sed -n '1,12p' "../pressure_${name}_outer.log" | cut -c1-200
python -I Tools/PlayTest/r88k_table.py "Tools/PlayTest/pressure_${name}_records.txt"

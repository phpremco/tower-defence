#!/usr/bin/env bash
# Round 88s: one bot batch over several levels from the stage (r88l_batch.sh takes one level): every searched strategy of
# each level (Tools/PlayTest/Plans) and the sensible rung, seeds 1-3, dealt over the worker clones in one pressure.sh call.
#   bash Tools/PlayTest/r88s_batch.sh <name> ["C1_01 C1_02 ..."] ["0 1 2 3"] [multiples] [policies]
#   R88S_CELLS="C1_03:2:strategy4 C1_02:1:sensible" bash Tools/PlayTest/r88s_batch.sh <name>   # exactly these cells
# Env: R88S_SEEDS (1 2 3), R88S_WORKERS (2: Remco may be playing; 5 when the open editor is stopped), PR_KEEPTRACE.
# Records: Tools/PlayTest/pressure_<name>_records.txt; the tables per level (r88k_table.py) go to stdout.
set -u
cd "$(dirname "$0")/../.." || exit 1
name=$1; keys=${2:-"C1_01 C1_02 C1_03 C1_04 C1_05 C1_06"}; diffs=${3:-"0 1 2 3"}; multiples=${4:-1}; policies=${5:-}
# S5 round C: two-digit levels too (C1_10 is node 9); 10# keeps a leading zero from reading as octal.
node() { local n=${1#C1_}; echo $(( 10#$n - 1 )); }
units=()
for s in ${R88S_SEEDS:-1 2 3}; do
  if [ -n "${R88S_CELLS:-}" ]; then
    for c in $R88S_CELLS; do IFS=: read -r key d p <<< "$c"; units+=("$(node $key):$d:$p:$s"); done
  else
    for key in $keys; do for d in $diffs; do
      if [ -n "$policies" ]; then list=$policies; else
        list="sensible $(ls Tools/PlayTest/Plans/Level_${key}_${d}_strategy*.json 2>/dev/null | sed 's/.*_\(strategy[0-9]*\)\.json/\1/' | tr '\n' ' ')"
      fi
      for p in $list; do units+=("$(node $key):$d:$p:$s"); done
    done; done
  fi
done
echo "${#units[@]} units"
rm -f "Tools/PlayTest/pressure_${name}_records.txt"
PR_RECORDS="Tools/PlayTest/pressure_${name}_records.txt" PR_MULTIPLES="$multiples" PR_UNITS="$(IFS=,; echo "${units[*]}")" PR_WORKERS=${R88S_WORKERS:-2} \
  bash Tools/PlayTest/pressure.sh 0 "0,1,2,3" > "../pressure_${name}_outer.log" 2>&1
for key in C1_01 C1_02 C1_03 C1_04 C1_05 C1_06 C1_07 C1_08 C1_09 C1_10; do
  grep "^prun|Level_${key}|" "Tools/PlayTest/pressure_${name}_records.txt" > "../r88s_tmp_${name}_${key}.txt" 2>/dev/null
  if [ -s "../r88s_tmp_${name}_${key}.txt" ]; then echo "== $key"; python -I Tools/PlayTest/r88k_table.py "../r88s_tmp_${name}_${key}.txt"; fi
  rm -f "../r88s_tmp_${name}_${key}.txt"
done

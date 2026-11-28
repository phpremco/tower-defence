#!/usr/bin/env bash
# Round 88s: a plan of an earlier search kept as a candidate beside the new search's plans (a new search numbers its own
# plans from 1 and drops the old ones, so a cell's proven winner would be lost): copies <from>/<Level>_<d>_strategy<N>.json
# to Tools/PlayTest/Plans as strategy<N+10>, with the plan's own name moved the same way.
#   bash Tools/PlayTest/r88s_keep_plan.sh <folder of old plans> Level_C1_03_2_strategy4 [more ...]
set -u
cd "$(dirname "$0")/../.." || exit 1
from=$1; shift
for name in "$@"; do
  n=${name##*strategy}; base=${name%strategy*}
  sed "s/\"Name\": \"$name\"/\"Name\": \"${base}strategy$((n + 10))\"/" "$from/$name.json" > "Tools/PlayTest/Plans/${base}strategy$((n + 10)).json"
  echo "kept $name as ${base}strategy$((n + 10))"
done

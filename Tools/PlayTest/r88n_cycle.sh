#!/usr/bin/env bash
# Round 88n: the three maps of fronts measured after a wave or route change, from the stage: optionally the plan search
# of each (r88l_search.sh: the bots' strategies follow the waves and the flight routes), then each level's bot batch on
# two clones (r88l_batch.sh), every strategy and the sensible rung on seeds 1-3 at x1.
#   bash Tools/PlayTest/r88n_cycle.sh <name> [search|nosearch] ["C1_03 C1_04 C1_06"] ["0 1 2 3"]
# Records: Tools/PlayTest/pressure_<name>_<sr|fl|cv>_records.txt; the tables are appended to ../<name>.out.
set -u
cd "$(dirname "$0")/../.." || exit 1
name=$1; search=${2:-search}; keys=${3:-"C1_03 C1_04 C1_06"}; diffs=${4:-"0 1 2 3"}
node() { case $1 in C1_03) echo 2;; C1_04) echo 3;; C1_06) echo 5;; esac; }
short() { case $1 in C1_03) echo sr;; C1_04) echo fl;; C1_06) echo cv;; esac; }
: > "../$name.out"
if [ "$search" = search ]; then
  for key in $keys; do bash Tools/PlayTest/r88l_search.sh "$(node $key)" "$key" >> "../$name.out" 2>&1; done
fi
for key in $keys; do
  echo "== $key" >> "../$name.out"
  R88L_SEEDS="${R88N_SEEDS:-1 2 3}" bash Tools/PlayTest/r88l_batch.sh "$(node $key)" "$key" "${name}_$(short $key)" 1 "$diffs" 2>&1 | grep -v "^Pressure\|^covered\|^Tools\|^STOP\|^  " >> "../$name.out"
done
echo "== done" >> "../$name.out"

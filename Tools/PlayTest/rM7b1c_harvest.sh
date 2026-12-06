# S5 round M7b-1c: coins harvest drones bring in over a whole level (rM7b1c_harvest.cs). Nodes count from 0 (19 = level 20).
#   [DIFF=1] bash Tools/PlayTest/rM7b1c_harvest.sh "19 9" "1 2"
export OUT=${OUT:-Logs/rM7b1c}
NODES=$1; COUNTS=$2; set --
. "$(dirname "$0")/rM4e_stills.sh"
eval "plain_$(declare -f run)"
run() { if [ "$1" = rM1_load.cs ]; then plain_run rM7a_seedload.cs; else plain_run "$1"; fi; }
for n in $NODES; do for k in $COUNTS; do
  enter "$n ${DIFF:-1}" > /dev/null
  run no_waves.cs > /dev/null; step 5
  echo "start $k" > Tools/PlayTest/rM7b1c_harvest_arg.txt; echo "$(run rM7b1c_harvest.cs)"
  for i in $(seq 1 60); do
    echo 1000 > Tools/PlayTest/rM7b1c_harvest_arg.txt; s="$(run rM7b1c_harvest.cs)"
    case "$s" in *'"end'*|*no\ context*) break;; esac
  done
  echo "   $s"
  leave | tail -1
done; done

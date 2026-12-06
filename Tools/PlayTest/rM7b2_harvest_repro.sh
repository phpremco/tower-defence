# S5 round M7b-2 (ruling 25): rM7b1c_harvest.sh's live income run again, with the console read after every chunk and the
# level's state (rM7b2_state.cs), to find the console error of M7b-1c's run and why its clock stopped near 300 s.
#   [NODE=19] [COUNTS="1 2"] [ITER=40] bash Tools/PlayTest/rM7b2_harvest_repro.sh
export OUT=Logs/rM7b2
set --
. "$(dirname "$0")/rM4e_stills.sh"
eval "plain_$(declare -f run)"
run() { if [ "$1" = rM1_load.cs ]; then plain_run rM7a_seedload.cs; else plain_run "$1"; fi; }
for k in ${COUNTS:-1 2}; do
  echo "== ${NODE:-19} with $k drone(s)"
  enter "${NODE:-19} 1" > /dev/null
  run no_waves.cs > /dev/null; step 5
  echo "state: $(run rM7b2_state.cs)"
  echo "start $k" > Tools/PlayTest/rM7b1c_harvest_arg.txt; echo "$(run rM7b1c_harvest.cs)"
  last=""; same=0
  for i in $(seq 1 ${ITER:-40}); do
    echo 1000 > Tools/PlayTest/rM7b1c_harvest_arg.txt
    raw="$(u eval_file --file Tools/PlayTest/rM7b1c_harvest.cs --result-only)"
    s="$(echo "$raw" | grep -o '"result": "[^"]*\|"message": "[^"]*' | cut -c1-600)"
    st="$(u console_status --result-only | grep -E 'consoleErrors' | tr -d ' \n')"
    echo "$i: $s | $st"
    if ! echo "$st" | grep -q '"consoleErrors":0'; then
      echo "--- raw eval output"; echo "$raw" | head -c 3000
      echo "--- console errors"; u console --level error 2>&1 | head -c 12000
      break
    fi
    case "$s" in *': "end'*|*no\ context*) break;; esac
    if [ "$s" = "$last" ]; then same=$((same + 1)); else same=0; fi
    if [ $((i % 5)) = 0 ] || [ $same = 1 ]; then echo "   state: $(run rM7b2_state.cs)"; fi
    [ $same -ge 3 ] && break
    last="$s"
  done
  echo "state at the end: $(run rM7b2_state.cs)"
  leave
done
echo REPRO_DONE

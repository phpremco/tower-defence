# S5 round M7a: how well creatures stand out of a level: prowlers (the darkest) and others sent down the road with the waves
# off, the same frame with and without them (rM7a_contrast.py reads the pair). Nodes as arguments.
export OUT=${OUT:-Logs/rM7a/dark}
nodes="$*"; set --
. "$(dirname "$0")/rM4e_stills.sh"
spawn() { echo "$1" > Tools/PlayTest/enemy_arg.txt; run spawn_enemy.cs > /dev/null; }
see() { echo "$1" > Tools/PlayTest/rM7a_see_arg.txt; run rM7a_see.cs | sed 's/.*"result": "//'; }
for n in $nodes; do
  key=$(printf 'l%02d' $((n + 1))); echo "== $key"
  enter "$n 1"; echo "no waves: $(run no_waves.cs | cut -c1-60)"; step 30
  for i in 1 2 3 4 5; do spawn "${SMALL:-Prowler} Gate"; step 14; done
  for e in Skitter Stinger Bulwark Roller; do spawn "$e Gate"; step 20; done
  for i in $(seq 1 ${WALK:-6}); do step 60; done
  run rM4e_uncull.cs > /dev/null
  at="$(see where)"; echo "$at"; set -- $at
  see prowlers > /dev/null; aimshot ${key}_with 1920 1080 $1 $2 4.5
  see none > /dev/null; aimshot ${key}_without 1920 1080 $1 $2 4.5
  see all > /dev/null; aimshot ${key}_play 1920 1080 $1 $2 9
  leave
done

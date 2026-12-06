# S5 round M7a: the back right corner of some levels (nodes as arguments): the far ridge there no longer lies end-on.
export OUT=${OUT:-Logs/rM7a/back}
nodes="$*"; set --
. "$(dirname "$0")/rM4e_stills.sh"
for n in $nodes; do enter "$n 1"; step 10; run rM4e_uncull.cs > /dev/null; step 2; aimshot back_$n 1920 1080 14 12 15; leave; done

# S5 round M7a: level 18's fall: stills some frames apart, close to its foot, and what stands at the points of the
# close still given as "px py" pairs (1920x1080).
#   bash Tools/PlayTest/rM7a_lava.sh [px py ...]
export OUT=${OUT:-Logs/rM7a/lava}
pixels="$*"; set --
. "$(dirname "$0")/rM4e_stills.sh"
enter "17 1"; echo "no waves: $(run no_waves.cs | cut -c1-80)"; for i in 1 2 3; do step 60; done
run rM4e_uncull.cs > /dev/null; step 2
set -- $(run rM4_marks.cs | tr ';"' '\n\n' | grep landmark | head -1); echo "marks: $*"
x=${AX:-5.5}; z=${AZ:-5}
aimshot lava_t0 1920 1080 $x $z 3.6
for i in 1 2 3; do step 15; aimshot lava_t$i 1920 1080 $x $z 3.6; done
aimshot lava_foot 1920 1080 $x $z 1.9
aimshot lava_play 1920 1080 $x $z 9
set -- $pixels
while [ $# -ge 2 ]; do echo "$x $z 1.9 $1 $2 1920 1080" > Tools/PlayTest/rM7a_under_arg.txt; echo "at $1 $2: $(run rM7a_under.cs)"; shift 2; done
IFS=";"; for h in ${HIDE:-}; do IFS=" "; echo "$h" > Tools/PlayTest/rM7a_hide_arg.txt; echo "$(run rM7a_hide.cs)"; step 1; aimshot "hide_$(echo $h | tr -dc A-Za-z)" 960 540 $x $z 1.9; IFS=";"; done; IFS=" "
leave

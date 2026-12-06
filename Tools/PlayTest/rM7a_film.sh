# S5 round M7a: the Acid Sprayer's film on a small crowd, a big creature and a boss (waves off, no guns): stills at play
# zoom and close. Works on older code too (rM7a_coat2.cs reads no new class).
export OUT=${OUT:-Logs/rM7a/film}
set --
. "$(dirname "$0")/rM4e_stills.sh"
spawn() { echo "$1" > Tools/PlayTest/enemy_arg.txt; run spawn_enemy.cs; }
enter "${NODE:-19} 1"; echo "no waves: $(run no_waves.cs | cut -c1-80)"; step 30
spawn "${BOSS:-HiveQueen} Gate"; step 110
spawn "${BIG:-Bulwark} Gate"; step 90
for i in 1 2 3 4 5 6 7 8 9 10 11 12 13 14; do spawn "${SMALL:-Grunt} Gate" | cut -c1-60; step 9; done
step 90
run rM4e_uncull.cs > /dev/null
seen="$(run rM7a_coat2.cs | sed 's/.*"result": "//')"; echo "$seen"
for t in 12 24 40 60; do
  step 55; run rM4e_uncull.cs > /dev/null
  seen="$(run rM7a_coat2.cs | sed 's/.*"result": "//')"; echo "$t: $seen"
  echo "$seen" | tr ';' '\n' | while read -r name x z; do case "$name" in boss|big|small) aimshot film_${name}_$t 1280 720 $x $z 3.2;; mid) aimshot film_play_$t 1920 1080 $x $z ${PLAYZOOM:-9};; esac; done
done
[ -f Tools/PlayTest/rM7a_alloc.cs ] && echo "alloc: $(run rM7a_alloc.cs)"
leave

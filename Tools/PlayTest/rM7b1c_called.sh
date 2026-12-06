# S5 round M7b-1c: where the creatures a boss calls walk, on a level or in the arena (waves off, session and stream seeded).
#   [NODE=19|5|arena] [BOSS=Gravemaw] [DRIVE=1] [RAGE=1] [GUNS=<guns file>] [NAME=x] bash Tools/PlayTest/rM7b1c_called.sh <chunks of 250 frames>
# RAGE: as DRIVE, and the Gravemaw is enraged from the start, which no real fight can bring about (its crack creatures).
export OUT=${OUT:-Logs/rM7b1c}
N=$1; set --
. "$(dirname "$0")/rM4e_stills.sh"
mkdir -p Logs/rM7b1c
eval "plain_$(declare -f run)"
run() {
  if [ "$1" = rM1_load.cs ]; then
    if [ "${NODE:-19}" = arena ]; then echo "${BOSS:-Gravemaw}" > Tools/PlayTest/rM7b1c_arena_arg.txt; plain_run rM7b1c_arena.cs; else plain_run rM7a_seedload.cs; fi
  else plain_run "$1"; fi
}
enter "${NODE:-19} ${DIFF:-1}"
echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
[ -n "${GUNS:-}" ] && { cp "$GUNS" Tools/PlayTest/rM7b1_guns_arg.txt; echo "guns: $(run rM7b1_guns.cs | cut -c1-400)"; step 60; }
echo seed > Tools/PlayTest/rM7b1c_called_arg.txt; echo "$(run rM7b1c_called.cs)"
echo "${BOSS:-Gravemaw}" > Tools/PlayTest/enemy_arg.txt; echo "spawn: $(run spawn_enemy.cs)"
d=; [ "${DRIVE:-0}" = 1 ] && d=drive; [ "${RAGE:-0}" = 1 ] && d=rage
for i in $(seq 1 $N); do
  echo "250 $d" > Tools/PlayTest/rM7b1c_called_arg.txt; s="$(run rM7b1c_called.cs | sed 's/.*"result": "//')"; echo "$i: $s"
  case "$s" in no*) break;; esac
done
cp Logs/rM7b1c_called.txt "Logs/rM7b1c/called_${NAME:-run}.txt"
leave

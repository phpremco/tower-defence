# S5 round M7b-3: the arena without guns, DRIVE=ongate as rM7b3_boss.sh, with the spawn frame's deltaTime printed.
# LATE=1: the frame before the spawn runs with time scale 0, so the boss spawns on a frame with deltaTime 0.
export OUT=Logs/rM7b3; N=$1; set --
. "$(dirname "$0")/rM4e_stills.sh"
eval "plain_$(declare -f run)"
run() { if [ "$1" = rM1_load.cs ]; then plain_run rM7b1_arena.cs; else plain_run "$1"; fi; }
dt() { echo "$*" > Tools/PlayTest/rM7b3_dt_arg.txt; echo "  dt $1: $(run rM7b3_dt.cs)"; }
enter "arena 1"
echo "no waves: $(run no_waves.cs | cut -c1-60)"; dt after_no_waves; step 30; dt after_step; sleep 3; dt after_sleep
echo seed > Tools/PlayTest/rM7b1_arg.txt; run rM7b3_log.cs > /dev/null
dt after_seed
[ "${LATE:-0}" = 1 ] && { dt scale 0; step 1; dt late; }
echo "Gravemaw" > Tools/PlayTest/enemy_arg.txt; echo "spawn: $(run spawn_enemy.cs)"
dt at_spawn
[ "${LATE:-0}" = 1 ] && dt scale 1
step 1
for i in $(seq 1 $N); do echo "150 - - ongate" > Tools/PlayTest/rM7b1_arg.txt; s="$(run rM7b3_log.cs | sed 's/.*"result": "//')"; case "$s" in gone*|*dead*|no*) break;; esac; done
cp Logs/rM7b1_boss.txt "Logs/rM7b3/log_${NAME:-odd}.txt"
leave

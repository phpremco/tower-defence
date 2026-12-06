# S5 round M7b-3: a burrow that comes due on gate 1 of level 20 (rM7b3_force.cs), no guns but the base's, logged on every frame (rM7b3_log.cs).
#   [OFFERED=1] [WALL=1] [FALL=<frames on the gate>] [FALLROAR=1] [STRIKE=<frames under the ground>] [NAME=x] bash Tools/PlayTest/rM7b3_gate.sh <chunks of 150 frames after>
# OFFERED=1: the last burrow may pass the gates. WALL=1: guns on every free cell. FALL: the gate falls after that many frames on it.
export OUT=${OUT:-Logs/rM7b3}
N=$1; set --
. "$(dirname "$0")/rM4e_stills.sh"
mkdir -p Logs/rM7b3
eval "plain_$(declare -f run)"
run() { if [ "$1" = rM1_load.cs ]; then plain_run rM7a_seedload.cs; else plain_run "$1"; fi; }
log() { echo "$1 ${2:--} - nodrive" > Tools/PlayTest/rM7b1_arg.txt; run rM7b3_log.cs | sed 's/.*"result": "//'; }
force() { echo "$*" > Tools/PlayTest/rM7b1_force_arg.txt; echo "  $1: $(run rM7b3_force.cs | sed 's/.*"result": "//')"; }
until_state() { local n=0 s=; while [ $n -lt ${2:-20} ]; do s="$(log 150 $1)"; case "$s" in *"reached $1"*) break;; gone*|*dead*) break;; esac; n=$((n + 1)); done; echo "  -> $1: $s"; }
enter "19 1"
echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
if [ "${WALL:-0}" = 1 ]; then cp Tools/PlayTest/rM6c_wall_arg.txt Logs/rM7b3/wall_keep.txt; cp Tools/PlayTest/rM7b1_wall_arg.txt Tools/PlayTest/rM6c_wall_arg.txt; echo "guns: $(run rM6c_wall.cs | cut -c1-200)"; cp Logs/rM7b3/wall_keep.txt Tools/PlayTest/rM6c_wall_arg.txt; step 30; fi
echo seed > Tools/PlayTest/rM7b1_arg.txt; run rM7b3_log.cs > /dev/null
echo "Gravemaw" > Tools/PlayTest/enemy_arg.txt; echo "spawn: $(run spawn_enemy.cs)"; step 1
[ "${WALL:-0}" = 1 ] && { echo 400000 > Tools/PlayTest/rM7b2_bar_arg.txt; echo "bar: $(run rM7b2_bar.cs)"; }
until_state OnGate
log 20 > /dev/null
force due ${OFFERED:-0}
[ -n "${FALL:-}" ] && { log $FALL > /dev/null; force fall; }
if [ -n "${STRIKE:-}" ]; then until_state Burrowed; log $STRIKE > /dev/null; force strike; fi
for i in $(seq 1 $N); do s="$(log 150)"; echo "$i: $s"; case "$s" in gone*|*dead*|no*) break;; esac; done
force burrows
cp Logs/rM7b1_boss.txt "Logs/rM7b3/log_${NAME:-gate}.txt"
leave

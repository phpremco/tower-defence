# S5 round M7b-1: the Gravemaw sent to each of level 20's four spots in turn (rM7b1_force.cs), logged on every frame.
#   [WALL=1] [FALL=1] [STRIKE=<frames under the ground>] [PICS=1] [NAME=x] [SPOTS="0 1 2 3"] bash Tools/PlayTest/rM7b1_four.sh
# WALL=1: guns on every free cell of rM7b1_wall_arg.txt. FALL=1: the first gate destroyed. PICS=1: every frame it is up
# is drawn with the game's own camera. STRIKE: a blast on it that many frames into each trip.
export OUT=${OUT:-Logs/rM7b1}
set --
. "$(dirname "$0")/rM4e_stills.sh"
mkdir -p Logs/rM7b1
rm -f Logs/rM7b1_thrown.txt
eval "plain_$(declare -f run)"
run() {
  if [ "$1" = rM1_load.cs ]; then
    [ "${PICS:-0}" = 1 ] && { echo off > Tools/PlayTest/rM3_animate_arg.txt; plain_run rM3_animate.cs > /dev/null; }
    plain_run rM7a_seedload.cs
  else plain_run "$1"; fi
}
log() { echo "$1 ${2:--} ${3:-} nodrive" > Tools/PlayTest/rM7b1_arg.txt; run rM7b1_log.cs | sed 's/.*"result": "//'; }
force() { echo "$1" > Tools/PlayTest/rM7b1_force_arg.txt; echo "  $1: $(run rM7b1_force.cs | sed 's/.*"result": "//')"; }
until_state() { local n=0 s=; while [ $n -lt ${2:-12} ]; do s="$(log 150 $1)"; case "$s" in *"reached $1"*) break;; gone*|*dead*) break;; esac; n=$((n + 1)); done; echo "  -> $1: $s"; }
enter "19 1"
echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
if [ "${WALL:-0}" = 1 ]; then cp Tools/PlayTest/rM6c_wall_arg.txt Logs/rM7b1/wall_keep.txt; cp Tools/PlayTest/rM7b1_wall_arg.txt Tools/PlayTest/rM6c_wall_arg.txt; echo "guns: $(run rM6c_wall.cs | cut -c1-200)"; cp Logs/rM7b1/wall_keep.txt Tools/PlayTest/rM6c_wall_arg.txt; step 30; fi
[ "${FALL:-0}" = 1 ] && { force fall; step 10; }
echo seed > Tools/PlayTest/rM7b1_arg.txt; run rM7b1_log.cs > /dev/null
echo "Gravemaw" > Tools/PlayTest/enemy_arg.txt; echo "spawn: $(run spawn_enemy.cs)"; step 1
until_state Road 10
p=-; [ "${PICS:-0}" = 1 ] && p=pics
for spot in ${SPOTS:-0 1 2 3}; do
  force heal; force $spot
  if [ -n "${STRIKE:-}" ]; then until_state Burrowed; log $STRIKE > /dev/null; force strike; fi
  if [ "$p" = pics ]; then until_state Surfacing; for i in 1 2 3 4 5; do echo "   $(log 24 - pics)"; done; else until_state Exposed; fi
  if [ "$p" = pics ]; then for i in 1 2 3 4 5 6; do echo "   $(log 25 - pics)"; done; else echo "   exposed, window over: $(log 124)"; fi
  until_state Road 8
done
cp Logs/rM7b1_boss.txt "Logs/rM7b1/log_${NAME:-four}.txt"
cat Logs/rM7b1_thrown.txt 2>/dev/null
leave

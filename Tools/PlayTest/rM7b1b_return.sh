# S5 round M7b-1b: the Gravemaw's return to the road, logged on every frame from its spawn until a little after it walks.
# OTHERS=1 lists the other creatures (rM7b1b_others.cs) as it surfaces and at the end. WHY, CELLS: rM7b1b_why.cs, _cells.cs.
#   [GUNS=<guns file>] [WALL=1] [FALL=1] [PICS=1] [WHY=1] [CELLS=1] [OTHERS=1] [STRIKE=<frames>] [NAME=x] [NODE=19] bash Tools/PlayTest/rM7b1b_return.sh
# GUNS: rM7b1_guns.cs with that file. WALL: guns on every free cell of rM7b1_wall_arg.txt. FALL: the first gate destroyed. PICS: the rise, window and first steps drawn
# with the game's camera. STRIKE: a blast on it that many frames into the trip back.
export OUT=${OUT:-Logs/rM7b1}
set --
. "$(dirname "$0")/rM4e_stills.sh"
mkdir -p Logs/rM7b1; rm -f Logs/rM7b1_thrown.txt
[ "${PICS:-0}" = 1 ] && rm -rf Logs/rM7b1/live
eval "plain_$(declare -f run)"
run() {
  if [ "$1" = rM1_load.cs ]; then
    [ "${PICS:-0}" = 1 ] && { echo off > Tools/PlayTest/rM3_animate_arg.txt; plain_run rM3_animate.cs > /dev/null; }
    plain_run rM7a_seedload.cs
  else plain_run "$1"; fi
}
log() { echo "$1 ${2:--} ${3:--} nodrive" > Tools/PlayTest/rM7b1_arg.txt; run rM7b1_log.cs | sed 's/.*"result": "//'; }
force() { echo "$1" > Tools/PlayTest/rM7b1_force_arg.txt; echo "  $1: $(run rM7b1_force.cs | sed 's/.*"result": "//')"; }
until_state() { local n=0 s=; while [ $n -lt ${2:-12} ]; do s="$(log 150 $1)"; case "$s" in *"reached $1"*) break;; gone*|*dead*) break;; esac; n=$((n + 1)); done; echo "  -> $1: $s"; }
enter "${NODE:-19} 1"
echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
[ -n "${GUNS:-}" ] && { cp "$GUNS" Tools/PlayTest/rM7b1_guns_arg.txt; echo "guns: $(run rM7b1_guns.cs | cut -c1-600)"; step 60; }
[ "${WALL:-0}" = 1 ] && { cp Tools/PlayTest/rM6c_wall_arg.txt Logs/rM7b1/wall_keep.txt; cp Tools/PlayTest/rM7b1_wall_arg.txt Tools/PlayTest/rM6c_wall_arg.txt; echo "guns: $(run rM6c_wall.cs | cut -c1-200)"; cp Logs/rM7b1/wall_keep.txt Tools/PlayTest/rM6c_wall_arg.txt; step 30; }
[ "${FALL:-0}" = 1 ] && { force fall; step 10; }
[ "${WHY:-0}" = 1 ] && echo "why: $(run rM7b1b_why.cs)"
[ "${CELLS:-0}" = 1 ] && echo "cells: $(run rM7b1b_cells.cs)"
echo seed > Tools/PlayTest/rM7b1_arg.txt; run rM7b1_log.cs > /dev/null
echo "Gravemaw" > Tools/PlayTest/enemy_arg.txt; echo "spawn: $(run spawn_enemy.cs)"; step 1
until_state Burrow
until_state Arriving
[ -n "${STRIKE:-}" ] && { log $STRIKE > /dev/null; force strike; }
until_state Surfacing
[ "${OTHERS:-0}" = 1 ] && echo "others: $(run rM7b1b_others.cs)"
if [ "${PICS:-0}" = 1 ]; then for i in $(seq 1 12); do echo "   $(log 24 - pics)"; done; else echo "   $(log 144)"; echo "   $(log 144)"; fi
until_state Road 4
echo "   $(log 60)"
[ "${OTHERS:-0}" = 1 ] && echo "others: $(run rM7b1b_others.cs)"
cp Logs/rM7b1_boss.txt "Logs/rM7b1/log_${NAME:-return}.txt"
cat Logs/rM7b1_thrown.txt 2>/dev/null
UNITY_PROJECT_PATH="$here" unity command console --result-only 2>&1 | grep -o '\[Boss\][^"]*' | tail -3
leave

# S5 round M7b-3: rM7b1_boss.sh with rM7b3_log.cs and DRIVE=drive|nodrive|ongate (ongate: a threshold comes due on each gate).
# S5 round M7b-1: the Gravemaw on a level (waves off), logged on every frame (rM7b3_log.cs), with the same session seed.
#   [NODE=19] [PICS=1] [NODRIVE=1] [GATES=down] [HP=<bar>] [NAME=x] bash Tools/PlayTest/rM7b1_boss.sh <guns> <chunks of 150 frames>
# PICS=1: every frame while it is up is drawn with the game's own camera, with the creatures' normal culling.
# GUNSCRIPT=<file.cs> builds the guns with that file instead of <guns> of rM4e_towers.cs.
export OUT=${OUT:-Logs/rM7b1}
G=$1; N=$2; set --
. "$(dirname "$0")/rM4e_stills.sh"
mkdir -p Logs/rM7b1
eval "plain_$(declare -f run)"
run() {
  if [ "$1" = rM1_load.cs ]; then
    [ "${PICS:-0}" = 1 ] && { echo off > Tools/PlayTest/rM3_animate_arg.txt; plain_run rM3_animate.cs > /dev/null; }
    if [ "${NODE:-19}" = arena ]; then plain_run rM7b1_arena.cs; else plain_run rM7a_seedload.cs; fi
  else plain_run "$1"; fi
}
log() { echo "$1 ${2:--} ${3:-} ${4:-}" > Tools/PlayTest/rM7b1_arg.txt; run rM7b3_log.cs | sed 's/.*"result": "//'; }
enter "${NODE:-19} ${DIFF:-1}"
echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
if [ -n "${GUNSCRIPT:-}" ]; then echo "guns: $(run $GUNSCRIPT | cut -c1-600)"; step 60
elif [ "$G" -gt 0 ]; then echo ${GATE:-2} > Tools/PlayTest/rM4e_gate_arg.txt; echo "$G" > Tools/PlayTest/rM4e_towers_arg.txt; echo "guns: $(run rM4e_towers.cs | cut -c1-400)"; step 60; fi
[ -n "${BEFORE:-}" ] && { echo "$BEFORE: $(run $BEFORE | cut -c1-1500)"; step 5; }
log seed
echo "Gravemaw" > Tools/PlayTest/enemy_arg.txt; echo "spawn: $(run spawn_enemy.cs)"
step 1
p=-; [ "${PICS:-0}" = 1 ] && p=pics
d=${DRIVE:-drive}
for i in $(seq 1 $N); do
  s="$(log 150 - $p $d)"; echo "$i: $s"
  case "$s" in gone*|*dead*|no*) break;; esac
done
cp Logs/rM7b1_boss.txt "Logs/rM7b1/log_${NAME:-run}.txt"
leave

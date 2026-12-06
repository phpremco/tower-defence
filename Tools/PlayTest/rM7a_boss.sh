# S5 round M7a: the Gravemaw on Drillhead Prime (waves off), logged on every frame (rM7a_bosslog.cs): its dives to the known spots.
#   bash Tools/PlayTest/rM7a_boss.sh <guns> <chunks of 150 frames>       the log only
#   SHOOT=1 bash Tools/PlayTest/rM7a_boss.sh <guns> <chunks>             and stills of every time it comes up
export OUT=${OUT:-Logs/rM7a/boss}
G=$1; N=$2; set --
. "$(dirname "$0")/rM4e_stills.sh"
# The level's own draws (speeds, nests) are seeded too, so two runs can be compared: rM1_load.cs with a session seed.
eval "plain_$(declare -f run)"
run() { if [ "$1" = rM1_load.cs ]; then plain_run rM7a_seedload.cs; else plain_run "$1"; fi; }
log() { echo "$1 ${2:--}" > Tools/PlayTest/rM7a_boss_arg.txt; run rM7a_bosslog.cs | sed 's/.*"result": "//'; }
enter "19 1"
echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
if [ "$G" -gt 0 ]; then echo 2 > Tools/PlayTest/rM4e_gate_arg.txt; echo "$G" > Tools/PlayTest/rM4e_towers_arg.txt; echo "guns: $(run rM4e_towers.cs | cut -c1-300)"; step 60; fi
log seed
echo "Gravemaw" > Tools/PlayTest/enemy_arg.txt; echo "spawn: $(run spawn_enemy.cs)"
step 1
n=0
for i in $(seq 1 $N); do
  if [ "${SHOOT:-0}" != 1 ]; then s="$(log 150)"; echo "$i: $s"; case "$s" in gone*|*dead*|no*) break;; esac; continue; fi
  s="$(log 150 Surfacing)"; echo "$i: $s"
  case "$s" in gone*|*dead*|no*) break;; esac
  case "$s" in *"reached Surfacing"*)
    n=$((n+1)); run rM4e_uncull.cs > /dev/null
    for k in $(seq 1 ${KS:-18}); do
      f=$([ $k -le 6 ] && echo 18 || echo 10); s="$(log $f)"; echo "   $n.$k: $s"
      run rM4e_uncull.cs > /dev/null
      at="$(echo "$s" | cut -d' ' -f3,4)"; aimshot up${n}_$(printf %02d $k) 1280 720 $at 6
    done;;
  esac
done
leave

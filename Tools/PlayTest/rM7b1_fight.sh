# S5 round M7b-1: rM6c_boss.sh's fight (same level, waves off, same spawn) with a session seed, a fixed gun set
# (rM7b1_guns.cs) and the real Medium bar of wave 60 (rM7b1_bar.cs), logged on every frame (rM7b1_log.cs, nothing driven).
#   [NAME=x] bash Tools/PlayTest/rM7b1_fight.sh <chunks of 150 frames>
export OUT=${OUT:-Logs/rM7b1}
N=$1; set --
. "$(dirname "$0")/rM4e_stills.sh"
mkdir -p Logs/rM7b1
eval "plain_$(declare -f run)"
run() { if [ "$1" = rM1_load.cs ]; then plain_run rM7a_seedload.cs; else plain_run "$1"; fi; }
enter "19 1"
echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
echo "guns: $(run rM7b1_guns.cs | cut -c1-600)"; step 60
echo seed > Tools/PlayTest/rM7b1_arg.txt; run rM7b1_log.cs > /dev/null
echo "Gravemaw" > Tools/PlayTest/enemy_arg.txt; echo "spawn: $(run spawn_enemy.cs)"
echo "bar: $(run rM7b1_bar.cs)"
step 1
for i in $(seq 1 $N); do
  echo "150 - - nodrive" > Tools/PlayTest/rM7b1_arg.txt; s="$(run rM7b1_log.cs | sed 's/.*"result": "//')"; echo "$i: $s"
  case "$s" in gone*|*dead*|no*) break;; esac
done
cp Logs/rM7b1_boss.txt "Logs/rM7b1/log_${NAME:-fight}.txt"
leave

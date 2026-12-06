# S5 round M7b-3: rM7b2_fight.sh unchanged but for the logger (rM7b3_log.cs: more read-only fields) and the log folder.
# S5 round M7b-2: rM7b1_fight.sh with Remco's guns (rM7b2_guns.cs), a bar from the command line (rM7b2_bar.cs) and the
# player's permanent upgrades set in memory (rM7b2_seedload.cs; logged and proved by rM7b2_upgrades.cs).
#   SET=LOW|HIGH BAR=<bar> [PLAYER=KEEP|BOT|"SET Id=n ... perk:Id"] [NAME=x] [NOFIGHT=1] bash Tools/PlayTest/rM7b3_fight.sh <chunks of 150 frames>
# PLAYER defaults by ruling 19: HIGH plays Remco's real upgrades of 2026-11-29, LOW the bot games' player of the level.
# Waves off, session seed 7 and UnityEngine.Random seed 7 (as M7b-1's fights), nothing driven. One graphics editor at a time
# (TD_STAGE_GRAPHICS=1 stage.sh start). NOFIGHT=1 only builds the guns and prints the upgrade line.
export OUT=${OUT:-Logs/rM7b3}
N=$1; set --
. "$(dirname "$0")/rM4e_stills.sh"
mkdir -p Logs/rM7b3
REMCO="SET PulseRifle_Damage=4 PulseRifle_Range=4 PulseRifle_FireRate=4 Cannon_Damage=3 Cannon_Range=1 BlockadeHealth=2 Base_Weapon=1 perk:Perk_QuickReload"
if [ -z "${PLAYER:-}" ]; then if [ "${SET:?SET=LOW or HIGH}" = HIGH ]; then PLAYER="$REMCO"; else PLAYER=BOT; fi; fi
cp "Tools/PlayTest/rM7b2_guns_${SET}.txt" Tools/PlayTest/rM7b2_guns_arg.txt
echo "${BAR:?BAR=<bar>}" > Tools/PlayTest/rM7b2_bar_arg.txt
echo "$PLAYER" > Tools/PlayTest/rM7b2_player_arg.txt
eval "plain_$(declare -f run)"
run() { if [ "$1" = rM1_load.cs ]; then plain_run rM7b2_seedload.cs; else plain_run "$1"; fi; }
enter "19 ${DIFF:-1}"
echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
echo "guns: $(run rM7b2_guns.cs | cut -c1-1200)"; step 60
echo "player: $(run rM7b2_upgrades.cs | cut -c1-2400)"
if [ "${NOFIGHT:-0}" != 1 ]; then
  echo seed > Tools/PlayTest/rM7b1_arg.txt; run rM7b3_log.cs > /dev/null
  echo "Gravemaw" > Tools/PlayTest/enemy_arg.txt; echo "spawn: $(run spawn_enemy.cs)"
  echo "bar: $(run rM7b2_bar.cs)"
  step 1
  for i in $(seq 1 $N); do
    echo "150 - - nodrive" > Tools/PlayTest/rM7b1_arg.txt; s="$(run rM7b3_log.cs | sed 's/.*"result": "//')"; echo "$i: $s"
    case "$s" in gone*|*dead*|no*) break;; esac
  done
  cp Logs/rM7b1_boss.txt "Logs/rM7b3/log_${NAME:-${SET}_${BAR}}.txt"
  echo "end: $(run rM7b2_state.cs | cut -c1-600)"
fi
leave

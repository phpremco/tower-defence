# S5 round M5c: the stills rM4e_stills.sh does not take. From the stage (TD_STAGE_GRAPHICS=1):
#   bash Tools/PlayTest/rM5c_stills.sh crust   Ember Shelf's crust road on Hard: sealed (wave 1), hot (the wave before the break), broken
#   bash Tools/PlayTest/rM5c_stills.sh mine    Lichen Terraces: a harvest drone at work on an ore node
# OUT as rM4e_stills.sh (default here Logs/rM5c).
export OUT=${OUT:-Logs/rM5c}
what=${1:-crust}
set --
. "$(dirname "$0")/rM4e_stills.sh"
wave() { run wave_probe.cs | sed 's/.*"result": "//' | cut -c1-90; }
skipto() { for i in $(seq 1 $1); do run skip_wave.cs >/dev/null; step 20; done; }
crustshots() {
  echo "  $1: $(wave)"
  echo "  $(run rM4e_uncull.cs | cut -c1-80)"; step 2
  aimshot c117_crust_$1 1920 1080 0 0 13.5
  aimshot c117_crust_$1_close 1920 1080 ${CRUSTX:-2} ${CRUSTZ:--7} 7
}
if [ "$what" = crust ]; then
  enter "16 2"
  echo 12 > Tools/PlayTest/rM4e_towers_arg.txt; echo 0 > Tools/PlayTest/rM4e_gate_arg.txt; echo "  guns: $(run rM4e_towers.cs | cut -c1-200)"
  # The level starts on wave 1: the first still is the crust at its quietest.
  skipto ${SEALSKIPS:-0}; for i in 1 2 3 4; do step 60; done
  crustshots sealed
  skipto ${HOTSKIPS:-11}; for i in 1 2 3 4; do step 60; done
  crustshots hot
  skipto 1; for i in 1 2 3 4 5 6; do step 60; done
  crustshots broken
  leave
fi
if [ "$what" = mine ]; then
  enter "14 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"
  echo "  drones: $(run rM5c_harvester.cs | cut -c1-200)"
  for i in $(seq 1 60); do
    step 30
    seen="$(run rM5c_drone.cs | sed 's/.*"result": "//')"
    set -- $seen
    # At the node (under a cell from its work point) and not yet loaded: it is digging.
    [ "${3:-none}" != none ] && [ "${4:-}" = False ] && awk "BEGIN{exit !(${3} < 0.6)}" && break
  done
  step 20
  echo "  harvester: $seen after $i steps"
  echo "  $(run rM4e_uncull.cs | cut -c1-80)"; step 2
  aimshot c115_mine 1920 1080 $1 $2 3.2
  aimshot c115_mine_wide 1920 1080 $1 $2 6
  leave
fi

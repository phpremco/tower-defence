# S5 round M6b: the cameo of Drillhead Prime, timed by probing its body (rM6b_cameo.cs) instead of by a fixed wait.
# From the stage (TD_STAGE_GRAPHICS=1): bash Tools/PlayTest/rM6b_cameo.sh
export OUT=${OUT:-Logs/rM6b}
set --
. "$(dirname "$0")/rM4e_stills.sh"
wave() { run wave_probe.cs | sed 's/.*"result": "//' | cut -c1-90; }
skipto() { for i in $(seq 1 $1); do run skip_wave.cs >/dev/null; step 20; done; }
spots() { echo "$1" > Tools/PlayTest/rM6_arg.txt; run rM6_spots.cs | sed 's/.*"result": "//'; }
uncull() { echo "  $(run rM4e_uncull.cs | cut -c1-80)"; step 2; }
enter "19 1"
echo 10 > Tools/PlayTest/rM4e_towers_arg.txt; echo 0 > Tools/PlayTest/rM4e_gate_arg.txt; echo "  guns: $(run rM4e_towers.cs | cut -c1-200)"
skipto 28; echo "  cameo wave: $(wave)"
up=0
for i in $(seq 1 80); do
  step 10
  seen="$(run rM6b_cameo.cs | sed 's/.*"result": "//')"
  case "$seen" in *_display*) up=$((up + 1)); echo "  step $i: $seen";; esac
  # About a second after the body appears it stands at full height (CameoRise 0.7 s).
  if [ $up -ge 4 ]; then break; fi
done
set -- $(echo "$seen" | sed 's/.* at //')
uncull
aimshot c120_cameo_up 1920 1080 $1 $2 6
aimshot c120_cameo_up_close 1920 1080 $1 $2 3.5
leave

# S5 round M6b (copy of rM6_stills.sh; span: the fallen still after the field is cleared, the north span probed): the stills of levels 18 to 20 that rM4e_stills.sh does not take. From the stage (TD_STAGE_GRAPHICS=1):
#   bash Tools/PlayTest/rM6_stills.sh marks <node>   close stills of the level's landmark, spans, burrow spots and rig (waves off)
#   bash Tools/PlayTest/rM6_stills.sh span           Kestrel Drop on Medium: the north span whole (wave 1), cracking (wave 27), fallen (wave 35)
#   bash Tools/PlayTest/rM6_stills.sh cameo          Drillhead Prime on Medium, wave 29: the spot heaving, the Gravemaw up, the rock after it
#   bash Tools/PlayTest/rM6_stills.sh weak           Drillhead Prime on Medium, wave 60: the Gravemaw with its weak-point window open
# OUT as rM4e_stills.sh (default here Logs/rM6).
export OUT=${OUT:-Logs/rM6b}
what=${1:-marks}
node=${2:-19}
set --
. "$(dirname "$0")/rM4e_stills.sh"
wave() { run wave_probe.cs | sed 's/.*"result": "//' | cut -c1-90; }
skipto() { for i in $(seq 1 $1); do run skip_wave.cs >/dev/null; step 20; done; }
spots() { echo "$1" > Tools/PlayTest/rM6_arg.txt; run rM6_spots.cs | sed 's/.*"result": "//'; }
uncull() { echo "  $(run rM4e_uncull.cs | cut -c1-80)"; step 2; }
if [ "$what" = marks ]; then
  key=$(printf 'c1%02d' $((node + 1)))
  enter "$node 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
  marks="$(spots where)"; echo "  marks: $marks"
  uncull
  echo "$marks" | tr ';' '\n' | while read -r name x z; do
    [ -n "$name" ] && aimshot ${key}_$name 1920 1080 $x $z ${CROPSIZE:-5}
  done
  leave
fi
if [ "$what" = span ]; then
  enter "18 1"
  echo 10 > Tools/PlayTest/rM4e_towers_arg.txt; echo 3 > Tools/PlayTest/rM4e_gate_arg.txt; echo "  guns: $(run rM4e_towers.cs | cut -c1-200)"
  marks="$(spots where)"; echo "  marks: $marks"
  set -- $(echo "$marks" | tr ';' '\n' | grep '^span1 ')
  sx=$2; sz=$3
  for i in 1 2 3 4; do step 60; done
  echo "  whole: $(wave)"; uncull
  aimshot c119_span_whole 1920 1080 $sx $sz 5
  aimshot c119_span_whole_wide 1920 1080 0 0 14.5
  skipto 26; for i in 1 2 3 4; do step 60; done
  echo "  cracking: $(wave)"; uncull
  aimshot c119_span_cracking 1920 1080 $sx $sz 5
  skipto 8; for i in 1 2; do step 30; done
  echo "  fallen: $(wave)"; echo "  at the fall: $(run rM6b_north.cs)"
  # The walkers of the skipped waves were still crossing (the road closes to new spawns; what is on it walks on):
  # clear the field, let the wave's own spawns come, and check nothing walks the north road again.
  echo "  $(run kill_all.cs)"
  for i in 1 2 3 4 5 6; do step 60; done
  echo "  after: $(run rM6b_north.cs)"; uncull
  aimshot c119_span_fallen 1920 1080 $sx $sz 5
  aimshot c119_span_fallen_wide 1920 1080 0 0 14.5
  leave
fi
if [ "$what" = cameo ]; then
  enter "19 1"
  echo 10 > Tools/PlayTest/rM4e_towers_arg.txt; echo 0 > Tools/PlayTest/rM4e_gate_arg.txt; echo "  guns: $(run rM4e_towers.cs | cut -c1-200)"
  marks="$(spots where)"; echo "  marks: $marks"
  set -- $(echo "$marks" | tr ';' '\n' | grep '^spot2 ')
  sx=$2; sz=$3
  skipto 28; echo "  cameo wave: $(wave)"
  # The cameo: marked 8 s into the wave, up 6 s later, down 2.5 s after that (LevelEvent.BossCameo's defaults).
  for i in $(seq 1 11); do step 60; done
  uncull; aimshot c120_cameo_telegraph 1920 1080 $sx $sz 6
  for i in 1 2 3 4; do step 60; done
  uncull; aimshot c120_cameo_up 1920 1080 $sx $sz 6
  aimshot c120_cameo_up_wide 1920 1080 0 0 13.5
  for i in 1 2 3 4 5; do step 60; done
  uncull; aimshot c120_cameo_after 1920 1080 $sx $sz 6
  leave
fi
if [ "$what" = weak2 ]; then
  # The Gravemaw put on the road of Drillhead Prime with the waves off (rM2_scene.cs), its window opened by hand.
  enter "19 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
  m2 gravemaw 0 0.3 6
  for i in $(seq 1 40); do
    step 60
    seen="$(spots boss)"
    echo "$seen" | grep -q "hidden False" && ! echo "$seen" | grep -q "Entrance\|Arriving\|Surfacing\|Burrow\|Roar" && break
  done
  echo "  boss: $seen after $i steps"
  seen="$(spots weak)"; echo "  window opened: $seen"
  step 20
  seen="$(spots boss)"
  set -- $seen
  uncull; aimshot c120_weakpoint 1920 1080 $1 $2 6
  aimshot c120_weakpoint_close 1920 1080 $1 $2 3.5
  leave
fi
if [ "$what" = weak ]; then
  enter "19 1"
  echo 12 > Tools/PlayTest/rM4e_towers_arg.txt; echo 0 > Tools/PlayTest/rM4e_gate_arg.txt; echo "  guns: $(run rM4e_towers.cs | cut -c1-200)"
  skipto 59; echo "  last wave: $(wave)"
  # The Gravemaw comes up under the rig and dives to the road: wait until it walks.
  for i in $(seq 1 60); do
    step 60
    seen="$(spots boss)"
    echo "$seen" | grep -q "Road\|Walk\|Idle" && echo "$seen" | grep -q "hidden False" && break
  done
  echo "  boss: $seen after $i steps"
  seen="$(spots weak)"; echo "  window opened: $seen"
  for i in 1 2; do step 30; done
  seen="$(spots boss)"
  set -- $seen
  uncull; aimshot c120_weakpoint 1920 1080 $1 $2 6
  aimshot c120_weakpoint_close 1920 1080 $1 $2 3.5
  leave
fi

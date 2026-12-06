# S5 round M7a: the cameo of Drillhead Prime as a focus moment in real Play Mode. What: normal | escape | pad | pause | exit.
export OUT=${OUT:-Logs/rM7a}
what=${1:-normal}; set --
. "$(dirname "$0")/rM4e_stills.sh"
state() { run rM7a_state.cs | sed 's/.*"result": "//'; }
free() { u eval --code "UnityEditor.EditorApplication.isPaused = $1; return 1;" --result-only > /dev/null; }
# A real key press: the Input System only hands one to the game while the editor runs, so it runs free for a moment.
key() { free false; u simulate_key --key $1 --action down --result-only > /dev/null; sleep 0.15; u simulate_key --key $1 --action up --result-only > /dev/null; sleep ${2:-0.3}; free true; }
pad() { free false; echo pad > Tools/PlayTest/rM7a_key_arg.txt; run rM7a_key.cs; sleep 0.15; echo padup > Tools/PlayTest/rM7a_key_arg.txt; run rM7a_key.cs; sleep 0.2; free true; }
press() { free false; for w in "$@"; do echo $w > Tools/PlayTest/rM7a_key_arg.txt; run rM7a_key.cs; sleep 0.2; done; free true; }
queue() { echo "  queue: $(run rM7a_queue.cs | sed 's/.*"result": "//')"; }
mkdir -p Logs/rM7a; echo "${SPEED:-2}" > Tools/PlayTest/rM7a_speed_arg.txt; : > Logs/rM7a/active.txt
skiptalk() { for i in 1 2 3 4 5 6; do run r16_dialogue_skip.cs > /dev/null; step 4; done; }
u clear_console --result-only >/dev/null
u open_scene --path Assets/_Project/Scenes/Boot.unity --result-only >/dev/null
u editor_play --result-only | grep -o "Entered[^\"]*"; sleep 8
for i in 1 2 3; do step 60; sleep 1; done
echo on > Tools/PlayTest/rM3_animate_arg.txt; run rM3_animate.cs > /dev/null
echo "${NODE:-19} 1" > Tools/PlayTest/rM1_load_arg.txt; run rM7a_load.cs; sleep 8; step 30
run r17_fixed_step.cs; echo "deploy: $(run deploy.cs)"
for i in $(seq 1 8); do step 60; done
run rM7a_unsee.cs
skiptalk
echo 10 > Tools/PlayTest/rM4e_towers_arg.txt; echo 0 > Tools/PlayTest/rM4e_gate_arg.txt; echo "guns: $(run rM4e_towers.cs | cut -c1-160)"
for i in $(seq 1 60); do w="$(run rM7a_wave.cs | grep -o '[0-9]*$')"; [ "${w:-0}" -ge ${TOWAVE:-29} ] && break; run skip_wave.cs > /dev/null; step 6; run r16_dialogue_skip.cs > /dev/null; run kill_all.cs >/dev/null; done; echo "at wave $w after $i skips"
skiptalk
for i in 1 2; do step 60; skiptalk; done
[ -n "${DRONES:-}" ] && echo "drones: $(run buy_drones.cs | cut -c1-200)"
run rM7a_setup.cs
step 30
queue
echo "playing: $(state)"
[ -n "${LAST:-}" ] && run skip_wave.cs > /dev/null
if [ "$what" = real ]; then
  # In real time from before the moment: the editor runs free until it is over.
  u eval --code 'UnityEngine.Time.captureFramerate = 0; return 1;' --result-only > /dev/null
  free false; for i in $(seq 1 60); do sleep 1; case "$(cat Logs/rM7a/active.txt)" in *off*) break;; esac; done; free true
  echo "real time: $(cat Logs/rM7a/active.txt)"; leave; exit 0
fi
found=0
for i in $(seq 1 250); do
  step 3; s="$(state)"
  case "$s" in *"active True"*) found=1; break;; esac
  case "$s" in *"talk Dlg"*|*"talk Hint"*|*"talk Scan"*) run r16_dialogue_skip.cs >/dev/null;; esac
done
echo "found $found after $i"; echo "begin:   $s"; queue
shots=0
for i in $(seq 1 120); do
  step 4; s="$(state)"; echo "$i: $s" | cut -c1-640 >> Logs/rM7a/focus_$what.txt
  if [ "$what" = normal ] && case "$s" in *"Showing"*) true;; *) false;; esac; then
    shots=$((shots+1)); [ $((shots % 4)) = 2 ] && { shot focus_$what$shots 1920 1080 ui; }
  fi
  if [ $i = 13 ]; then
    echo "mid:     $s"
    case "$what" in
      escape) key Escape; echo "pressed: $(state)"; shot focus_skipped 1920 1080 ui;;
      pad) pad; echo "pressed: $(state)";;
      pause) key P; step 20; echo "paused:  $(state)"; step 20; echo "paused2: $(state)"; shot focus_paused 1920 1080 ui; key Escape 0.05; echo "esc1:    $(state)"; step 4; echo "resumed: $(state)";;
      click) press mouse mouseup; echo "pressed: $(state)"; step 12; echo "after:   $(state)";;
      padlost) press padmove padgone; echo "gone:    $(state)"; step 10; echo "gone2:   $(state)"; key Escape 0.05; step 4; echo "resumed: $(state)";;
      menu) key P; step 4; echo "paused:  $(state)"; echo "menu: $(run rM7a_menu.cs)"; step 4; echo "confirm: $(run rM7a_menu.cs)"; step 40; echo "left: $(run rM7a_menu.cs), time scale $(run rM7a_ts.cs)"; break;;
      exit) u eval --code 'UnityEngine.Time.timeScale = 1f; UnityEngine.SceneManagement.SceneManager.LoadScene(Game.Core.SceneNames.WorldMap); return "left";' --result-only | cut -c1-200; step 30; echo "left, time scale: $(run rM7a_ts.cs)"; break;;
    esac
  fi
  case "$s" in *"active False"*) echo "ended at $i: $s"; queue; break;; esac
done
if [ "$what" != exit ] && [ "$what" != menu ]; then
  step 1; echo "next:    $(state)"; queue; for q in 1 2 3; do run r16_dialogue_skip.cs > /dev/null; step 2; queue; done; shot focus_${what}_after 1920 1080 ui
  skiptalk; step 20; echo "playing: $(state)"
fi
leave

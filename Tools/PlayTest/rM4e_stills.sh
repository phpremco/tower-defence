# S5 round M4e: rM4_stills.sh with a real play still: per node an overview at wave 0 (waves off), then (PLAY=1) the level again with guns built through the placement path and the first waves walking, with the HUD. From the stage (TD_STAGE_GRAPHICS=1): [PLAY=1] [OVERVIEW=0] [CROPS="10 13"] [GUNS=8] [GATE=<index of the gate the guns and the close still are round>] bash Tools/PlayTest/rM4e_stills.sh <node...>
# drives Tools/PlayTest/rM1_scene.cs; its report line is printed after every still.
set -u
cd "$(dirname "$0")/../.." || exit 1
export MSYS_NO_PATHCONV=1
grep -q '^  productName: Tower defense stage' ProjectSettings/ProjectSettings.asset || { echo "not the stage" >&2; exit 1; }
here="$(cygpath -w "$(pwd)")"
out=${OUT:-Logs/rM4e}
mkdir -p "$out"
u() {
  local result n=0
  while :; do
    result="$(UNITY_PROJECT_PATH="$here" unity command "$@" 2>&1)"
    if echo "$result" | grep -q "AMBIGUOUS_EDITOR\|error occurred while sending\|No Pipeline instance" && [ $n -lt 8 ]; then n=$((n + 1)); sleep 4; continue; fi
    echo "$result"; return 0
  done
}
step() { echo "$1 hold" > Tools/PlayTest/frames_arg.txt; u eval_file --file Tools/PlayTest/step_frames.cs --result-only >/dev/null; }
run() { u eval_file --file "Tools/PlayTest/$1" --result-only | grep -o '"result": "[^"]*\|"message": "[^"]*' | cut -c1-2400; }
shot() { echo "$2 $3 ${4:-}" > Tools/PlayTest/r88c_cam_arg.txt; echo "$out/$1.png" >> Tools/PlayTest/r88c_cam_arg.txt; echo "$1: $(run r88m_ui_shot.cs | cut -c1-200)"; }
scene() { echo "$*" > Tools/PlayTest/rM1_arg.txt; echo "  $1: $(run rM1_scene.cs)"; }
enter() {
  u clear_console --result-only >/dev/null
  u open_scene --path Assets/_Project/Scenes/Boot.unity --result-only >/dev/null
  u editor_play --result-only | grep -o "Entered[^\"]*"
  sleep 8
  for i in 1 2 3; do step 60; sleep 1; done
  echo on > Tools/PlayTest/rM3_animate_arg.txt; run rM3_animate.cs > /dev/null
  echo "$1" > Tools/PlayTest/rM1_load_arg.txt; run rM1_load.cs
  sleep 8
  step 30
  run r17_fixed_step.cs
  echo "deploy: $(run deploy.cs)"
  for i in $(seq 1 10); do step 60; done
  echo "dialogue: $(run r16_dialogue_skip.cs)"
  step 60
  echo "dialogue: $(run r16_dialogue_skip.cs)"
  step 30
}
leave() {
  echo "console: $(u console_status --result-only | grep -E 'consoleErrors|consoleWarnings' | tr -d '\n')"
  u console --result-only | grep -o '"logType": "[A-Za-z]*", *"message": "[^"]*' | grep -v "allocation\|\"Log\"" | cut -c1-500 | sort | uniq -c | sort -rn | head -8
  echo off > Tools/PlayTest/rM3_animate_arg.txt; run rM3_animate.cs > /dev/null
  u editor_stop --result-only >/dev/null
  sleep 5
}

# A still with an aim: aimshot <name> <w> <h> <x> <z> <size> [ui]
aimshot() { printf '%s %s %s
%s
%s %s %s
' "$2" "$3" "${7:-}" "$out/$1.png" "$4" "$5" "$6" > Tools/PlayTest/r88c_cam_arg.txt; echo "$1: $(run rM2_shot.cs | cut -c1-200)"; }
m2() { echo "$*" > Tools/PlayTest/rM2_arg.txt; echo "  $1: $(run rM2_scene.cs)"; }
if ! u editor_status --result-only | grep -q '"playMode": *"stopped"'; then echo "STAGE NOT STOPPED - abort"; exit 1; fi
for n in "$@"; do
  key=$(printf 'c1%02d' $((n + 1)))
  echo "== $key"
  if [ "${OVERVIEW:-1}" = 1 ]; then
    enter "$n 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
    echo "  $(run rM4e_uncull.cs | cut -c1-80)"; step 2
    aimshot ${key}_overview 1920 1080 0 0 ${SIZE:-13.5}
    if echo " ${CROPS:-} " | grep -q " $n "; then
      [ -n "${HOOK:-}" ] && echo "  hook: $(run $HOOK | cut -c1-900)"
      marks="$(run rM4_marks.cs | sed 's/.*"result": "//')"
      echo "  marks: $marks"; [ -n "${DEBUG:-}" ] && echo "  debug: $(run rM4_debug.cs | cut -c1-900)"
      echo "$marks" | tr ';' '
' | while read -r name x z; do
        [ -n "$name" ] && aimshot ${key}_$name 1920 1080 $x $z ${CROPSIZE:-5}
      done
    fi
    leave
  fi
  if [ "${PLAY:-0}" = 1 ]; then
    enter "$n 1"
    echo "${GATE:-0}" > Tools/PlayTest/rM4e_gate_arg.txt
    echo "${GUNS:-8}" > Tools/PlayTest/rM4e_towers_arg.txt; echo "  guns: $(run rM4e_towers.cs | cut -c1-400)"
    # The waves run on: step until creatures stand at the first gate (or give up after two minutes of game time).
    for i in $(seq 1 ${PLAYSTEPS:-60}); do
      step 60
      seen="$(run rM4e_creatures.cs | sed 's/.*"result": "//')"
      set -- $seen
      [ "${1:-0}" -ge "${CREATURES:-4}" ] 2>/dev/null && [ "$i" -ge "${MINSTEPS:-8}" ] && break
    done
    step 45
    echo "  creatures at the first gate, its x z: $seen after $i steps"
    shot ${key}_play 1920 1080 ui
    set -- $seen
    echo "  $(run rM4e_uncull.cs | cut -c1-80)"; step 2
    aimshot ${key}_play_close 1920 1080 ${2:-0} ${3:-0} ${CLOSESIZE:-7}
    leave
  fi
done

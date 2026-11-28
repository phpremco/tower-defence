# S5 round M4f: the helpers of rM4e_stills.sh as a library (source it from the stage root).
export MSYS_NO_PATHCONV=1
grep -q '^  productName: Tower defense stage' ProjectSettings/ProjectSettings.asset || { echo "not the stage" >&2; exit 1; }
here="$(cygpath -w "$(pwd)")"
out=${OUT:-Logs/rM4f}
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
aimshot() { printf '%s %s %s\n%s\n%s %s %s\n' "$2" "$3" "${7:-}" "$out/$1.png" "$4" "$5" "$6" > Tools/PlayTest/r88c_cam_arg.txt; echo "$1: $(run rM2_shot.cs | cut -c1-200)"; }
spawn() { echo "$*" > Tools/PlayTest/rM4f_spawn_arg.txt; echo "  $(run rM4f_spawn.cs | cut -c1-300)"; }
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
guns() { echo "${2:-0}" > Tools/PlayTest/rM4e_gate_arg.txt; echo "$1" > Tools/PlayTest/rM4e_towers_arg.txt; echo "  guns: $(run rM4f_guns.cs | cut -c1-400)"; }
gatepos() { run rM4e_creatures.cs | sed 's/.*"result": "//'; }
stopped() { u editor_status --result-only | grep -q '"playMode": *"stopped"'; }

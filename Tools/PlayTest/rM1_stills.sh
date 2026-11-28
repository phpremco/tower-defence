#!/usr/bin/env bash
# S5 round M1: the in-play checks of the merged mechanics as stills, in the STAGE (editor started with
# TD_STAGE_GRAPHICS=1). From the stage: OUT=Logs/rM1 bash Tools/PlayTest/rM1_stills.sh [railgun] [acid] [repair] [hud]
# Each scene loads Shard Ridge (node 2) on Medium in a fresh play session, switches the waves off (not for "hud") and
# drives Tools/PlayTest/rM1_scene.cs; its report line is printed after every still.
set -u
cd "$(dirname "$0")/../.." || exit 1
export MSYS_NO_PATHCONV=1
grep -q '^  productName: Tower defense stage' ProjectSettings/ProjectSettings.asset || { echo "not the stage" >&2; exit 1; }
here="$(cygpath -w "$(pwd)")"
out=${OUT:-Logs/rM1}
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
  u editor_stop --result-only >/dev/null
  sleep 5
}

if ! u editor_status --result-only | grep -q '"playMode": *"stopped"'; then echo "STAGE NOT STOPPED - abort"; exit 1; fi
for s in ${@:-railgun acid repair hud}; do
  echo "== $s"
  case "$s" in
    railgun)
      enter "2 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"
      run kill_all.cs > /dev/null; step 30
      scene railgun 0 0.3 6; step 1; shot railgun_0 1920 1080; scene report
      k=0; for n in 10 20 20 20 20 30; do k=$((k + 1)); step "$n"; shot "railgun_$k" 1920 1080; scene report; done
      leave ;;
    acid)
      enter "2 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"
      run kill_all.cs > /dev/null; step 30
      scene acid 0 0.3 6; step 4; shot acid_0 1920 1080; scene report
      k=0; for n in 30 30 60 60 90; do k=$((k + 1)); step "$n"; shot "acid_$k" 1920 1080; scene report; done
      leave ;;
    repair)
      enter "2 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"
      run kill_all.cs > /dev/null
      for i in 1 2 3 4; do step 60; done
      scene repair 5; step 20; shot repair_0 1920 1080; scene report
      scene repair_use; step 6; shot repair_1 1920 1080; scene report
      step 20; shot repair_2 1920 1080
      leave ;;
    hud)
      enter "2 1 whiteout 3 4"
      scene report; shot hud_w0 1280 720 ui
      scene preview8; for i in 1 2 3; do step 30; done; scene report; shot hud_preview8 1280 720 ui
      scene preview_back; step 5
      echo fast > Tools/PlayTest/r73_call_arg.txt; run r73_call.cs > /dev/null
      for i in 1 2 3; do step 60; done; scene report; shot hud_whiteout 1280 720 ui; shot field_whiteout 1920 1080
      leave ;;
  esac
done

#!/usr/bin/env bash
# S5 round M3 (rM2_stills.sh with a probe scene and closer aims): the in-play checks of the imported art as stills (header of rM1_stills.sh), in the STAGE (editor started with
# TD_STAGE_GRAPHICS=1). From the stage: OUT=Logs/rM2 bash Tools/PlayTest/rM2_stills.sh <scene...>
# Each scene loads Shard Ridge (node 2) on Medium in a fresh play session, switches the waves off (not for "hud") and
# drives Tools/PlayTest/rM1_scene.cs; its report line is printed after every still.
set -u
cd "$(dirname "$0")/../.." || exit 1
export MSYS_NO_PATHCONV=1
grep -q '^  productName: Tower defense stage' ProjectSettings/ProjectSettings.asset || { echo "not the stage" >&2; exit 1; }
here="$(cygpath -w "$(pwd)")"
out=${OUT:-Logs/rM3}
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
for s in "$@"; do
  echo "== $s"
  case "$s" in
    lichen)
      enter "2 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"
      run kill_all.cs > /dev/null; step 30
      m2 lichen 0 0.3 5; step 30; shot lichen_walk_play 1920 1080; m2 report
      m2 hurt 0.55; step 6; shot lichen_hurt_0 1920 1080; m2 report
      m2 hurt 0.2; step 6; shot lichen_hurt_1 1920 1080; m2 report
      step 60; shot lichen_regrow_0 1920 1080; m2 report
      step 90; shot lichen_regrow_1 1920 1080; m2 report
      step 240; shot lichen_regrow_2 1920 1080; m2 report
      leave ;;
    lichenprobe)
      enter "2 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"
      run kill_all.cs > /dev/null; step 30
      m2 lichen 0 0.3 9; step 30; shot lichen_close_whole 1920 1080; echo "probe: $(run rM2_shed_probe.cs)"
      m2 hurt 0.2; step 6; shot lichen_close_hurt 1920 1080; echo "probe: $(run rM2_shed_probe.cs)"
      step 150; shot lichen_close_regrow_a 1920 1080; echo "probe: $(run rM2_shed_probe.cs)"
      step 240; shot lichen_close_regrow_b 1920 1080; echo "probe: $(run rM2_shed_probe.cs)"; m2 report
      leave ;;
    acid)
      enter "2 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"
      run kill_all.cs > /dev/null; step 30
      m2 acid 0 0.3 5; step 20; shot acid_0 1920 1080; m2 report
      k=0; for n in 8 8 30 60; do k=$((k + 1)); step "$n"; shot "acid_$k" 1920 1080; m2 report; done
      leave ;;
    slash)
      enter "2 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"
      run kill_all.cs > /dev/null; for i in 1 2 3 4; do step 60; done
      m2 slash 0 0 8
      k=0; for n in 16 3 3 3 3 3 3 3 3 3 3 3; do k=$((k + 1)); step "$n"; shot "slash_$k" 1920 1080; [ $((k % 4)) = 0 ] && m2 report | cut -c1-200; done
      leave ;;
    pod)
      enter "2 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"
      run kill_all.cs > /dev/null; for i in 1 2 3 4; do step 60; done
      m2 pod 5; step 45; shot pod_falling 1920 1080
      step 38; shot pod_falling_low 1920 1080
      step 22; m2 pod_land; step 3; shot pod_open 1920 1080
      leave ;;
    gravemaw)
      enter "5 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"
      run kill_all.cs > /dev/null; step 30
      m2 gravemaw_art 0 0.35 4.5 1.0; step 2; shot gravemaw_art 1920 1080
      leave ;;
    l8)
      enter "7 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
      m2 info
      shot c108_play 1920 1080
      aimshot c108_overview 1920 1080 0 0 13
      aimshot c108_bridge_a 1920 1080 -14 -2 5
      aimshot c108_bridge_b 1920 1080 2 -6 5
      leave ;;
    l10)
      enter "9 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
      m2 info
      shot c110_play 1920 1080
      aimshot c110_overview 1920 1080 0 0 13
      aimshot c110_terrace 1920 1080 0 2 6
      leave ;;
    hud)
      enter "2 1 whiteout 3 4"
      scene report; shot hud_w0 1280 720 ui
      scene preview8; for i in 1 2 3 4 5 6; do step 30; done; scene report; shot hud_preview8 1280 720 ui
      scene preview_back; step 5
      echo fast > Tools/PlayTest/r73_call_arg.txt; run r73_call.cs > /dev/null
      for i in 1 2 3; do step 60; done; scene report; shot hud_whiteout 1280 720 ui; shot field_whiteout 1920 1080
      leave ;;
  esac
done

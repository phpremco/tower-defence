#!/usr/bin/env bash
# Round 88m: stills of the HUD on the countdown to chosen waves of a level (the next-wave preview's road rows, the
# pulse at the heavy entrance), in the STAGE (editor started with TD_STAGE_GRAPHICS=1). From the stage:
#   OUT=Logs/r88m SHOTS="w3:3:20:11:1 w5:5:20:11:1 w5_south:5:6:4:2.2" bash Tools/PlayTest/r88m_stills.sh [node] [difficulty]
# SHOTS: "name:wave:cellx:celly:zoom ...". Every still is 1920x1080 with the HUD; a second one at 1280x720 is <name>_720.
set -u
cd "$(dirname "$0")/../.." || exit 1
export MSYS_NO_PATHCONV=1
grep -q '^  productName: Tower defense stage' ProjectSettings/ProjectSettings.asset || { echo "not the stage: run this from the stage copy" >&2; exit 1; }
here="$(cygpath -w "$(pwd)")"
out=${OUT:-Logs/r88m}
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
view() { echo "$1 $2 $3" > Tools/PlayTest/r88i_view_arg.txt; run r88i_view.cs; step 20; }
shot() { echo "$2 $3 ui" > Tools/PlayTest/r88c_cam_arg.txt; echo "$out/$1.png" >> Tools/PlayTest/r88c_cam_arg.txt; echo "$1: $(run r88m_ui_shot.cs | cut -c1-300)"; }

if ! u editor_status --result-only | grep -q '"playMode": *"stopped"'; then echo "STAGE NOT STOPPED - abort"; exit 1; fi
u clear_console --result-only >/dev/null
u open_scene --path Assets/_Project/Scenes/Boot.unity --result-only >/dev/null
u editor_play --result-only | grep -o "Entered[^\"]*"
sleep 8
for i in 1 2 3; do step 60; sleep 1; done
echo "${1:-2} ${2:-2}" > Tools/PlayTest/r37_load_arg.txt; run r37_load.cs
sleep 8
step 30
run r17_fixed_step.cs
echo "deploy: $(run deploy.cs)"
for i in $(seq 1 10); do step 60; done
echo "dialogue: $(run r16_dialogue_skip.cs)"
step 60
echo "dialogue: $(run r16_dialogue_skip.cs)"

for s in ${SHOTS:-w3:3:20:11:1}; do
  IFS=: read -r name wave vx vy vz <<< "$s"
  echo "$wave 9" > Tools/PlayTest/r88m_next_arg.txt; run r88m_next.cs
  view "$vx" "$vy" "$vz"; step 10
  shot "$name" 1920 1080
  shot "${name}_720" 1280 720
done
echo "console: $(u console_status --result-only | grep -E 'consoleErrors|consoleWarnings' | tr -d '\n')"
u console --result-only | grep -o '"logType": "[A-Za-z]*", *"message": "[^"]*' | grep -v "allocation\|\"Log\"" | cut -c1-300 | sort | uniq -c | sort -rn | head -8
u editor_stop --result-only >/dev/null
sleep 4

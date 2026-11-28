#!/usr/bin/env bash
# Round 88l: stills of any level from the game camera at the views in VIEWS ("name:cellx:celly:zoom ..."; round 88i's script with its views freed), taken in the STAGE (its editor started
# with TD_STAGE_GRAPHICS=1), never in the open editor and without any save handling. From the stage:
#   OUT=Logs/r88l VIEWS="fl_map:20:11:1 fl_base:32:8:2.2" bash Tools/PlayTest/r88l_stills.sh [node] [difficulty]
# Writes the whole map, the approach to the base, the gates of the long road and the gates of the south track.
set -u
cd "$(dirname "$0")/../.." || exit 1
export MSYS_NO_PATHCONV=1
grep -q '^  productName: Tower defense stage' ProjectSettings/ProjectSettings.asset || { echo "not the stage: run this from the stage copy" >&2; exit 1; }
here="$(cygpath -w "$(pwd)")"
out=${OUT:-Logs/r88i}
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
shot() { echo "1920 1080 clean" > Tools/PlayTest/r88c_cam_arg.txt; echo "$out/$1.png" >> Tools/PlayTest/r88c_cam_arg.txt; echo "$1: $(run r88c_cam_shot.cs | cut -c1-300)"; }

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
run no_waves.cs

for v in ${VIEWS:-map:20:11:1}; do IFS=: read -r name vx vy vz <<< "$v"; view "$vx" "$vy" "$vz"; shot "$name"; done
echo "console: $(u console_status --result-only | grep -E 'consoleErrors|consoleWarnings' | tr -d '\n')"
u console --result-only | grep -o '"logType": "[A-Za-z]*", *"message": "[^"]*' | grep -v "allocation\|\"Log\"" | cut -c1-300 | sort | uniq -c | sort -rn | head -8
u editor_stop --result-only >/dev/null
sleep 4

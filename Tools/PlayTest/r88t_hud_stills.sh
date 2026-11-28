#!/usr/bin/env bash
# Round 88t: the Drones panel with its energy bar as stills at 1280x720 (the handheld size), in the STAGE (editor started
# with TD_STAGE_GRAPHICS=1). From the stage: bash Tools/PlayTest/r88t_hud_stills.sh [node] [difficulty]
# Stills go to Logs/r88t: hud_0 no energy (every card dark), hud_1 120 in store (repair lit), hud_2 the repair card
# focused (the description with its price), hud_3 after the launch (20 left, the purse untouched), hud_4 the full store.
set -u
cd "$(dirname "$0")/../.." || exit 1
export MSYS_NO_PATHCONV=1
grep -q '^  productName: Tower defense stage' ProjectSettings/ProjectSettings.asset || { echo "not the stage" >&2; exit 1; }
here="$(cygpath -w "$(pwd)")"
out=${OUT:-Logs/r88t}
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
shot() { echo "1280 720 ui" > Tools/PlayTest/r88c_cam_arg.txt; echo "$out/$1.png" >> Tools/PlayTest/r88c_cam_arg.txt; echo "$1: $(run r88m_ui_shot.cs | cut -c1-200)"; }
energy() { echo "$1 $2" > Tools/PlayTest/r88t_energy_arg.txt; echo "  $(run r88t_energy.cs)"; }

if ! u editor_status --result-only | grep -q '"playMode": *"stopped"'; then echo "STAGE NOT STOPPED - abort"; exit 1; fi
u clear_console --result-only >/dev/null
u open_scene --path Assets/_Project/Scenes/Boot.unity --result-only >/dev/null
u editor_play --result-only | grep -o "Entered[^\"]*"
sleep 8
for i in 1 2 3; do step 60; sleep 1; done
echo "${1:-2} ${2:-1}" > Tools/PlayTest/r37_load_arg.txt; run r37_load.cs
sleep 8
step 30
run r17_fixed_step.cs
echo "deploy: $(run deploy.cs)"
for i in $(seq 1 10); do step 60; done
echo "dialogue: $(run r16_dialogue_skip.cs)"
step 60
echo "dialogue: $(run r16_dialogue_skip.cs)"
step 10
energy show 0; shot hud_0
energy add 120; step 3; shot hud_1
energy focus 0; step 3; shot hud_2
energy unfocus 0; energy launch 0; step 30; shot hud_3
energy add 250; step 3; shot hud_4
echo "console: $(u console_status --result-only | grep -E 'consoleErrors|consoleWarnings' | tr -d '\n')"
u console --result-only | grep -o '"logType": "[A-Za-z]*", *"message": "[^"]*' | grep -v "allocation\|\"Log\"" | cut -c1-300 | sort | uniq -c | sort -rn | head -8
u editor_stop --result-only >/dev/null
sleep 4

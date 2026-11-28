#!/usr/bin/env bash
# Round 88m: a still of Dr. Voss calling the first swing (Dlg_Warn_FrontSwing) on Shard Ridge, in the STAGE with the
# story on: loads the level as the map does, skips the briefing, the fly-over and the level's own lines, pins the
# countdown to the swing wave and takes the still.   OUT=Logs/r88m bash Tools/PlayTest/r88m_swing_still.sh [node] [difficulty] [wave]
set -u
cd "$(dirname "$0")/../.." || exit 1
export MSYS_NO_PATHCONV=1
grep -q '^  productName: Tower defense stage' ProjectSettings/ProjectSettings.asset || { echo "not the stage" >&2; exit 1; }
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
shot() { echo "$2 $3 ui" > Tools/PlayTest/r88c_cam_arg.txt; echo "$out/$1.png" >> Tools/PlayTest/r88c_cam_arg.txt; echo "$1: $(run r88m_ui_shot.cs | cut -c1-300)"; }

if ! u editor_status --result-only | grep -q '"playMode": *"stopped"'; then echo "STAGE NOT STOPPED - abort"; exit 1; fi
u clear_console --result-only >/dev/null
u open_scene --path Assets/_Project/Scenes/Boot.unity --result-only >/dev/null
u editor_play --result-only | grep -o "Entered[^\"]*"
sleep 8
for i in 1 2 3; do step 60; sleep 1; done
echo "${1:-2} ${2:-2}" > Tools/PlayTest/r37_load_arg.txt; run r88m_load_story.cs
sleep 8
step 30
run r17_fixed_step.cs
echo "deploy: $(run deploy.cs)"
for i in $(seq 1 14); do step 60; run r16_dialogue_skip.cs > /dev/null; done
echo "before: $(run r88m_state.cs)"
echo "${3:-5} 9" > Tools/PlayTest/r88m_next_arg.txt; run r88m_next.cs
echo "20 11 1" > Tools/PlayTest/r88i_view_arg.txt; run r88i_view.cs > /dev/null
step 10
echo "after: $(run r88m_state.cs)"
step 60
echo "after 60: $(run r88m_state.cs)"
shot swing_call 1920 1080
echo "console: $(u console_status --result-only | grep -E 'consoleErrors|consoleWarnings' | tr -d '\n')"
u console --result-only | grep -o '"logType": "[A-Za-z]*", *"message": "[^"]*' | grep -v "allocation\|\"Log\"" | cut -c1-300 | sort | uniq -c | sort -rn | head -8
u editor_stop --result-only >/dev/null
sleep 4

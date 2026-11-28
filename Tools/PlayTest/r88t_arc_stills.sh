#!/usr/bin/env bash
# Round 88t: r88r_strike_stills.sh on r88t_arc_probe.cs (the moment "volleymove": the boss walks on under its volley).
# Round 88p: a strike on a gun as a run of stills (r88o_brace.cs stops the creature mid-wind-up at a probe gun), in the
# STAGE (editor started with TD_STAGE_GRAPHICS=1). From the stage:
#   OUT=Logs/r88r SEQ="4 2 1 1 2 4" SHOTS="crag:Cragback:0:0.3:2.6:0.6" bash Tools/PlayTest/r88r_strike_stills.sh [node] [difficulty]
# SHOTS: "name:EnemyId:path:share:zoom[:wind-up share | volley | pulse | laser | gate | base] ...". Stills are 1920x1080 without the HUD: <name>_0 where the
# probe stopped, then <name>_1.. after each step of SEQ frames (1/30 s each); the probe's line says how much wind-up was left.
# EVAL=<file under Tools/PlayTest> runs that eval file after every still (r88r_particles.cs: the strike's particle systems).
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
shot() { echo "$2 $3" > Tools/PlayTest/r88c_cam_arg.txt; echo "$out/$1.png" >> Tools/PlayTest/r88c_cam_arg.txt; echo "$1: $(run r88m_ui_shot.cs | cut -c1-300)"; }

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
echo "no waves: $(run no_waves.cs | cut -c1-120)"

for s in ${SHOTS:-skyray:Skyray:2:0.5:2.2}; do
  IFS=: read -r name id path share zoom wind <<< "$s"
  echo "$id $path $share $zoom ${wind:-0.8}" > Tools/PlayTest/r88o_brace_arg.txt
  # A word instead of a wind-up share asks for a boss power or a siege blow (r88r_probe.cs: volley pulse laser gate base).
  case "${wind:-0.8}" in [a-z]*) probe=r88t_arc_probe.cs ;; *) probe=r88o_brace.cs ;; esac
  echo "$name: $(run $probe)"
  shot "${name}_0" 1920 1080
  k=0
  for n in ${SEQ:-4 2 1 1 2 4}; do k=$((k + 1)); step "$n"; shot "${name}_$k" 1920 1080; [ -n "${EVAL:-}" ] && echo "eval $k: $(run "$EVAL")"; done
  run kill_all.cs > /dev/null
  step 30
done
echo "console: $(u console_status --result-only | grep -E 'consoleErrors|consoleWarnings' | tr -d '\n')"
u console --result-only | grep -o '"logType": "[A-Za-z]*", *"message": "[^"]*' | grep -v "allocation\|\"Log\"" | cut -c1-300 | sort | uniq -c | sort -rn | head -8
u editor_stop --result-only >/dev/null
sleep 4

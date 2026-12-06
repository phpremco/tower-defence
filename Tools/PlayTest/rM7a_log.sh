# S5 round M7a: the play log in a real game (start the stage with TD_PLAYLOG=1): level 1 (NODE) with its briefing, guns, drones and
# real waves; "win": played to the last wave and won, "loss": the base falls, "boss": a boss is sent and killed, then left.
export OUT=${OUT:-Logs/rM7a/log}
what=${1:-win}; set --
. "$(dirname "$0")/rM4e_stills.sh"
before="$(ls Logs/Playtests 2>/dev/null | wc -l)"
u clear_console --result-only >/dev/null
u open_scene --path Assets/_Project/Scenes/Boot.unity --result-only >/dev/null
u editor_play --result-only | grep -o "Entered[^\"]*"; sleep 8
for i in 1 2 3; do step 60; sleep 1; done
echo on > Tools/PlayTest/rM3_animate_arg.txt; run rM3_animate.cs > /dev/null
echo "${NODE:-0} 0" > Tools/PlayTest/rM1_load_arg.txt; run rM7a_load.cs; sleep 8; step 30
run r17_fixed_step.cs; echo "deploy: $(run deploy.cs)"
talk() { for q in 1 2 3; do run r16_dialogue_skip.cs > /dev/null; step 2; done; }
for i in $(seq 1 8); do step 60; talk; done
echo 8 > Tools/PlayTest/rM4e_towers_arg.txt; echo 0 > Tools/PlayTest/rM4e_gate_arg.txt; echo "guns: $(run rM4e_towers.cs | cut -c1-160)"
echo "drones: $(run buy_drones.cs | cut -c1-120)"
# Two waves as they come, with the harvest drone out.
for i in $(seq 1 25); do step 100; talk; done; echo "wave $(run rM7a_wave.cs)"
if [ "$what" = boss ]; then
  echo "PackAlpha Gate" > Tools/PlayTest/enemy_arg.txt; echo "boss: $(run spawn_enemy.cs)"
  for i in 1 2 3 4 5; do step 60; talk; done; run kill_all.cs; step 30; talk; step 60; talk
fi
if [ "$what" = loss ]; then echo "base: $(run rM7a_baseloss.cs)"; for i in 1 2 3; do step 40; done; fi
if [ "$what" = win ]; then
  for i in $(seq 1 80); do r="$(run skip_wave.cs)"; step 6; talk; run kill_all.cs > /dev/null; case "$r" in *over*) break;; *last*) step 90; run kill_all.cs > /dev/null;; esac; done; echo "end: $r"
fi
echo "console so far: $(u console_status --result-only | grep -E 'consoleErrors|consoleWarnings' | tr -d '\n')"
leave
f="Logs/Playtests/$(ls -t Logs/Playtests | head -1)"; echo "$before files before, now $(ls Logs/Playtests | wc -l): $f, $(wc -l < "$f") lines"
grep '"type":"start"' "$f" | cut -c1-300; grep '"type":"wave"' "$f" | head -3 | cut -c1-420; grep '"type":"boss"' "$f" | head -2 | cut -c1-300; tail -1 "$f"
grep -o '"harvest":[1-9][0-9]*,"early' "$f" | head -3; grep -o '"drones":{[^}]*}' "$f" | tail -1

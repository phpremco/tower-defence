#!/usr/bin/env bash
# S5 round A: recompile on the stage's editor and wait until it is done (stage.sh compile calls `refresh`, which the CLI
# no longer has). Prints the status and any compile error of this compile. Run from the stage.
cd "$(dirname "$0")/../.." || exit 1
before=$(grep -ac "" Logs/stage_editor.log)
bash Tools/PlayTest/stage.sh cmd recompile > /dev/null
sleep 6
n=0
while bash Tools/PlayTest/stage.sh cmd recompile_status | tail -1 | grep -q "compiling" && [ $n -lt 90 ]; do sleep 4; n=$((n + 1)); done
bash Tools/PlayTest/stage.sh cmd recompile_status | tail -1 | cut -c1-300
tail -n +"$before" Logs/stage_editor.log | grep -a "error CS\|warning CS" | sort -u | tail -20

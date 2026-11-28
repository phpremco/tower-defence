#!/usr/bin/env bash
# S5 round A: EditMode test classes on the stage's editor, one at a time (the full suite holds the plan search), with a
# line per class: passed / failed / skipped and the failures' names and messages. Run from the stage:
#   bash Tools/PlayTest/rA_tests.sh RoundATests LayoutTests ...
cd "$(dirname "$0")/../.." || exit 1
for cls in "$@"; do
  out="$(bash Tools/PlayTest/stage.sh cmd run_tests --mode EditMode --filter "$cls" --result-only --timeout 1800 2>&1)"
  passed=$(echo "$out" | grep -c '"Status": *"Passed"'); failed=$(echo "$out" | grep -c '"Status": *"Failed"'); other=$(echo "$out" | grep -c '"Status": *"\(Skipped\|Inconclusive\|Ignored\)"')
  echo "$cls: $passed passed, $failed failed, $other skipped"
  if [ "$failed" -gt 0 ] || [ "$passed" -eq 0 ]; then echo "$out" | grep -B2 -A3 '"Status": *"Failed"' | grep -E '"FullName"|"Message"' | cut -c1-900; [ "$passed" -eq 0 ] && echo "$out" | tail -3 | cut -c1-400; fi
done

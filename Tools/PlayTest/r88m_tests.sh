#!/usr/bin/env bash
# Round 88m: EditMode classes one after another on the STAGE's editor, as r88i_tests.sh, with each failed test's name
# and message read from the stage's TestResults.xml.   bash Tools/PlayTest/r88m_tests.sh Class [Class ...]
set -u
cd "$(dirname "$0")/../.." || exit 1
export MSYS_NO_PATHCONV=1
grep -q '^  productName: Tower defense stage' ProjectSettings/ProjectSettings.asset || { echo "not the stage" >&2; exit 1; }
xml="$USERPROFILE\AppData\LocalLow\DefaultCompany\Tower defense stage\TestResults.xml"
passed=0; total=0
for class in "$@"; do
  result="$(bash Tools/PlayTest/stage.sh cmd run_tests --mode EditMode --filter "$class" --timeout 1500 2>&1)"
  line="$(echo "$result" | grep -o '[0-9]*/[0-9]* passed[^"]*' | head -1)"
  echo "$class: ${line:-$(echo "$result" | tail -1 | cut -c1-300)}"
  if [ -n "$line" ]; then
    p=${line%%/*}; t=${line#*/}; t=${t%% *}
    passed=$((passed + p)); total=$((total + t))
    [ "$p" = "$t" ] || python -I - "$xml" <<'PY'
import sys, xml.etree.ElementTree as ET
for case in ET.parse(sys.argv[1]).getroot().iter('test-case'):
    if case.get('result') == 'Failed':
        message = case.find('failure/message')
        print('  FAILED', case.get('name'), '::', (message.text or '').strip()[:900] if message is not None else '')
PY
  fi
done
echo "TOTAL: $passed/$total passed"

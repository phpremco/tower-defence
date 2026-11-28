#!/usr/bin/env bash
# Round 88m: eval_file on the stage's editor, the "result" string printed as plain text.
#   bash Tools/PlayTest/r88m_eval.sh Tools/PlayTest/<file>.cs [out.txt]
cd "$(dirname "$0")/../.."
out="$(bash Tools/PlayTest/stage.sh cmd eval_file --file "$1" | python -I -c "
import sys, json
t = sys.stdin.read()
a = t.find('{'); b = t.rfind('}	{') if '}	{' in t else t.rfind('}')
try:
    j = json.loads(t[a:b + 1]); print(j['result'] if j.get('success') else t)
except Exception as e: print(t)
")"
if [ -n "${2:-}" ]; then echo "$out" > "$2"; else echo "$out"; fi

#!/usr/bin/env bash
# Round 88k: every wave of a level per difficulty as text, per species "main road / every other road"
# (Tools/PlayTest/r88k_wave.cs on the stage's editor). The level is the asset name in r88i_probe_arg.txt.
#   bash Tools/PlayTest/r88k_waves.sh [out.txt]        # default: prints
set -uo pipefail
cd "$(dirname "$0")/../.."
out="$(bash Tools/PlayTest/stage.sh cmd eval_file --file Tools/PlayTest/r88k_wave.cs | tail -1 | sed 's/.*"result":"//; s/"}.*//' | sed 's/\\n/\n/g')"
if [ -n "${1:-}" ]; then echo "$out" > "$1"; else echo "$out"; fi

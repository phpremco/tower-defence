#!/usr/bin/env bash
# Round 88m: one level's scalar in wave_tuning.txt, the waves solved again on the stage's editor, and the proof that
# only that level's waves moved.   bash Tools/PlayTest/r88m_scalar.sh C1_03 0.8
set -u
cd "$(dirname "$0")/../.." || exit 1
key=$1; value=$2
md5sum Assets/_Project/Data/Waves/*.asset > ../r88m_md5_tmp.txt
sed -i "s/^$key .*\$/$key $value/" Tools/PlayTest/wave_tuning.txt
bash Tools/PlayTest/stage.sh run ApplyRound68.cs ApplyRound68.Run | grep -o '"success":[a-z]*' | head -1
md5sum Assets/_Project/Data/Waves/*.asset | diff - ../r88m_md5_tmp.txt | grep '^<' | sed 's/.*Waves_/moved: Waves_/'

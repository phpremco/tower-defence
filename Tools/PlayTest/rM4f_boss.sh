# S5 round M4f: the Crystal Warlord at the first gate of Ironback Pass (Medium), alone: frames of its blows on the
# gate (the sword), then its plate cut to 30% and a regrowth primed: frames of the plates growing, with the figures.
# From the stage: TAG=after bash Tools/PlayTest/rM4f_boss.sh
cd "$(dirname "$0")/../.." || exit 1
. Tools/PlayTest/rM4f_lib.sh
stopped || { echo "STAGE NOT STOPPED"; exit 1; }
tag=${TAG:-after}
warlord() { echo "$1" > Tools/PlayTest/rM4f_warlord_arg.txt; run rM4f_warlord.cs | sed 's/.*"result": "//'; }
enter "11 1"; echo "no waves: $(run no_waves.cs | cut -c1-80)"; echo "  kill: $(run kill_all.cs | cut -c1-80)"
spawn CrystalWarlord 1 3
set -- $(gatepos); gx=$2; gz=$3
for i in $(seq 1 ${WALK:-10}); do step 30; done
echo "  at the gate: $(warlord list)"
for i in $(seq 1 ${SWING:-14}); do step 6; aimshot boss_${tag}_swing_$(printf %02d $i) 1280 720 $gx $gz ${SIZE:-3.4}; done
echo "  after the blows: $(warlord list)"
echo "  stripped: $(warlord 'strip 0.3')"
echo "  primed: $(warlord regrow)"
for i in $(seq 1 ${GROW:-12}); do step 8; aimshot boss_${tag}_grow_$(printf %02d $i) 1280 720 $gx $gz ${SIZE:-3.4}; [ $i = 4 ] && echo "  mid: $(warlord list)"; done
echo "  regrown: $(warlord list)"
leave

# S5 round M4f: stills of blows and skills at the first gate of a node (default Ironback Pass): Cragbacks at the guns
# and the gate, then the Crystal Warlord. TAG names the set (before/after). From the stage: TAG=before bash Tools/PlayTest/rM4f_fx.sh [node]
cd "$(dirname "$0")/../.." || exit 1
. Tools/PlayTest/rM4f_lib.sh
stopped || { echo "STAGE NOT STOPPED"; exit 1; }
n=${1:-11}; tag=${TAG:-before}
enter "$n 1"; echo "no waves: $(run no_waves.cs | cut -c1-80)"
guns 6 0
echo "  kill: $(run kill_all.cs | cut -c1-80)"; spawn Cragback 4 4
set -- $(gatepos); gx=$2; gz=$3
for i in 1 2 3 4 5 6; do step 90; aimshot fx_${tag}_cragback_$i 1920 1080 $gx $gz ${SIZE:-5}; done
spawn CrystalWarlord 1 5
for i in 1 2 3 4 5 6 7 8; do step 120; aimshot fx_${tag}_warlord_$i 1920 1080 $gx $gz ${SIZE:-5}; done
leave

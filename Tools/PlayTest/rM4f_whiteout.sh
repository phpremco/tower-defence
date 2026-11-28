# S5 round M4f: Ironback Pass under a squall from wave 1 (a run-time copy of the level): an overview and crops of the
# long ice lake and the frozen fall. TAG names the set. From the stage: TAG=before bash Tools/PlayTest/rM4f_whiteout.sh
cd "$(dirname "$0")/../.." || exit 1
. Tools/PlayTest/rM4f_lib.sh
stopped || { echo "STAGE NOT STOPPED"; exit 1; }
tag=${TAG:-before}
enter "11 1 whiteout 1 3"
for i in 1 2 3 4 5 6; do step 60; done
echo "  fog: $(run rM4f_fog.cs | cut -c1-700)"
echo "  $(run rM4e_uncull.cs | cut -c1-80)"; step 2
shot whiteout_${tag}_play 1920 1080 ui
aimshot whiteout_${tag}_overview 1920 1080 0 0 13.5
marks="$(run rM4_marks.cs | sed 's/.*"result": "//')"; echo "  marks: $marks"
echo "$marks" | tr ';' '\n' | while read -r name x z; do [ "$name" = landmark ] && aimshot whiteout_${tag}_fall 1920 1080 $x $z 5; done
for p in ${LAKES:-}; do aimshot whiteout_${tag}_lake_${p%%,*} 1920 1080 $(echo $p | tr ',' ' ') 5; done
leave

# S5 round M7b-4: a real wave with its Roller stampede, the waves before it skipped and cleared; every Roller is logged, with
# stills near the nest once the pack is out. From the stage (TD_STAGE_GRAPHICS=1):
#   NODE=17 TOWAVE=33 [NEST=0] [NAME=c118_w33] bash Tools/PlayTest/rM7b4_stampede.sh
export OUT=${OUT:-Logs/rM7b4}
set --
. "$(dirname "$0")/rM4e_stills.sh"
mkdir -p Logs/rM7b4
NAME=${NAME:-n${NODE}_w${TOWAVE}}
rollers() { echo "$1" > Tools/PlayTest/rM7b4_rollers_arg.txt; run rM7b4_rollers.cs | sed 's/.*"result": "//'; }
skiptalk() { local t; for t in 1 2 3; do run r16_dialogue_skip.cs > /dev/null; step 4; done; }
wave() { run rM7a_wave.cs | grep -o '[0-9]*$'; }
enter "${NODE:-17} ${DIFF:-1}"
echo "head: $(rollers head)"
for i in $(seq 1 80); do w="$(wave)"; [ "${w:-0}" -ge $((TOWAVE - 1)) ] && break; sk="$(run skip_wave.cs | sed 's/.*"result": "//')"; echo "  skip $i: was wave $w, now $sk"; step 6; run r16_dialogue_skip.cs > /dev/null; run kill_all.cs > /dev/null; done
echo "origins: $(run rM7b4_origins.cs | sed 's/.*"result": "//')"
skiptalk; run kill_all.cs > /dev/null; step 30; run kill_all.cs > /dev/null
echo "skips $i, wave $(wave); start: $(run skip_wave.cs | sed 's/.*"result": "//')"
skiptalk; run rM4e_uncull.cs > /dev/null
first=""
for i in $(seq 1 ${CHUNKS:-60}); do
  s="$(rollers 30)"; run r16_dialogue_skip.cs > /dev/null
  echo "$i: $s"
  n="$(echo "$s" | sed -n 's/.*rollers \([0-9]*\) at.*/\1/p')"
  set -- $(echo "$s" | sed -n 's/.* at \([-0-9.]* [-0-9.]*\) of.*/\1/p')
  if [ "${n:-0}" -ge 3 ]; then
    [ -z "$first" ] && first=$i
    k=$((i - first)); [ $k -le 8 ] && { run rM4e_uncull.cs > /dev/null; aimshot ${NAME}_close$k 1280 720 ${1:-0} ${2:-0} 4.5; aimshot ${NAME}_play$k 1920 1080 ${1:-0} ${2:-0} 9; }
    [ $k -ge 10 ] && break
  fi
done
[ -z "$first" ] && echo "NO PACK SEEN"
cp Logs/rM7b4/rollers.txt "Logs/rM7b4/rollers_$NAME.txt"
leave

# S5 round M7a: a late wave of Whistling-to-Verdigris kind coated with acid (NODE, default 19; TOWAVE, default 36), and level 18's fall twice.
export OUT=${OUT:-Logs/rM7a/acid}
what=${1:-acid}; set --
. "$(dirname "$0")/rM4e_stills.sh"
if [ "$what" = acid ]; then
  enter "${NODE:-19} 1"
  for i in $(seq 1 60); do w="$(run rM7a_wave.cs | grep -o '[0-9]*$')"; [ "${w:-0}" -ge ${TOWAVE:-36} ] && break; run skip_wave.cs > /dev/null; step 10; done
  echo "wave $w"; for i in 1 2 3 4; do step 60; done
  for i in 1 2 3 4; do echo "$(run rM7a_coat.cs)"; step 15; done
  seen="$(run rM7a_coat.cs)"; echo "$seen"; set -- $(echo "$seen" | sed 's/.* at //')
  run rM4e_uncull.cs > /dev/null; step 2
  aimshot acid_${NODE:-19} 1920 1080 $1 $2 5
  aimshot acid_${NODE:-19}_play 1920 1080 $1 $2 7.5
  leave
fi
if [ "$what" = fall ]; then
  enter "17 1"; echo "no waves: $(run no_waves.cs | cut -c1-80)"; for i in 1 2 3; do step 60; done
  run rM4e_uncull.cs > /dev/null; step 2
  aimshot lava_t0 1920 1080 5.5 5 3.6
  for i in 1 2; do step 50; done
  aimshot lava_t3 1920 1080 5.5 5 3.6
  leave
fi

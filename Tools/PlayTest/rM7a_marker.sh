# S5 round M7a: the crack of Kestrel Drop's north span as a player meets it (HUD on): the kick, the dust and the marker.
export OUT=${OUT:-Logs/rM7a/marker}
set --
. "$(dirname "$0")/rM4e_stills.sh"
enter "18 1"
for i in $(seq 1 60); do w="$(run rM7a_wave.cs | grep -o '[0-9]*$')"; [ "${w:-0}" -ge 26 ] && break; run skip_wave.cs > /dev/null; step 6; run kill_all.cs > /dev/null; done; step 60
u eval --code 'UnityEngine.Camera.main.aspect = 16f / 9f; return 1;' --result-only > /dev/null; step 4
run skip_wave.cs; step 14; shot marker_hud 1920 1080 ui
run rM4e_uncull.cs > /dev/null; aimshot marker_north 1920 1080 13.5 11 5
step 30; shot marker_hud2 1920 1080 ui
run rM4e_uncull.cs > /dev/null; aimshot span_south 1920 1080 13.5 -11 4
leave

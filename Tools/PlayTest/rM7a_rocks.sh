# S5 round M7a: close stills of the four burrow rocks of Drillhead Prime (waves off), and the span's crack marker.
export OUT=${OUT:-Logs/rM7a/rocks}
set --
. "$(dirname "$0")/rM4e_stills.sh"
enter "19 1"; echo "no waves: $(run no_waves.cs | cut -c1-80)"; step 60
run rM4e_uncull.cs > /dev/null; step 2
aimshot rock0 1280 720 -11.9 -6.3 3.4; aimshot rock1 1280 720 -18.2 10.7 3.4; aimshot rock2 1280 720 -6.1 13.3 3.4; aimshot rock3 1280 720 13.1 -2.4 3.4
aimshot rocks_wide 1920 1080 0 0 13.5
leave

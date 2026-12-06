# S5 round M7b-1: close stills of the four burrow rocks of Drillhead Prime (waves off); then the cameo on every frame.
export OUT=${OUT:-Logs/rM7b1/rocks}
set --
. "$(dirname "$0")/rM4e_stills.sh"
enter "19 1"; echo "no waves: $(run no_waves.cs | cut -c1-80)"; step 60
run rM4e_uncull.cs > /dev/null; step 2
aimshot rock0 1280 720 -18.75 -2.8 4.5; aimshot rock1 1280 720 -16.5 2.6 4.5; aimshot rock2 1280 720 -12.4 11.4 4.5; aimshot rock3 1280 720 16.4 4.7 4.5
aimshot rocks_wide 1920 1080 0 0 13.5
echo off > Tools/PlayTest/rM3_animate_arg.txt; run rM3_animate.cs > /dev/null
echo "cameo: $(run rM7b1_cameo.cs | cut -c1-200)"
leave

# S5 round M6b: enter Kestrel Drop and probe the spans' warning pools (rM6b_warnprobe.cs).
export OUT=${OUT:-Logs/rM6b}
set --
. "$(dirname "$0")/rM4e_stills.sh"
enter "18 1"
echo "  $(run rM6b_warnprobe.cs)"
leave

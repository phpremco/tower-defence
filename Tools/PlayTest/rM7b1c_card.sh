# S5 round M7b-1c: the harvest drone's card with its description, at 1080p and 720p. Cards count from the left (CARD=1).
export OUT=${OUT:-Logs/rM7b1c}
set --
. "$(dirname "$0")/rM4e_stills.sh"
enter "19 1" > /dev/null
run no_waves.cs > /dev/null; step 10
run base_menu.cs; step 30
for k in ${CARD:-0 1 2}; do
  echo "select $k" > Tools/PlayTest/r60_card_arg.txt; run r60_drone_card.cs; step 10
  echo "state" > Tools/PlayTest/r60_card_arg.txt; s="$(run r60_drone_card.cs)"; echo "$s" | cut -c1-900
  case "$s" in *"smaller loads"*) shot card_1080 1920 1080 ui; shot card_720 1280 720 ui; break;; esac
done
leave

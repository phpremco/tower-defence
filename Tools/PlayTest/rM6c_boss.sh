# rM6c: the Gravemaw's entrance on Drillhead Prime, watched. arg1: guns to build first (rM4e_towers count), arg2: polls

export OUT=Logs/rM6c
set -- "$1" "$2"
G=$1; P=$2
set --
. Tools/PlayTest/rM4e_stills.sh
enter "19 1"
echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
if [ "$G" -gt 0 ]; then echo "  wall: $(run rM6c_wall.cs | cut -c1-300)"; fi
echo "Gravemaw" > Tools/PlayTest/enemy_arg.txt; echo "spawn: $(run spawn_enemy.cs)"
echo "plan: $(run rM6c_plan.cs)"
for i in $(seq 1 $P); do step 25; echo "  $i: $(run r14_boss.cs)"; done
leave

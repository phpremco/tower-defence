# S5 round M7a: one level entered with the waves off, the given eval files run, left again. Args: node file...
export OUT=${OUT:-Logs/rM7a}
node=$1; shift; files="$*"; set --
. "$(dirname "$0")/rM4e_stills.sh"
enter "$node 1"; echo "no waves: $(run no_waves.cs | cut -c1-120)"; step 30
for f in $files; do echo "$f: $(run $f)"; done
leave

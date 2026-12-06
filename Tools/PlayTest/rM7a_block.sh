# S5 round M7a: what stands at the top edge of the fall's first stills (a grey block), and the view of it at play zoom and zoomed out.
export OUT=${OUT:-Logs/rM7a/block}
set --
. "$(dirname "$0")/rM4e_stills.sh"
enter "18 1"; echo "no waves: $(run no_waves.cs | cut -c1-60)"; step 60
run rM4e_uncull.cs > /dev/null; step 2
for p in "1530 160" "1500 130" "1600 190"; do echo "13.5 11 9.455 $p 1920 1080" > Tools/PlayTest/rM7a_under_arg.txt; echo "at $p: $(run rM7a_under.cs | cut -c1-900)"; done
echo "25.7 17.5 9" > Tools/PlayTest/rM7a_near_arg.txt; echo "near: $(run rM7a_near.cs)"
aimshot block_as_then 1920 1080 13.5 11 9.455
u eval --code 'UnityEngine.Camera.main.aspect = 16f / 9f; return 1;' --result-only > /dev/null; step 4
shot block_hud 1920 1080 ui
u eval --code 'var p = UnityEngine.Object.FindAnyObjectByType<Game.Levels.CameraPanZoom>(); p.SetView(new UnityEngine.Vector3(13.5f, 0f, 11f), p.PlayZoom); return p.PlayZoom + " " + UnityEngine.Camera.main.orthographicSize;' --result-only | grep result; step 3
shot block_corner 1920 1080 ui
u eval --code 'var p = UnityEngine.Object.FindAnyObjectByType<Game.Levels.CameraPanZoom>(); p.SetView(new UnityEngine.Vector3(13.5f, 0f, 11f), 1f); return "" + UnityEngine.Camera.main.orthographicSize;' --result-only | grep result; step 3
shot block_out 1920 1080 ui
leave

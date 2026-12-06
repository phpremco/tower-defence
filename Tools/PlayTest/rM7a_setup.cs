// S5 round M7a: the player mid-game before the moment: speed two steps up, a gun held for building, the view moved.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var time = UnityEngine.Object.FindAnyObjectByType<Game.Levels.TimeController>();
// Speed as asked (rM7a_speed_arg.txt, 2 without it), and a 16:9 picture whatever the headless Game view is (the rig fits itself to it).
float wanted = System.IO.File.Exists("Tools/PlayTest/rM7a_speed_arg.txt") ? float.Parse(System.IO.File.ReadAllText("Tools/PlayTest/rM7a_speed_arg.txt")) : 2f;
for (int i = 0; i < 4 && UnityEngine.Mathf.Abs(UnityEngine.Time.timeScale - wanted) > 0.1f; i++) time.CycleSpeed();
UnityEngine.Camera.main.aspect = 16f / 9f;
c.Focus.ActiveChanged += on => System.IO.File.AppendAllText("Logs/rM7a/active.txt", (on ? "on " : "off ") + UnityEngine.Time.realtimeSinceStartup.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " ");
c.SelectedTower = c.AvailableTowers[0];
c.Mode = Game.Levels.PlacementMode.Placing;
c.Changed.Raise();
var pan = UnityEngine.Object.FindAnyObjectByType<Game.Levels.CameraPanZoom>();
pan.SetView(new UnityEngine.Vector3(7.25f, 0f, -4.5f), 1.63f);
return "set, speed " + UnityEngine.Time.timeScale;

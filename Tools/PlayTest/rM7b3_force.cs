// S5 round M7b-3: sets up a burrow that comes due on a gate. Arg file rM7b1_force_arg.txt:
// "due <offered 0|1>": two thresholds fired, the bar at 20 %, and (1) a window offered after an ordinary burrow, untouched;
// "fall": the gate it stands on falls; "strike": a blast on it under the ground; "burrows": what it has done so far.
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
string[] arg = System.IO.File.ReadAllText("Tools/PlayTest/rM7b1_force_arg.txt").Trim().Split(' ');
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var brain = UnityEngine.Object.FindAnyObjectByType<Game.Bosses.ContinentBossBrain>();
if (brain == null) return "no boss";
var enemy = brain.GetComponent<Game.Enemies.Enemy>();
if (arg[0] == "strike") { enemy.TakeDamageFrom(1f, null, true); return "struck at " + c.Level.Grid.WorldToCell(enemy.Position) + " state " + brain.State; }
if (arg[0] == "burrows") return "burrows " + brain.Burrows + " climbs " + brain.Climbs + " state " + brain.State;
if (arg[0] == "fall")
{
    for (int s = 0; s < c.Structures.Count; s++)
        if (c.Structures[s] is Game.Towers.Tower t && t.Definition.BlocksGroundEnemies && (t.Position - enemy.Position).magnitude < 3f) { t.TakeDamage(1e6f); return "fell: gate at " + c.Level.Grid.WorldToCell(t.Position) + " alive " + t.IsAlive + " state " + brain.State; }
    return "no gate near";
}
var signature = (Game.Bosses.BurrowSignature)brain.Signature;
var burrows = (Game.Bosses.ThresholdTracker)signature.GetType().GetField("_burrows", flags).GetValue(signature);
while (burrows.Passed < 2) burrows.TryCross(0f);
if (arg[1] == "1") ((Game.Bosses.BurrowWindows)signature.GetType().GetField("_windows", flags).GetValue(signature)).Opened(true);
enemy.Health.LowerTo(enemy.Health.Max * 0.3f, 0f);
return "fired " + burrows.Passed + " due " + burrows.IsDue(enemy.Health.BarFraction) + " bar " + enemy.Health.BarFraction + " break " + signature.Window.Break + " state " + brain.State;

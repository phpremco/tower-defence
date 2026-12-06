// S5 round M7b-1c: every creature on the field with the boss, to Logs/rM7b1c_called.txt, on every fifth frame. Arg file
// rM7b1c_called_arg.txt: "<frames> [drive]" ("drive": a quarter of the bar off after 45 frames on the road, as rM7b1_log.cs,
// so that it burrows and its crack minions come), or "seed" first. Analysed by rM7b1c_called.py. A creature is named by its
// object and the frame it was first seen; pooled objects come back as a new creature. Cells, not world units.
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/rM7b1c_called_arg.txt").Trim().Split(' ');
var ic = System.Globalization.CultureInfo.InvariantCulture;
string path = "Logs/rM7b1c_called.txt", statePath = "Logs/rM7b1c_state.txt";
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var level = c.Level;
var half = level.WorldSize * 0.5f;
System.Func<UnityEngine.Vector3, string> cell = p => ((p.x + half.x) / level.CellSize - 0.5f).ToString("0.00", ic) + " " + ((p.z + half.y) / level.CellSize - 0.5f).ToString("0.00", ic);
if (a[0] == "seed")
{
    UnityEngine.Random.InitState(7);
    var head = new System.Text.StringBuilder("LEVEL " + level.name + "\n");
    for (int i = 0; i < level.Paths.Length; i++) if (!level.Paths[i].Flying) { head.Append("ROAD " + i); foreach (var p in level.Road.Route(i)) head.Append(" " + cell(p)); head.Append("\n"); }
    foreach (var g in level.Blockades) head.Append("GATE " + cell(level.Road.CentreOf(g.Cell)) + "\n");
    System.IO.File.WriteAllText(path, head.ToString());
    System.IO.File.WriteAllText(statePath, "0 0");
    return "seeded";
}
const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var controller = UnityEngine.Object.FindAnyObjectByType<Game.Levels.LevelController>();
var spawner = (Game.Levels.EnemySpawner)typeof(Game.Levels.LevelController).GetField("_spawner", flags).GetValue(controller);
bool rage = a.Length > 1 && a[1] == "rage";
bool drive = rage || (a.Length > 1 && a[1] == "drive");
string[] kept = System.IO.File.ReadAllText(statePath).Split(' ');
int road = int.Parse(kept[0]), frame = int.Parse(kept[1]);
int frames = int.Parse(a[0]);
var lines = new System.Collections.Generic.List<string>();
UnityEditor.EditorApplication.isPaused = true;
string last = "";
for (int i = 0; i < frames; i++)
{
    UnityEditor.EditorApplication.Step();
    frame++;
    Game.Bosses.ContinentBossBrain brain = null;
    foreach (var e in spawner.Living) { var b = e.GetComponent<Game.Bosses.ContinentBossBrain>(); if (b != null && e.IsAlive && e.Definition.IsBoss) { brain = b; break; } }
    Game.Enemies.Enemy boss = brain != null ? brain.GetComponent<Game.Enemies.Enemy>() : null;
    if (rage && brain != null && brain.Signature is Game.Bosses.BurrowSignature) typeof(Game.Bosses.BurrowSignature).GetField("_enraged", flags).SetValue(brain.Signature, true);
    road = brain != null && brain.State == "Road" ? road + 1 : 0;
    if (drive && boss != null && road == 45 && boss.Health.BarFraction > 0.2f) boss.Health.TakeDamage((boss.Health.Max + boss.Health.ArmorMax) * 0.25f, 1f);
    if (frame % 5 != 0) continue;
    double gates = 0, home = 0;
    for (int s = 0; s < c.Structures.Count; s++) if (c.Structures[s].IsBase) home = ((Game.Levels.BaseStructure)c.Structures[s]).HealthFraction * 100; else if (c.Structures[s] is Game.Towers.Tower t && t.Definition.BlocksGroundEnemies) gates += t.Health.Current;
    last = brain != null ? brain.State + " " + cell(boss.Position) : "gone 0 0";
    lines.Add("F " + frame + " t " + UnityEngine.Time.time.ToString("0.00", ic) + " base " + home.ToString("0.0", ic) + " gates " + gates.ToString("0.0", ic) + " boss " + last + " prog " + (boss != null ? boss.PathProgress.ToString("0.0", ic) : "0") + " directed " + (boss != null && boss.IsDirected) + " bar " + (boss != null ? boss.Health.BarFraction.ToString("0.000", ic) : "0"));
    foreach (var e in spawner.Living)
    {
        if (e == boss || !e.IsAlive) continue;
        var route = e.RemainingRoute();
        lines.Add("C " + frame + " " + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(e) + " " + e.Definition.name + " " + cell(e.Position) + " road " + (level.Road.IsRoad(level.Grid.WorldToCell(e.Position)) ? 1 : 0) + " prog " + e.PathProgress.ToString("0.0", ic) + " left " + e.DistanceToGoal.ToString("0.0", ic) + " next " + cell(route.Length > 1 ? route[1] : route[0]) + " fly " + (e.Definition.Flies ? 1 : 0));
    }
}
System.IO.File.AppendAllLines(path, lines);
System.IO.File.WriteAllText(statePath, road + " " + frame);
return frame + " " + last + " creatures " + spawner.Alive;

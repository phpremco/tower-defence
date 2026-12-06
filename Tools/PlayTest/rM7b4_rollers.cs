// S5 round M7b-4: steps the paused editor and logs every living Roller on every second frame to Logs/rM7b4/rollers.txt: its
// cell, whether that cell is road, its share of the road, and the point it makes for. Also says which nest it came out of
// (the first position seen) and how many gates stand. Arg file rM7b4_rollers_arg.txt: "<frames>" or "head" (the level's
// nests with the join cell the code gives, and its gates).
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/rM7b4_rollers_arg.txt").Trim().Split(' ');
var ic = System.Globalization.CultureInfo.InvariantCulture;
string path = "Logs/rM7b4/rollers.txt";
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var level = c.Level;
var half = level.WorldSize * 0.5f;
System.Func<UnityEngine.Vector3, string> cell = p => ((p.x + half.x) / level.CellSize - 0.5f).ToString("0.0", ic) + " " + ((p.z + half.y) / level.CellSize - 0.5f).ToString("0.0", ic);
System.Func<UnityEngine.Vector3, float> share = p =>
{
    var key = level.Grid.WorldToCell(p);
    if (!Game.Levels.OffRoadRoute.TryProgress(level.Road, key, out int pathIndex, out float at)) return -1f;
    var route = level.Road.Route(pathIndex);
    float all = 0f;
    for (int i = 1; i < route.Length; i++) all += UnityEngine.Vector3.Distance(route[i - 1], route[i]);
    return at / all;
};
if (a[0] == "head")
{
    var head = new System.Text.StringBuilder("LEVEL " + level.name + "\n");
    for (int n = 0; n < level.Nests.Length; n++)
    {
        var from = level.Grid.CellToWorld(level.Nests[n].Cell);
        var join = Game.Levels.OffRoadRoute.NearestRoadCell(level, from);
        head.Append("NEST " + n + " cell " + level.Nests[n].Cell + " world " + from.x.ToString("0.0", ic) + " " + from.z.ToString("0.0", ic) + " joins by the code at " + join + " share " + share(level.Road.CentreOf(join)).ToString("0.000", ic) + " road " + level.Road.PathOf(join) + "\n");
    }
    foreach (var g in level.Blockades) head.Append("GATE " + g.Cell + " share " + share(level.Road.CentreOf(g.Cell)).ToString("0.000", ic) + " road " + level.Road.PathOf(g.Cell) + "\n");
    System.IO.File.WriteAllText(path, head.ToString());
    return head.ToString().Replace("\n", "; ");
}
const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var controller = UnityEngine.Object.FindAnyObjectByType<Game.Levels.LevelController>();
var spawner = (Game.Levels.EnemySpawner)typeof(Game.Levels.LevelController).GetField("_spawner", flags).GetValue(controller);
int frames = int.Parse(a[0]);
var lines = new System.Collections.Generic.List<string>();
UnityEditor.EditorApplication.isPaused = true;
int rollers = 0;
UnityEngine.Vector3 middle = UnityEngine.Vector3.zero;
for (int i = 0; i < frames; i++)
{
    UnityEditor.EditorApplication.Step();
    if (i % 2 == 1) continue;
    int gates = 0;
    for (int s = 0; s < c.Structures.Count; s++) if (c.Structures[s] is Game.Towers.Tower t && t.Definition.BlocksGroundEnemies && t.Health.Current > 0f) gates++;
    rollers = 0;
    middle = UnityEngine.Vector3.zero;
    foreach (var e in spawner.Living)
    {
        if (!e.IsAlive || e.Definition.name != "Roller") continue;
        rollers++;
        middle += e.Position;
        lines.Add("R " + UnityEngine.Time.frameCount + " t " + UnityEngine.Time.time.ToString("0.00", ic) + " wave " + c.WaveNumber + " id " + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(e) + " at " + cell(e.Position) + " road " + (level.Road.IsRoad(level.Grid.WorldToCell(e.Position)) ? 1 : 0) + " share " + share(e.Position).ToString("0.000", ic) + " prog " + e.PathProgress.ToString("0.0", ic) + " gates " + gates);
    }
    if (rollers > 0) middle /= rollers;
}
System.IO.File.AppendAllLines(path, lines);
return "wave " + c.WaveNumber + " rollers " + rollers + " at " + middle.x.ToString("0.0", ic) + " " + middle.z.ToString("0.0", ic) + " of " + spawner.Alive;

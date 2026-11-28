// Round 88i: the forward-defence numbers of a level, read from its asset. Tools/PlayTest/r88i_probe_arg.txt: the level
// asset name (Level_C1_03). Prints the road lengths, every gate as a share of its own road, the junction, the build
// cells within a ground gun's reach (4 cells) of the last 18 % of the main road and of the same count of cells on the
// other roads (the emergency spots), and the build cells within reach of each gate.
string name = System.IO.File.ReadAllText("Tools/PlayTest/r88i_probe_arg.txt").Trim();
var level = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.LevelDefinition>("Assets/_Project/Data/Levels/" + name + ".asset");
if (level == null) return "no level " + name;
var sb = new System.Text.StringBuilder();
var errors = new System.Collections.Generic.List<string>();
Game.Levels.LevelValidator.Validate(level, errors);
sb.Append(name).Append(": validator errors ").Append(errors.Count).Append(errors.Count > 0 ? " (" + string.Join(" / ", errors) + ")" : "").Append(" | ");
var build = new Game.Levels.BuildGrid(level);
var walks = new System.Collections.Generic.List<System.Collections.Generic.List<UnityEngine.Vector2Int>>();
var names = new System.Collections.Generic.List<string>();
foreach (Game.Levels.EnemyPath path in level.Paths)
{
    if (path.Flying) continue;
    var walk = new System.Collections.Generic.List<UnityEngine.Vector2Int> { path.Waypoints[0] };
    for (int i = 1; i < path.Waypoints.Length; i++)
    {
        UnityEngine.Vector2Int from = path.Waypoints[i - 1], to = path.Waypoints[i];
        int steps = UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(to.x - from.x), UnityEngine.Mathf.Abs(to.y - from.y));
        for (int s = 1; s <= steps; s++) walk.Add(new UnityEngine.Vector2Int(from.x + (to.x - from.x) * s / steps, from.y + (to.y - from.y) * s / steps));
    }
    walks.Add(walk);
    names.Add(path.Name);
    sb.Append(path.Name).Append(' ').Append(walk.Count - 1).Append(" cells; ");
}
if (walks.Count > 1)
{
    int join = walks[1].FindIndex(c => walks[0].Contains(c));
    int onMain = walks[0].IndexOf(walks[1][join]);
    sb.Append("junction ").Append(walks[1][join]).Append(" at ").Append((100f * onMain / (walks[0].Count - 1)).ToString("0")).Append(" % of the main road, ").Append((100f * join / (walks[1].Count - 1)).ToString("0")).Append(" % of the second, ").Append(walks[0].Count - 1 - onMain).Append(" cells before the base; ");
}
sb.Append("| gates: ");
foreach (Game.Levels.BlockadeSpot spot in level.Blockades)
{
    int road = walks[0].Contains(spot.Cell) ? 0 : 1;
    int index = walks[road].IndexOf(spot.Cell);
    int plots = 0;
    for (int x = 0; x < level.GridSize.x; x++)
        for (int y = 0; y < level.GridSize.y; y++)
        {
            var cell = new UnityEngine.Vector2Int(x, y);
            if (build.CanBuild(cell) && (cell - spot.Cell).sqrMagnitude <= 16) plots++;
        }
    sb.Append(spot.Cell).Append(' ').Append(names[road]).Append(' ').Append((100f * index / (walks[road].Count - 1)).ToString("0")).Append(" %, ").Append(walks[road].Count - 1 - index).Append(" cells before the base, ").Append(plots).Append(" build cells within 4; ");
}
int approach = UnityEngine.Mathf.RoundToInt(0.18f * (walks[0].Count - 1));
var near = new System.Collections.Generic.List<UnityEngine.Vector2Int>();
var roadCells = new System.Collections.Generic.HashSet<UnityEngine.Vector2Int>();
foreach (var walk in walks)
    for (int i = UnityEngine.Mathf.Max(0, walk.Count - 1 - approach); i < walk.Count; i++)
        foreach (UnityEngine.Vector2Int c in level.Road.Rung(walk[i])) roadCells.Add(c);
int total = 0;
for (int x = 0; x < level.GridSize.x; x++)
    for (int y = 0; y < level.GridSize.y; y++)
    {
        var cell = new UnityEngine.Vector2Int(x, y);
        if (!build.CanBuild(cell)) continue;
        total++;
        foreach (UnityEngine.Vector2Int r in roadCells)
            if ((r - cell).sqrMagnitude <= 16) { near.Add(cell); break; }
    }
sb.Append("| approach = last ").Append(approach).Append(" cells; build cells within 4 of it: ").Append(near.Count).Append(" (").Append(string.Join(" ", near)).Append("); build cells on the map ").Append(total);
sb.Append("; cleared ").Append(level.ClearedCells.Length).Append(", blocked ").Append(level.BlockedCells.Length).Append(", mines ").Append(string.Join(" ", level.MineCells));
UnityEngine.Debug.Log(sb.ToString());
return sb.ToString();

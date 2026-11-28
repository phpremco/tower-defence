// Round 88l: the forward-defence numbers of every campaign level, one line a level: per ground road its length, its
// gates as shares of the walk to the base and the build cells within 4 cells of the group (the kill zone as built);
// where a second road joins; the second-line cells; build and cleared cells.
var sb = new System.Text.StringBuilder();
foreach (string guid in UnityEditor.AssetDatabase.FindAssets("Level_C1_ t:LevelDefinition", new[] { "Assets/_Project/Data/Levels" }))
{
    var level = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.LevelDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
    var build = new Game.Levels.BuildGrid(level);
    var walks = new System.Collections.Generic.List<System.Collections.Generic.List<UnityEngine.Vector2Int>>();
    foreach (Game.Levels.EnemyPath p in level.Paths)
    {
        if (p.Flying) continue;
        var walk = new System.Collections.Generic.List<UnityEngine.Vector2Int>();
        for (int i = 0; i + 1 < p.Waypoints.Length; i++)
        {
            UnityEngine.Vector2Int a = p.Waypoints[i], b = p.Waypoints[i + 1];
            var step = new UnityEngine.Vector2Int(System.Math.Sign(b.x - a.x), System.Math.Sign(b.y - a.y));
            for (UnityEngine.Vector2Int c = a; c != b; c += step) walk.Add(c);
        }
        walk.Add(p.Waypoints[p.Waypoints.Length - 1]);
        walks.Add(walk);
    }
    sb.Append(level.name).Append(':');
    for (int r = 0; r < walks.Count; r++)
    {
        var group = new System.Collections.Generic.List<UnityEngine.Vector2Int>();
        sb.Append(r == 0 ? " road " : " second road ").Append(walks[r].Count - 1).Append(" cells, gates");
        foreach (Game.Levels.BlockadeSpot spot in level.Blockades)
        {
            int index = walks[r].IndexOf(spot.Cell);
            if (index < 0 || (r > 0 && walks[0].Contains(spot.Cell))) continue;
            group.Add(spot.Cell);
            sb.Append(' ').Append((100f * index / (walks[r].Count - 1)).ToString("0")).Append('%');
        }
        int zone = 0;
        for (int x = 0; x < level.GridSize.x; x++)
            for (int y = 0; y < level.GridSize.y; y++)
            {
                var cell = new UnityEngine.Vector2Int(x, y);
                if (build.CanBuild(cell) && group.Exists(g => (g - cell).sqrMagnitude <= 16)) zone++;
            }
        sb.Append(", kill zone ").Append(zone).Append(" build cells;");
        if (r > 0)
        {
            int join = walks[0].IndexOf(walks[r].Find(c => walks[0].Contains(c)));
            sb.Append(" joins at ").Append((100f * join / (walks[0].Count - 1)).ToString("0")).Append("% of the road, ").Append(walks[0].Count - 1 - join).Append(" cells before the base;");
        }
    }
    int buildCells = 0;
    for (int x = 0; x < level.GridSize.x; x++) for (int y = 0; y < level.GridSize.y; y++) if (build.CanBuild(new UnityEngine.Vector2Int(x, y))) buildCells++;
    sb.Append(" second line ").Append(level.SecondLineCells.Length).Append(", build ").Append(buildCells).Append(", cleared ").Append(level.ClearedCells.Length).Append(" | ");
}
return sb.ToString();

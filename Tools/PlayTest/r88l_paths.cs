// Round 88l: every campaign level's roads as corner cells, its gates, nests and second-line cells, one line a level.
var sb = new System.Text.StringBuilder();
foreach (string guid in UnityEditor.AssetDatabase.FindAssets("Level_C1_ t:LevelDefinition", new[] { "Assets/_Project/Data/Levels" }))
{
    var level = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.LevelDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
    sb.Append(level.name).Append(':');
    foreach (Game.Levels.EnemyPath p in level.Paths) sb.Append(p.Flying ? " air[" : " road[").Append(string.Join("", p.Waypoints)).Append(']');
    sb.Append(" gates");
    foreach (Game.Levels.BlockadeSpot spot in level.Blockades) sb.Append(spot.Cell);
    sb.Append(" nests");
    foreach (var nest in level.Nests) sb.Append(nest.Cell);
    sb.Append(" second ").Append(level.SecondLineCells.Length).Append(" | ");
}
return sb.ToString();

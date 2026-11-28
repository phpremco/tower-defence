// Round 88k: every wave of a level per difficulty, per species the creatures on the main road / every other road
// ("Cragback 1/5"), with the wave's health multiplier and the boss scale. Tools/PlayTest/r88i_probe_arg.txt: the level asset name.
string name = System.IO.File.ReadAllText("Tools/PlayTest/r88i_probe_arg.txt").Trim();
var level = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.LevelDefinition>("Assets/_Project/Data/Levels/" + name + ".asset");
var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.CampaignCatalog>("Assets/_Project/Data/Levels/CampaignCatalog.asset");
var sb = new System.Text.StringBuilder();
foreach (var difficulty in catalog.Difficulties)
{
    var waves = level.GetWaves(difficulty);
    for (int i = 0; i < waves.Length; i++)
    {
        sb.Append(difficulty.name).Append(" w").Append(i + 1).Append(" hx").Append(waves[i].HealthMultiplier.ToString("0.000")).Append(waves[i].BossHealthScale != 1f ? " boss x" + (waves[i].HealthMultiplier * waves[i].BossHealthScale).ToString("0.000") : "").Append(waves[i].AirRaid ? " raid" : "").Append(waves[i].LeanPath >= 0 ? " LEAN p" + waves[i].LeanPath : "").Append(':');
        var main = new System.Collections.Generic.SortedDictionary<string, int>();
        var other = new System.Collections.Generic.SortedDictionary<string, int>();
        foreach (var group in waves[i].Groups)
        {
            int count = group.Enemy.IsBoss ? group.Count : UnityEngine.Mathf.Max(1, UnityEngine.Mathf.CeilToInt(group.Count * difficulty.CountMultiplier));
            var into = group.PathIndex == 0 || level.Paths[group.PathIndex].Flying ? main : other;
            string key = group.Enemy.name + (level.Paths[group.PathIndex].Flying ? "(air)" : "");
            into.TryGetValue(key, out int had);
            into[key] = had + count;
            if (!main.ContainsKey(key)) main[key] = 0;
            if (!other.ContainsKey(key)) other[key] = 0;
        }
        foreach (var pair in main) sb.Append(' ').Append(pair.Key).Append(' ').Append(pair.Value).Append('/').Append(other[pair.Key]);
        sb.Append('\n');
    }
}
return sb.ToString();

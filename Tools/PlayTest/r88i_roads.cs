// Round 88i: which road each wave of a level sends its creatures down, per difficulty: "w<n> main/second/air/other"
// counts (other = a nest or an entrance). Tools/PlayTest/r88i_probe_arg.txt: the level asset name.
string name = System.IO.File.ReadAllText("Tools/PlayTest/r88i_probe_arg.txt").Trim();
var level = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.LevelDefinition>("Assets/_Project/Data/Levels/" + name + ".asset");
var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.CampaignCatalog>("Assets/_Project/Data/Levels/CampaignCatalog.asset");
var sb = new System.Text.StringBuilder();
foreach (var difficulty in catalog.Difficulties)
{
    sb.Append(difficulty.name).Append(": ");
    var waves = level.GetWaves(difficulty);
    for (int i = 0; i < waves.Length; i++)
    {
        int main = 0, second = 0, air = 0, other = 0;
        foreach (var group in waves[i].Groups)
        {
            int count = group.Enemy.IsBoss ? group.Count : UnityEngine.Mathf.Max(1, UnityEngine.Mathf.CeilToInt(group.Count * difficulty.CountMultiplier));
            if (group.Source != Game.Levels.SpawnSource.Gate) other += count;
            else if (level.Paths[group.PathIndex].Flying) air += count;
            else if (group.PathIndex == 0) main += count;
            else second += count;
        }
        sb.Append('w').Append(i + 1).Append(' ').Append(main).Append('/').Append(second).Append('/').Append(air).Append('/').Append(other).Append("  ");
    }
    sb.Append(" || ");
}
return sb.ToString();

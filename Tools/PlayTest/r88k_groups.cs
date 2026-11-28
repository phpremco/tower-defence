// Round 88k: the stored groups of chosen waves of a level (enemy x count @ path, delay + stagger), per difficulty.
// Tools/PlayTest/r88i_probe_arg.txt: the level asset name; r88k_groups_arg.txt: the wave numbers, comma separated.
string name = System.IO.File.ReadAllText("Tools/PlayTest/r88i_probe_arg.txt").Trim();
var wanted = new System.Collections.Generic.HashSet<string>(System.IO.File.ReadAllText("Tools/PlayTest/r88k_groups_arg.txt").Trim().Split(','));
var level = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.LevelDefinition>("Assets/_Project/Data/Levels/" + name + ".asset");
var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.CampaignCatalog>("Assets/_Project/Data/Levels/CampaignCatalog.asset");
var sb = new System.Text.StringBuilder();
foreach (var difficulty in catalog.Difficulties)
{
    var waves = level.GetWaves(difficulty);
    for (int i = 0; i < waves.Length; i++)
    {
        if (!wanted.Contains((i + 1).ToString())) continue;
        sb.Append(difficulty.name).Append(" x").Append(difficulty.CountMultiplier.ToString("0.00")).Append(" w").Append(i + 1).Append(": ");
        foreach (var group in waves[i].Groups)
        {
            sb.Append(group.Enemy.name).Append('x').Append(group.Count).Append("@p").Append(group.PathIndex).Append(" d").Append(group.Delay.ToString("0.#")).Append('+').Append(group.Stagger.ToString("0.#")).Append("; ");
        }
        sb.Append('|');
    }
}
return sb.ToString();

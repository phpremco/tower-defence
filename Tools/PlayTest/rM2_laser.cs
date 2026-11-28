// S5 round M2: why Round87Tests.OnASwarmThatOverloadsIt_TheLaserCostsNoMoreThanThePriceRuleAllows is red. The test's
// swarm is the Skitter at its mean health scale over every stored wave of the campaign (StreamDuel.MeanHealthScale).
// Prints that scale per level and per difficulty, and the price cap at the scale of levels 1-6 alone, of 1-10 and of
// each scale in a sweep, so the step where the cap falls under the Laser's price shows. Read-only.
var inv = System.Globalization.CultureInfo.InvariantCulture;
var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.CampaignCatalog>("Assets/_Project/Data/Levels/CampaignCatalog.asset");
var skitter = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Enemies.EnemyDefinition>("Assets/_Project/Data/Enemies/Skitter.asset");
var laser = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>("Assets/_Project/Data/Towers/Laser.asset");
var gun = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>("Assets/_Project/Data/Towers/PulseRifle.asset");
var text = new System.Text.StringBuilder();
System.Func<Game.Levels.DifficultyProfile, int, int, double[]> mean = (difficulty, from, to) =>
{
    double sum = 0.0, heads = 0.0;
    for (int n = from; n <= to && n < catalog.Nodes.Count; n++)
    {
        var level = catalog.Nodes[n].Level;
        if (level == null) continue;
        foreach (var wave in level.GetWaves(difficulty))
        {
            foreach (var group in wave.Groups)
            {
                if (group.Enemy != skitter) continue;
                int count = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.CeilToInt(group.Count * difficulty.CountMultiplier));
                sum += difficulty.HealthMultiplier * level.EnemyHealthScale * wave.HealthMultiplier * count;
                heads += count;
            }
        }
    }
    return new[] { heads > 0.0 ? sum / heads : 0.0, heads };
};
System.Func<float, int, string> cap = (scale, lvl) =>
{
    var swarm = Game.Editor.StreamDuel.Stream.Of(skitter, scale, 1f, 40);
    swarm.Spacing = Game.Editor.StreamDuel.OverloadSpacing(laser, lvl, swarm.Body);
    float lv = Game.Editor.StreamDuel.Dps(laser, lvl, swarm, Game.Editor.StreamDuel.GameStep);
    float gv = Game.Editor.StreamDuel.Dps(gun, lvl, swarm, Game.Editor.StreamDuel.GameStep);
    int c = Game.Editor.BalanceSheet.SpecialistPriceCap(lv, gv, Game.Editor.StreamDuel.Coins(gun, lvl));
    return "body " + swarm.Body.ToString("0.00", inv) + " laser " + lv.ToString("0.0", inv) + " gun " + gv.ToString("0.0", inv) + " cap " + c + " price " + Game.Editor.StreamDuel.Coins(laser, lvl);
};
foreach (var difficulty in catalog.Difficulties)
{
    text.Append(difficulty.name + ": ");
    for (int n = 0; n < catalog.Nodes.Count; n++)
    {
        double[] m = mean(difficulty, n, n);
        if (m[1] > 0) text.Append("L" + (n + 1) + " " + m[0].ToString("0.000", inv) + "x" + m[1].ToString("0", inv) + " ");
    }
    double[] six = mean(difficulty, 0, 5), ten = mean(difficulty, 0, 9), all = mean(difficulty, 0, 99);
    text.Append("| 1-6 " + six[0].ToString("0.000", inv) + " [" + cap((float)six[0], 0) + "] | 1-10 " + ten[0].ToString("0.000", inv) + " [" + cap((float)ten[0], 0) + "] | all " + all[0].ToString("0.000", inv) + "\n");
}
text.Append("sweep L1: ");
for (float s = 0.8f; s <= 2.01f; s += 0.05f) text.Append(s.ToString("0.00", inv) + " -> " + cap(s, 0) + "; ");
System.IO.File.WriteAllText("Logs/rM2/laser.txt", text.ToString());
return text.ToString();

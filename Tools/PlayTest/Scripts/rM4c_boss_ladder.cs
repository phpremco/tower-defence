using System;
using System.Collections.Generic;
using System.Text;
using Game.Balance;
using Game.Editor;
using Game.Levels;

/// <summary>
/// S5 M4c: the stored level bosses of the campaign as WaveFormulaTests reads them, one line per boss: its bar as
/// spawned, its formula bar (with the map's and the level's shares), its floor, and for a level's last boss the bar
/// the ladder compares (a flying boss as a walking one, a split map's as a whole defence's).
/// Run: bash Tools/PlayTest/stage.sh run rM4c_boss_ladder.cs rM4cBossLadder.Run
/// </summary>
public static class rM4cBossLadder
{
    private static readonly string[] Names = { "Easy", "Medium", "Hard", "Psycho" };

    public static string Run()
    {
        BalanceStages.Loaded loaded = BalanceStages.Load(true);
        CampaignModel model = loaded.Model;
        BalanceRules rules = model.Rules;
        var report = new StringBuilder();
        foreach (MapNode node in loaded.Catalog.Nodes)
        {
            if (node.Level == null)
            {
                continue;
            }

            string key = node.Level.name.StartsWith("Level_") ? node.Level.name.Substring(6) : node.Level.name;
            int index = model.IndexOf(key);
            WaveScriptSpec script = WaveScripts.ByKey(key);
            if (index < 0 || script == null)
            {
                continue;
            }

            model.BuildWaves(index, script, out _);
            for (int d = 0; d < loaded.Catalog.Difficulties.Count; d++)
            {
                float front = script.SplitFronts && model.Facts[index].SecondRoad >= 0 ? rules.SplitFrontBossFor(d) : 1f;
                float spawn = model.Difficulties[d].Health * model.Facts[index].HealthScale;
                var met = new BossYardstick();
                WaveDefinition[] waves = node.Level.GetWaves(loaded.Catalog.Difficulties[d]);
                for (int i = 0; i < waves.Length; i++)
                {
                    WaveSpec wave = BalanceLedger.Spec(waves[i], model.Enemies);
                    foreach (GroupSpec group in wave.Groups)
                    {
                        EnemyStats stats = group.Enemy;
                        if (stats == null || !stats.IsBoss || stats.IsContinentBoss)
                        {
                            continue;
                        }

                        bool last = i + 1 == script.Waves;
                        float book = BossYardstick.Bar(stats) * spawn;
                        float bar = book * wave.HealthMultiplier * (wave.BossHealthScale > 0f ? wave.BossHealthScale : 1f);
                        float plain = WaveFormula.BossBar(rules, model.ContinentIndexOf(index), d, WaveFormula.Phase(i + 1, script.Waves), stats.Flies) * front;
                        float share = last ? script.LastBossShareFor(d) : script.EarlyBossShareFor(d);
                        float floor = met.HasMet ? book * met.Multiple(stats, rules.BossOverRegularFor(d)) * (stats.Flies ? rules.FlyingBossShare : 1f) : 0f;
                        float ladder = bar / (stats.Flies ? rules.FlyingBossShare : 1f) / front;
                        report.Append(FormattableString.Invariant($"{key} {Names[d],-6} w{i + 1,-2} {stats.Id,-14} bar {bar,6:0} formula {plain,6:0} x{share:0.##} floor {floor,6:0} front {front:0.##}{(last ? FormattableString.Invariant($" ladder {ladder:0}") : string.Empty)}\n"));
                    }

                    if (!wave.AirRaid)
                    {
                        met.Meet(wave, wave.HealthMultiplier);
                    }
                }
            }
        }

        return report.ToString();
    }
}

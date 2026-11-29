using System;
using System.Collections.Generic;
using System.Text;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using UnityEditor;

/// <summary>
/// S5 M6c: Round83Tests' "a wave's pressure never falls" on one level only (Tools/PlayTest/rM6c_falls_arg.txt:
/// "C1_18"), every fall listed (the test stops at its first), with the ground pressure before and after and the
/// wave's stored groups. Run: bash Tools/PlayTest/stage.sh run rM6c_falls.cs rM6cFalls.Run
/// </summary>
public static class rM6cFalls
{
    private const int Steps = 14;
    private const float Lowest = 0.1f;
    private const float Highest = 10f;
    private const float Rounding = 1e-4f;

    public static string Run()
    {
        // "C1_18" or "C1_18 Lichenhide": with a creature named, its groups are left out of every wave first (in memory).
        string[] args = System.IO.File.ReadAllText("Tools/PlayTest/rM6c_falls_arg.txt").Trim().Split(' ');
        string key = args[0];
        string drop = args.Length > 1 ? args[1] : null;
        BalanceStages.Loaded loaded = BalanceStages.Load(true);
        CampaignModel model = loaded.Model;
        var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");
        int index = model.IndexOf(key);
        var report = new StringBuilder();
        for (int d = 0; d < loaded.Catalog.Difficulties.Count; d++)
        {
            List<WaveSpec> waves = BalanceStages.Waves(model, level, loaded.Catalog.Difficulties[d]);
            LevelInput input = model.InputFor(index, d);
            if (drop != null)
            {
                foreach (WaveSpec wave in waves)
                {
                    wave.Groups.RemoveAll(g => g.Enemy != null && g.Enemy.Id == drop);
                }
            }

            int lensIndex = 0;
            foreach (BalanceRules lens in new[] { model.Rules.HumanTowersOnly(), model.Rules.HumanWithHero() })
            {
                for (int w = 0; w < waves.Count; w++)
                {
                    float stored = waves[w].HealthMultiplier;
                    float before = 0f;
                    for (int step = 0; step <= Steps; step++)
                    {
                        waves[w].HealthMultiplier = stored * Lowest * (float)Math.Pow(Highest / Lowest, step / (double)Steps);
                        WaveLine line = Ledger.Evaluate(input, waves, model.Difficulties[d], lens)[w];
                        if (line.GroundPressure < before - Rounding && step > 1 && waves[w].HealthMultiplier / stored > 0.9f && waves[w].HealthMultiplier / stored < 1.1f)
                        {
                            report.Append($"{key} d{d} lens {lensIndex} wave {w + 1} x{waves[w].HealthMultiplier / stored:0.00} (stored {stored:0.000}, raid {waves[w].AirRaid}): {before:0.0000} -> {line.GroundPressure:0.0000}\n");
                        }

                        before = line.GroundPressure;
                    }

                    waves[w].HealthMultiplier = stored;
                }

                lensIndex++;
            }
        }

        return report.Length == 0 ? key + ": no fall" : report.ToString();
    }
}

using System;
using System.Collections.Generic;
using System.Text;
using Game.Balance;
using Game.Editor;
using Game.Levels;

/// <summary>
/// S5 M5: Round83Tests' walk (a wave's ground pressure never falls as its creatures grow tougher) over the levels named
/// in Tools/PlayTest/rM5_pressure_lab_arg.txt (one key a line), printing every cell that breaks with its series.
/// Run: bash Tools/PlayTest/stage.sh run rM5_pressure_lab.cs rM5PressureLab.Run
/// </summary>
public static class rM5PressureLab
{
    private const int Steps = 24;
    private const float Lowest = 0.25f;
    private const float Highest = 4f;

    public static string Run()
    {
        BalanceStages.Loaded loaded = BalanceStages.Load(true);
        CampaignModel model = loaded.Model;
        var keys = new List<string>(System.IO.File.ReadAllLines("Tools/PlayTest/rM5_pressure_lab_arg.txt"));
        var report = new StringBuilder();
        foreach (MapNode node in loaded.Catalog.Nodes)
        {
            string key = node.Level != null ? node.Level.name.Replace("Level_", string.Empty) : null;
            if (key == null || !keys.Contains(key))
            {
                continue;
            }

            int index = model.IndexOf(key);
            int broken = 0;
            for (int d = 0; d < loaded.Catalog.Difficulties.Count; d++)
            {
                List<WaveSpec> waves = BalanceStages.Waves(model, node.Level, loaded.Catalog.Difficulties[d]);
                LevelInput input = model.InputFor(index, d);
                BalanceRules[] lenses = { model.Rules.HumanTowersOnly(), model.Rules.HumanWithHero() };
                for (int l = 0; l < lenses.Length; l++)
                {
                    for (int w = 0; w < waves.Count; w++)
                    {
                        float stored = waves[w].HealthMultiplier;
                        float before = 0f;
                        var series = new StringBuilder();
                        bool fell = false;
                        for (int step = 0; step <= Steps; step++)
                        {
                            waves[w].HealthMultiplier = stored * Lowest * (float)Math.Pow(Highest / Lowest, step / (double)Steps);
                            WaveLine line = Ledger.Evaluate(input, waves, model.Difficulties[d], lenses[l])[w];
                            fell |= line.GroundPressure < before - 1e-4f;
                            series.Append(FormattableString.Invariant($" {line.GroundPressure:0.00}"));
                            before = line.GroundPressure;
                        }

                        waves[w].HealthMultiplier = stored;
                        if (fell)
                        {
                            broken++;
                            if (broken <= 6)
                            {
                                report.Append($"{key} d{d} lens{l} w{w + 1} x{stored:0.00}:{series}\n");
                            }
                        }
                    }
                }
            }

            report.Append($"{key}: {broken} cells fall\n");
        }

        return report.ToString();
    }
}

using System;
using System.Collections.Generic;
using System.Text;
using Game.Balance;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using UnityEditor;

/// <summary>
/// S5 M7b-1c: what the wave solve would deal every level right now, in memory (CampaignModel.BuildWaves as the generator
/// calls it; no asset is written), and the stored waves beside it, to the file named in Tools/PlayTest/rM7b1c_solve_arg.txt.
/// The flyer floors the solve leaves on the script are in it. Compare two files with diff. The scripts it solves are
/// fresh copies only if WaveScripts makes them fresh: it recompiles away with the next domain reload either way.
/// Run: bash Tools/PlayTest/stage.sh run rM7b1c_solve.cs rM7b1cSolve.Run
/// </summary>
public static class rM7b1cSolve
{
    public static string Run()
    {
        string path = System.IO.File.ReadAllText("Tools/PlayTest/rM7b1c_solve_arg.txt").Trim();
        BalanceStages.Loaded loaded = BalanceStages.Load(true);
        CampaignModel model = loaded.Model;
        model.Rules = BalanceSheet.Rules;
        foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/_Project/Data/Enemies" }))
        {
            var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            model.Enemies[enemy.name] = BalanceLedger.Stats(enemy);
        }

        var text = new StringBuilder();
        var report = new StringBuilder();
        foreach (MapNode node in loaded.Catalog.Nodes)
        {
            string key = node.Level != null ? node.Level.name.Replace("Level_", string.Empty) : null;
            WaveScriptSpec script = key != null ? WaveScripts.ByKey(key) : null;
            int index = key != null ? model.IndexOf(key) : -1;
            if (index < 0 || script == null)
            {
                continue;
            }

            List<List<WaveSpec>> sets = model.BuildWaves(index, script, out _);
            text.Append($"FLOORS {key} raids {script.FirstAirWaveFloorFor(0)} troops {string.Join("/", script.FlyingTroopFloor)}\n");
            for (int d = 0; d < sets.Count; d++)
            {
                List<WaveSpec> stored = BalanceStages.Waves(model, node.Level, loaded.Catalog.Difficulties[d]);
                int differ = 0;
                for (int w = 0; w < sets[d].Count; w++)
                {
                    string solved = Line(sets[d][w]);
                    differ += w < stored.Count && solved == Line(stored[w]) ? 0 : 1;
                    text.Append($"{key} d{d} w{w + 1} {solved}\n");
                }

                report.Append($"{key} d{d}: {differ} of {sets[d].Count} waves differ from the stored ones\n");
            }
        }

        System.IO.File.WriteAllText(path, text.ToString());
        System.IO.File.WriteAllText(path.Replace(".txt", "_stored.txt"), report.ToString());
        return "written " + path;
    }

    private static string Line(WaveSpec wave)
    {
        var line = new StringBuilder(FormattableString.Invariant($"x{wave.HealthMultiplier:0.000} b{wave.BossHealthScale:0.000} c{wave.ContinentBossHealth:0.000} s{wave.StartDelay:0.00}"));
        foreach (GroupSpec group in wave.Groups)
        {
            line.Append(FormattableString.Invariant($" | {group.Enemy?.Id} {group.Count} p{group.Path} {group.Source} i{group.Interval:0.00} t{group.Delay + group.Stagger:0.00} n{group.Nest}"));
        }

        return line.ToString();
    }
}

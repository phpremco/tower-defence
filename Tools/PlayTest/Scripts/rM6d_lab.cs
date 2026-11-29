using System;
using System.Collections.Generic;
using System.Text;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using UnityEditor;

/// <summary>
/// S5 M6d: one wave's ground pressure taken apart over its health multiplier (Tools/PlayTest/rM6d_lab_arg.txt:
/// "C1_18 3 38" = level, difficulty, wave): the load and what every bought gun deals.
/// Run: bash Tools/PlayTest/stage.sh run rM6d_lab.cs rM6dLab.Run
/// </summary>
public static class rM6dLab
{
    public static string Run()
    {
        string[] args = System.IO.File.ReadAllText("Tools/PlayTest/rM6d_lab_arg.txt").Trim().Split(' ');
        string key = args[0];
        int d = int.Parse(args[1]);
        int w = int.Parse(args[2]) - 1;
        BalanceStages.Loaded loaded = BalanceStages.Load(true);
        CampaignModel model = loaded.Model;
        var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");
        int index = model.IndexOf(key);
        List<WaveSpec> waves = BalanceStages.Waves(model, level, loaded.Catalog.Difficulties[d]);
        LevelInput input = model.InputFor(index, d);
        BalanceRules lens = model.Rules.HumanTowersOnly();
        var report = new StringBuilder();
        foreach (GroupSpec g in waves[w].Groups)
        {
            report.Append($"{g.Enemy?.Id} x{g.Count} hp {g.Enemy?.Health} ar {g.Enemy?.Armor} regrow {g.Enemy?.RegrowPerSecond}; ");
        }

        report.Append("\n");
        float stored = waves[w].HealthMultiplier;
        foreach (float m in new[] { 0.1f, 0.3f, 1f, 3f })
        {
            waves[w].HealthMultiplier = stored * m;
            var loads = new List<WaveLoad>();
            WaveLine line = Ledger.Evaluate(input, waves, model.Difficulties[d], lens, loads)[w];
            WaveLoad load = loads[w];
            report.Append(FormattableString.Invariant($"x{m}: pressure {line.GroundPressure:0.000} stream {load.StreamHealth:0} carried {load.CarriedHealth:0} mean {load.MeanHealth:0} body {load.StreamArmour.Health:0} armour {load.StreamArmour.Armour:0} count {load.GroundCount} span {load.Span:0.0} gate {load.GateSeconds:0.0} dens {load.GroundDensity:0.00} reach {load.StreamReach:0.00} buy [{line.Purchase}]\n"));
            foreach (string part in line.Purchase.Split(' '))
            {
                if (part.Length == 0) continue;
                int t = int.Parse(part.Split(':')[0]);
                int l = int.Parse(part.Split(':')[1].Split('x')[0]);
                int n = int.Parse(part.Split('x')[1]);
                TowerStats tower = input.Towers[t];
                float range = tower.Levels[l].Range * input.BoostOf(tower.Id).Range;
                SpotCover cover = input.Geometry != null ? input.Geometry.TypicalCover(range, false, tower.Splash > 0f, Ledger.TypicalSpots) : SpotCover.Ideal(range);
                Ledger.Option o = Ledger.Capacity(input, load, lens, t, l, cover);
                report.Append(FormattableString.Invariant($"   {tower.Id}:{l} x{n} stream {o.Stream:0} each; af {tower.ArmourFactor} share {load.StreamArmour.Share(tower.ArmourFactor):0.000} overkill {load.StreamOverkill(tower.Levels[l].Damage * tower.GroundFactor, tower.ArmourFactor):0.000} film {tower.Levels[l].ConditionShare}/{tower.Levels[l].ConditionCap}\n"));
            }
        }

        waves[w].HealthMultiplier = stored;
        return report.ToString();
    }
}

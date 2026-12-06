using System;
using System.Collections.Generic;
using System.Text;
using Game.Balance;
using Game.Editor;
using Game.Levels;

/// <summary>
/// S5 M7b-1c: what the harvest rule can move in the models, written to the file named in Tools/PlayTest/rM7b1c_dump_arg.txt:
/// the ledger's money before every wave (both human lenses), and the Easy raid floor, the one money reading a wave solve
/// makes. Compare before and after with rM7b1c_dump.py. Run: bash Tools/PlayTest/stage.sh run rM7b1c_dump.cs rM7b1cDump.Run
/// </summary>
public static class rM7b1cDump
{
    public static string Run()
    {
        string path = System.IO.File.ReadAllText("Tools/PlayTest/rM7b1c_dump_arg.txt").Trim();
        BalanceStages.Loaded loaded = BalanceStages.Load(true);
        CampaignModel model = loaded.Model;
        var text = new StringBuilder();
        foreach (MapNode node in loaded.Catalog.Nodes)
        {
            string key = node.Level != null ? node.Level.name.Replace("Level_", string.Empty) : null;
            int index = key != null ? model.IndexOf(key) : -1;
            if (index < 0 || WaveScripts.ByKey(key) == null)
            {
                continue;
            }

            for (int d = 0; d < loaded.Catalog.Difficulties.Count; d++)
            {
                List<WaveSpec> waves = BalanceStages.Waves(model, node.Level, loaded.Catalog.Difficulties[d]);
                LevelInput input = model.InputFor(index, d);
                if (d == 0)
                {
                    text.Append(FormattableString.Invariant($"FLOOR {key} {model.EasyRaidFloor(index, waves)}\n"));
                }

                BalanceRules[] lenses = { model.Rules.HumanTowersOnly(), model.Rules.HumanWithHero() };
                for (int l = 0; l < lenses.Length; l++)
                {
                    List<WaveLine> lines = Ledger.Evaluate(input, waves, model.Difficulties[d], lenses[l]);
                    for (int w = 0; w < lines.Count; w++)
                    {
                        text.Append(FormattableString.Invariant($"{key} d{d} l{l} w{w + 1} money {lines[w].Money} g{lines[w].GroundPressure:R} a{lines[w].AirPressure:R} [{lines[w].Purchase}]\n"));
                    }
                }
            }
        }

        System.IO.File.WriteAllText(path, text.ToString());
        return "written " + path;
    }
}

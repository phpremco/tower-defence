using System;
using System.Collections.Generic;
using System.Text;
using Game.Balance;
using Game.Editor;
using Game.Levels;

/// <summary>
/// S5 M6d: the ledger's reading of every stored wave (ground and air pressure, purchase; every level, difficulty and
/// both human lenses) written to the file named in Tools/PlayTest/rM6d_dump_arg.txt, one line a wave, with a hash a
/// level: taken before and after a change to the ledger, the difference is what the solver would see.
/// Run: bash Tools/PlayTest/stage.sh run rM6d_dump.cs rM6dDump.Run
/// </summary>
public static class rM6dDump
{
    public static string Run()
    {
        string path = System.IO.File.ReadAllText("Tools/PlayTest/rM6d_dump_arg.txt").Trim();
        BalanceStages.Loaded loaded = BalanceStages.Load(true);
        CampaignModel model = loaded.Model;
        var all = new StringBuilder();
        var report = new StringBuilder();
        foreach (MapNode node in loaded.Catalog.Nodes)
        {
            string key = node.Level != null ? node.Level.name.Replace("Level_", string.Empty) : null;
            int index = key != null ? model.IndexOf(key) : -1;
            if (index < 0 || WaveScripts.ByKey(key) == null)
            {
                continue;
            }

            var text = new StringBuilder();
            for (int d = 0; d < loaded.Catalog.Difficulties.Count; d++)
            {
                List<WaveSpec> waves = BalanceStages.Waves(model, node.Level, loaded.Catalog.Difficulties[d]);
                LevelInput input = model.InputFor(index, d);
                BalanceRules[] lenses = { model.Rules.HumanTowersOnly(), model.Rules.HumanWithHero() };
                for (int l = 0; l < lenses.Length; l++)
                {
                    List<WaveLine> lines = Ledger.Evaluate(input, waves, model.Difficulties[d], lenses[l]);
                    for (int w = 0; w < lines.Count; w++)
                    {
                        text.Append(FormattableString.Invariant($"{key} d{d} l{l} w{w + 1} x{waves[w].HealthMultiplier:R} g{lines[w].GroundPressure:R} a{lines[w].AirPressure:R} [{lines[w].Purchase}]\n"));
                    }
                }
            }

            all.Append(text);
            report.Append(key).Append(' ').Append(Hash(text.ToString())).Append('\n');
        }

        System.IO.File.WriteAllText(path, all.ToString());
        return report.ToString();
    }

    private static string Hash(string text)
    {
        using (var md5 = System.Security.Cryptography.MD5.Create())
        {
            return BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", string.Empty).Substring(0, 12);
        }
    }
}

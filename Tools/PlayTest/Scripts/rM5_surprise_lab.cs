using System.Text;
using Game.Balance;
using Game.Editor;

/// <summary>S5 M5: per level of Tools/PlayTest/rM5_lean_lab_key.txt and difficulty, the waves that carry a surprise and what a flank would hold on each wave.</summary>
public static class rM5SurpriseLab
{
    public static string Run()
    {
        BalanceStages.Loaded loaded = BalanceStages.Load(true);
        CampaignModel model = loaded.Model;
        string key = System.IO.File.ReadAllText("Tools/PlayTest/rM5_lean_lab_key.txt").Trim();
        WaveScriptSpec script = WaveScripts.ByKey(key);
        int secondRoad = model.Facts[model.IndexOf(key)].SecondRoad;
        var report = new StringBuilder($"{key} second road {secondRoad} flankFrom {model.Rules.Grammar.FlankFrom} group {model.Rules.Grammar.MinSurpriseGroup}\n");
        for (int d = 0; d < 4; d++)
        {
            report.Append($"d{d} lean {model.Rules.Grammar.FrontLeanFor(d)} share {model.Rules.Grammar.SurpriseShareFor(d)}:");
            for (int w = 1; w <= script.Waves; w++)
            {
                SurpriseKind kind = WaveGrammar.SurpriseOn(script, model.Enemies, d, w, secondRoad, model.Rules);
                int flank = WaveComposer.SurpriseHeads(script, model.Enemies, d, w, secondRoad, model.Rules, SurpriseKind.Flank);
                report.Append($" {w}:{kind.ToString().Substring(0, 1)}{flank}");
            }

            report.Append('\n');
        }

        return report.ToString();
    }
}

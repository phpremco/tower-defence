using System;
using System.Collections.Generic;
using System.Text;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using UnityEditor;

/// <summary>
/// S5 M5 (rM4d_ironback_lab.cs for any level; its key is the one line of Tools/PlayTest/rM5_lean_lab_key.txt): a level's leaning waves under other floors of the lean a front takes (WaveScriptSpec.LeanGroundFloor), without
/// regenerating: per variant the waves that break "the heavy front has more than half the threat", "its share within
/// 0.08 on a wave of 20 bodies" and "the heavy row of the preview is at least 0.9 of the other" (Round88mTests,
/// Round88nTests). The argument file Tools/PlayTest/rM5_lean_lab_arg.txt holds one variant a line:
/// "name difficulty=floor ...". The script's floor is restored afterwards.
/// Run: bash Tools/PlayTest/stage.sh run rM5_lean_lab.cs rM5LeanLab.Run
/// </summary>
public static class rM5LeanLab
{
    private const string ArgPath = "Tools/PlayTest/rM5_lean_lab_arg.txt";
    private static string Key => System.IO.File.ReadAllText("Tools/PlayTest/rM5_lean_lab_key.txt").Trim();

    public static string Run()
    {
        BalanceStages.Loaded loaded = BalanceStages.Load(true);
        CampaignModel model = loaded.Model;
        WaveScriptSpec script = WaveScripts.ByKey(Key);
        int secondRoad = model.Facts[model.IndexOf(Key)].SecondRoad;
        model.BuildWaves(model.IndexOf(Key), script, out _);
        float[] before = script.LeanGroundFloor;
        var report = new StringBuilder();
        try
        {
            foreach (string line in System.IO.File.ReadAllLines(ArgPath))
            {
                string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0)
                {
                    continue;
                }

                var floor = new float[4];
                for (int p = 1; p < parts.Length; p++)
                {
                    string[] pair = parts[p].Split('=');
                    floor[int.Parse(pair[0])] = float.Parse(pair[1], System.Globalization.CultureInfo.InvariantCulture);
                }

                script.LeanGroundFloor = floor;

                report.Append(parts[0]).Append(':').Append('\n');
                int broken = 0;
                int read = 0;
                for (int d = 0; d < 4; d++)
                {
                    float countMultiplier = loaded.Catalog.Difficulties[d].CountMultiplier;
                    for (int number = 1; number <= script.Waves; number++)
                    {
                        WaveLean raid = WaveGrammar.RaidGroundLean(script, d, number, secondRoad, model.Rules);
                        WaveLean ground = WaveGrammar.LeanOn(script, d, number, secondRoad, model.Rules);
                        WaveLean lean = raid.Leans ? raid : ground;
                        if (!lean.Leans)
                        {
                            continue;
                        }

                        read++;
                        WaveSpec wave = WaveComposer.Compose(script, model.Enemies, d, number, 1f, secondRoad, model.Rules);
                        int heavyPath = lean.Lane == 0 ? WaveComposer.Road : secondRoad;
                        int otherPath = lean.Lane == 0 ? secondRoad : WaveComposer.Road;
                        float heavyThreat = 0f, allThreat = 0f, heavyRow = 0f, otherRow = 0f;
                        int bodies = 0;
                        var text = new StringBuilder();
                        foreach (GroupSpec group in wave.Groups)
                        {
                            if (group.Enemy == null || group.Enemy.Flies || group.Enemy.IsBoss || group.Source != 0)
                            {
                                continue;
                            }

                            float threat = group.Count * Threat.Of(group.Enemy, model.Rules);
                            float row = (float)Math.Max(1, Math.Ceiling(group.Count * countMultiplier)) * (group.Enemy.Health + group.Enemy.Armor);
                            allThreat += threat;
                            bodies += group.Count;
                            heavyThreat += group.Path == heavyPath ? threat : 0f;
                            heavyRow += group.Path == heavyPath ? row : 0f;
                            otherRow += group.Path == otherPath ? row : 0f;
                            text.Append(' ').Append(group.Enemy.Id.Substring(0, 2)).Append(group.Count).Append(group.Path == heavyPath ? 'H' : 'o');
                        }

                        string why = string.Empty;
                        // The ground test reads the ground waves' leans only; the stored test both.
                        if (ground.Leans && heavyThreat * 2f <= allThreat)
                        {
                            why += " threat";
                        }

                        if (ground.Leans && bodies >= 20 && Math.Abs(lean.Share - heavyThreat / allThreat) > 0.08f)
                        {
                            why += " share";
                        }

                        if (heavyRow < otherRow * 0.9f)
                        {
                            why += " row";
                        }

                        if (why.Length > 0)
                        {
                            broken++;
                            report.Append(FormattableString.Invariant($"  d{d} w{number} {(raid.Leans ? "raid " : string.Empty)}lane {lean.Lane} share {lean.Share:0.000}: threat {heavyThreat:0.0}/{allThreat:0.0} ({heavyThreat / Math.Max(0.001f, allThreat):0.00}) rows {heavyRow:0}/{otherRow:0} bodies {bodies} BREAKS{why} |{text}\n"));
                        }
                    }
                }

                report.Append("  ").Append(broken).Append(" of ").Append(read).Append(" leaning waves break\n");
            }
        }
        finally
        {
            script.LeanGroundFloor = before;
        }

        return report.ToString();
    }
}

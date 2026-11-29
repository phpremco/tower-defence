using System.Collections.Generic;
using System.Text;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using UnityEditor;

/// <summary>
/// S5 M6c: the leaning waves of one level as Round88mTests reads them. Per difficulty and wave of the arg file
/// (Tools/PlayTest/rM6c_lean_arg.txt: "C1_20 2:4 1:14 ..."): the composed groups with their road and threat, the lean's
/// share against the dealt share, and the stored wave's rows as the preview weighs them.
/// Run: bash Tools/PlayTest/stage.sh run rM6c_lean.cs rM6cLean.Run
/// </summary>
public static class rM6cLean
{
    public static string Run()
    {
        string[] args = System.IO.File.ReadAllText("Tools/PlayTest/rM6c_lean_arg.txt").Trim().Split(' ');
        BalanceStages.Loaded loaded = BalanceStages.Load(true);
        CampaignModel model = loaded.Model;
        string key = args[0];
        WaveScriptSpec script = WaveScripts.ByKey(key);
        int index = model.IndexOf(key);
        model.BuildWaves(index, script, out _);
        int secondRoad = model.Facts[index].SecondRoad;
        var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");
        var roads = new List<int>();
        var shares = new List<RoadShare>();
        FrontSplit.Roads(level, roads);
        var report = new StringBuilder();
        for (int a = 1; a < args.Length; a++)
        {
            int d = int.Parse(args[a].Split(':')[0]);
            int number = int.Parse(args[a].Split(':')[1]);
            WaveLean lean = WaveGrammar.LeanOn(script, d, number, secondRoad, model.Rules);
            WaveSpec wave = WaveComposer.Compose(script, model.Enemies, d, number, 1f, secondRoad, model.Rules);
            report.Append($"{key} d{d} w{number}: leans {lean.Leans} lane {lean.Lane} share {lean.Share:0.00} second road {secondRoad}\n");
            float heavy = 0f;
            float all = 0f;
            int heavyPath = lean.Lane == 0 ? WaveComposer.Road : secondRoad;
            foreach (GroupSpec group in wave.Groups)
            {
                float threat = group.Enemy.Flies || group.Enemy.IsBoss || group.Source != 0 ? 0f : group.Count * Threat.Of(group.Enemy, model.Rules);
                all += threat;
                heavy += group.Path == heavyPath ? threat : 0f;
                report.Append($"   {group.Enemy.Id,-12} x{group.Count,-3} path {group.Path} source {group.Source} threat {threat:0.0}\n");
            }

            report.Append($"   dealt {heavy:0.0} of {all:0.0} = {(all > 0f ? heavy / all : 0f):0.000}\n");
            WaveDefinition[] stored = level.GetWaves(loaded.Catalog.Difficulties[d]);
            FrontSplit.Collect(stored[number - 1], roads, loaded.Catalog.Difficulties[d], shares);
            foreach (RoadShare share in shares)
            {
                report.Append($"   stored row path {share.PathIndex} heavy {share.Heavy} weight {share.Weight:0.0}\n");
            }

            foreach (SpawnGroup group in stored[number - 1].Groups)
            {
                report.Append($"   stored {group.Enemy.name,-12} x{group.Count,-3} path {group.PathIndex} source {group.Source}\n");
            }
        }

        return report.ToString();
    }
}

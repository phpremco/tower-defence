using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Game.Balance;
using Game.Economy;
using Game.Editor;
using Game.Levels;
using UnityEditor;

/// <summary>
/// S5 round A, the second half of the proof of LayoutFlip (the first is Tools/LayoutLab, "flip"): the ledger of a level's
/// stored waves against the map as built and against the shape of the same map mirrored, on every difficulty. The key
/// is read from Tools/PlayTest/rA_flip_arg.txt (one line, for example C1_03). Writes nothing to the assets; the report
/// goes to Tools/PlayTest/rA_flip_ledger.txt.
/// Run: bash Tools/PlayTest/stage.sh run FlipLedger.cs FlipLedger.Run
/// </summary>
public static class FlipLedger
{
    private const string ArgPath = "Tools/PlayTest/rA_flip_arg.txt";
    private const string ReportPath = "Tools/PlayTest/rA_flip_ledger.txt";

    public static string Run()
    {
        string key = System.IO.File.ReadAllText(ArgPath).Trim();
        CampaignLevelSpec spec = LevelSpecs.ByKey(key);
        var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");
        if (spec == null || spec.Layout.Forward == null || level == null)
        {
            return $"{key}: no forward-defence level";
        }

        var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(BalanceStages.CampaignPath);
        var upgrades = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(BalanceStages.UpgradesPath);
        var unlocks = AssetDatabase.LoadAssetAtPath<UnlockTable>(BalanceStages.UnlocksPath);
        var calibration = AssetDatabase.LoadAssetAtPath<BalanceCalibration>(BalanceCalibration.AssetPath);
        CampaignModel model = BalanceLedger.Campaign(catalog, upgrades, unlocks.StartingTowerIds, BalanceSheet.Rules, calibration);
        int index = model.IndexOf(key);

        RoadLayout mirrored = Mirrored(spec.Layout, out RoadLayout written);
        if (mirrored == null)
        {
            return $"{key}: no fair layout";
        }

        LevelShape built = model.Facts[index].Shape;
        LevelShape flipped = Shape(mirrored, BalanceLedger.SecondRoad(level));
        var text = new StringBuilder($"S5 round A: the ledger of {key} against its map as built and against the same map mirrored (LayoutFlip).\n");
        text.Append($"as built: {Describe(built)}\nmirrored: {Describe(flipped)}\n(as laid out again, unmirrored: {Describe(Shape(written, BalanceLedger.SecondRoad(level)))})\n\n");
        int different = 0;
        for (int d = 0; d < catalog.Difficulties.Count; d++)
        {
            DifficultyProfile profile = catalog.Difficulties[d];
            model.Facts[index].Shape = built;
            List<WaveLine> a = BalanceLedger.Evaluate(model, index, level, profile, d);
            List<string> checksA = BalanceChecks.CheckBeatable(key, profile.name, d, BalanceLedger.Evaluate(model, index, level, profile, d, null, model.Rules.HumanWithHero()), model.Rules);
            model.Facts[index].Shape = flipped;
            List<WaveLine> b = BalanceLedger.Evaluate(model, index, level, profile, d);
            List<string> checksB = BalanceChecks.CheckBeatable(key, profile.name, d, BalanceLedger.Evaluate(model, index, level, profile, d, null, model.Rules.HumanWithHero()), model.Rules);
            model.Facts[index].Shape = built;

            int lines = 0;
            for (int w = 0; w < a.Count; w++)
            {
                if (a[w].ToString() != b[w].ToString())
                {
                    lines++;
                    text.Append($"  {profile.name} wave {w + 1}\n    built:    {a[w]}\n    mirrored: {b[w]}\n");
                }
            }

            bool sameVerdict = checksA.SequenceEqual(checksB);
            different += sameVerdict ? 0 : 1;
            text.Append(string.Format(CultureInfo.InvariantCulture, "{0}: {1} of {2} wave lines read differently; band checks {3} ({4} outside as built, {5} mirrored)\n", profile.name, lines, a.Count, sameVerdict ? "the same" : "DIFFERENT", checksA.Count, checksB.Count));
        }

        text.Append(different == 0 ? "VERDICTS THE SAME on every difficulty.\n" : $"VERDICTS DIFFER on {different} difficulties.\n");
        System.IO.File.WriteAllText(ReportPath, text.ToString());
        return text.ToString();
    }

    private static RoadLayout Mirrored(LayoutSpec spec, out RoadLayout written)
    {
        bool flip = spec.Forward.Flip;
        try
        {
            for (int attempt = 0; attempt < RoadGenerator.Attempts; attempt++)
            {
                spec.Forward.Flip = false;
                written = RoadGenerator.Build(spec, attempt);
                if (LayoutChecks.Check(written, spec, BalanceSheet.Rules).Count == 0)
                {
                    spec.Forward.Flip = true;
                    return RoadGenerator.Build(spec, attempt);
                }
            }
        }
        finally
        {
            spec.Forward.Flip = flip;
        }

        written = null;
        return null;
    }

    private static LevelShape Shape(RoadLayout layout, int secondRoad)
    {
        var roads = new List<RoadInput> { new RoadInput { PathIndex = 0, Waypoints = layout.Road } };
        if (layout.SecondRoad != null)
        {
            roads.Add(new RoadInput { PathIndex = secondRoad, Waypoints = layout.SecondRoadToBase });
        }

        return LevelShape.Build(roads, layout.Gates, layout.Nests.Select(n => n.Cell).ToArray(), null);
    }

    private static string Describe(LevelShape shape) => string.Format(CultureInfo.InvariantCulture, "lanes {0}; gates {1}; nests {2}",
        string.Join(" ", shape.Lanes.Select(l => l.PathIndex + ":" + l.Length.ToString("0", CultureInfo.InvariantCulture) + "/trunk " + l.TrunkShare.ToString("0.00", CultureInfo.InvariantCulture))),
        string.Join(" ", shape.Gates.Select(g => g.PathIndex + "@" + g.Progress.ToString("0.000", CultureInfo.InvariantCulture))),
        string.Join(" ", shape.NestRemaining.Select(n => n.ToString("0.00", CultureInfo.InvariantCulture))));
}

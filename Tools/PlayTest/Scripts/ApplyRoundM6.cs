using System.Text;
using Game.Editor;

/// <summary>
/// S5 round M6 without the full generator: Molten Stair (C1_18), Kestrel Drop (C1_19) and Drillhead Prime (C1_20)
/// from their specs (LevelSpecs.Crystal.18_20.cs), as ApplyRoundM5 did for 15 to 17: theme, level, map, landmark,
/// burrow spots, spans, baked ground, map site, story, the waves of the campaign solved, the start money estimated,
/// each level's own ground layers, sky and mist, the landmark meshes on the new variant sets, and the banks under
/// Kestrel Drop's spans drawn as ravine. Texts the English table lacks are printed as "key = text": add them to
/// Resources/Localization/en.data.txt by hand and run again. Safe to run again.
/// Run: bash Tools/PlayTest/stage.sh run ApplyRoundM6.cs ApplyRoundM6.Run
/// </summary>
public static class ApplyRoundM6
{
    private static readonly string[] Levels = { "C1_18", "C1_19", "C1_20" };

    public static string Run()
    {
        var report = new StringBuilder();
        report.Append(ProjectGenerator.ApplyCampaignLevels(Levels));
        report.Append(ProjectGenerator.ApplyLookVariants(Levels));
        report.Append("landmarks on the C1 sets: ").Append(BlenderEnvironmentBuilder.RebuildLandmarks("C1")).AppendLine();
        report.Append(ProjectGenerator.ApplySpanShoulders("C1_19")).AppendLine();
        return report.ToString();
    }
}

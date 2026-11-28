using System.Text;
using Game.Editor;

/// <summary>
/// S5 round M4 without the full generator: Basalt Gate (C1_11), Ironback Pass (C1_12), Longshot Mesa (C1_13) and
/// Hollow Strata (C1_14) from their specs (LevelSpecs.Crystal.11_14.cs): theme, level, map, landmark, baked ground,
/// map site, story, scans, the waves of the campaign solved and the start money estimated
/// (ProjectGenerator.ApplyCampaignLevels), then each level's own ground layers, moss, silhouettes and mist
/// (ApplyLookVariants) and the landmark meshes on the new variant sets. Texts the English table lacks are printed
/// as "key = text": add them to Resources/Localization/en.data.txt by hand and run again. Safe to run again.
/// Run: bash Tools/PlayTest/stage.sh run ApplyRoundM4.cs ApplyRoundM4.Run
/// </summary>
public static class ApplyRoundM4
{
    private static readonly string[] Levels = { "C1_11", "C1_12", "C1_13", "C1_14" };

    public static string Run()
    {
        var report = new StringBuilder();
        report.Append(ProjectGenerator.ApplyCampaignLevels(Levels));
        report.Append(ProjectGenerator.ApplyLookVariants(Levels));
        report.Append("landmarks on the C1 sets: ").Append(BlenderEnvironmentBuilder.RebuildLandmarks("C1")).AppendLine();
        return report.ToString();
    }
}

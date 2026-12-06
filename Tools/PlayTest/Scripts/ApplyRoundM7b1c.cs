using System.Text;
using Game.Editor;

/// <summary>
/// S5 round M7b-1c: Drillhead Prime (C1_20) from its spec, for the burrow spot that was removed: the level, its baked
/// ground and its look. Safe to run again. Run: bash Tools/PlayTest/stage.sh run ApplyRoundM7b1c.cs ApplyRoundM7b1c.Run
/// </summary>
public static class ApplyRoundM7b1c
{
    private static readonly string[] Levels = { "C1_20" };

    public static string Run()
    {
        var report = new StringBuilder();
        report.Append(ProjectGenerator.ApplyCampaignLevels(Levels));
        report.Append(ProjectGenerator.ApplyLookVariants(Levels));
        return report.ToString();
    }
}

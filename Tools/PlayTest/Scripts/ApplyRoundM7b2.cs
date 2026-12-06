using Game.Editor;

/// <summary>
/// S5 round M7b-2 without the full generator: Longshot Mesa (C1_13), Molten Stair (C1_18), Kestrel Drop (C1_19) and
/// Drillhead Prime (C1_20) from their specs, for the length lift and the Roller stampedes. No map changed, so no look,
/// landmark or span step. Safe to run again. Run: bash Tools/PlayTest/stage.sh run ApplyRoundM7b2.cs ApplyRoundM7b2.Run
/// </summary>
public static class ApplyRoundM7b2
{
    private static readonly string[] Levels = { "C1_13", "C1_18", "C1_19", "C1_20" };

    public static string Run() => ProjectGenerator.ApplyCampaignLevels(Levels);
}

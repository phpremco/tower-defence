using Game.Editor;

/// <summary>
/// S5 rounds M7b-4 and M7b-5 without the full generator: Molten Stair (C1_18) from its spec (M7b-5: wave 33 without a stampede).
/// Safe to run again. Run: bash Tools/PlayTest/stage.sh run ApplyRoundM7b4.cs ApplyRoundM7b4.Run
/// </summary>
public static class ApplyRoundM7b4
{
    public static string Run() => ProjectGenerator.ApplyCampaignLevels("C1_18");
}

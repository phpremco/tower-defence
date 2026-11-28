using Game.Editor;

/// <summary>
/// S5 round A without the full generator: Whistling Narrows (C1_07) and Prism Causeway (C1_08) from their specs
/// (LevelSpecs.Crystal.07_10.cs): theme, level, map, baked ground, map site, story, scans, then the waves of the campaign
/// solved and the new levels' start money estimated (ProjectGenerator.ApplyCampaignLevels). Texts the English table
/// lacks are printed as "key = text": add them to Resources/Localization/en.data.txt by hand and run again.
/// Safe to run again. Run: bash Tools/PlayTest/stage.sh run ApplyRoundA.cs ApplyRoundA.Run
/// </summary>
public static class ApplyRoundA
{
    public static string Run() => ProjectGenerator.ApplyCampaignLevels("C1_07", "C1_08");
}

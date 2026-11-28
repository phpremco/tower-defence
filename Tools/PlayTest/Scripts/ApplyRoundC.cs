using Game.Editor;

/// <summary>
/// S5 round C without the full generator: Sparkfield (C1_09) and Thousand Steps (C1_10) from their specs
/// (LevelSpecs.Crystal.07_10.cs): theme, level, map, baked ground, map site, story, scans, then the waves of the campaign
/// solved and the new levels' start money estimated (ProjectGenerator.ApplyCampaignLevels). Texts the English table
/// lacks are printed as "key = text": add them to Resources/Localization/en.data.txt by hand (rA_table_add.py) and run
/// again. Safe to run again. Run: bash Tools/PlayTest/stage.sh run ApplyRoundC.cs ApplyRoundC.Run
/// </summary>
public static class ApplyRoundC
{
    public static string Run() => ProjectGenerator.ApplyCampaignLevels("C1_09", "C1_10");
}

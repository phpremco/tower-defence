using Game.Editor;

/// <summary>
/// S5 round M8d: the light of Molten Stair, Kestrel Drop and Drillhead Prime from their specs; only their themes are
/// written. Safe to run again. Run: bash Tools/PlayTest/stage.sh run ApplyRoundM8dThemes.cs ApplyRoundM8dThemes.Run
/// </summary>
public static class ApplyRoundM8dThemes
{
    public static string Run() => ProjectGenerator.ApplyThemeLooks("C1_18", "C1_19", "C1_20");
}

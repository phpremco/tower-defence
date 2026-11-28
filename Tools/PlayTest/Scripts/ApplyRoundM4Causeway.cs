using Game.Editor;

/// <summary>
/// S5 round M4: water against the road on Prism Causeway's crossings (view only: LevelDefinition.FloodedCells and the
/// baked ground; build cells, terrain and paths do not move). Safe to run again.
/// Run: bash Tools/PlayTest/stage.sh run ApplyRoundM4Causeway.cs ApplyRoundM4Causeway.Run
/// </summary>
public static class ApplyRoundM4Causeway
{
    public static string Run() => ProjectGenerator.ApplyCausewayWater("C1_08");
}

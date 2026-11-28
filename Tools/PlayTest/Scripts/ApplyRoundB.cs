using Game.Editor;

/// <summary>
/// S5 round B without the full generator: the Roller King's rolling slam (reach row, attack, blows, kill money) and
/// the Wide Slash perk's numbers.
/// Safe to run again. Run: bash Tools/PlayTest/stage.sh run ApplyRoundB.cs ApplyRoundB.Run
/// </summary>
public static class ApplyRoundB
{
    public static string Run() => ProjectGenerator.ApplyRollerKingSlam() + ProjectGenerator.ApplyWideSlash();
}

/// <summary>
/// Round 88t: drone energy in data (the difficulty profiles' start, gains and cap, the drones' energy prices), from
/// BalanceRules. Run: bash Tools/PlayTest/stage.sh run ApplyRound88t.cs ApplyRound88t.Run
/// </summary>
public static class ApplyRound88t
{
    public static string Run() => Game.Editor.ProjectGenerator.ApplyRound88t();
}

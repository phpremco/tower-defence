/// <summary>
/// Round 88n without the full generator and without a relayout: the flight routes of the levels whose spec writes them
/// (ForwardDefenceSpec.NorthAirVia / SouthAirVia). Only the flying paths of those level assets change; the report says
/// the layout attempt and the routes written. Then the flyers' blows on guns (EnemyDefinition.GunStrikes, GunDamage) on
/// every enemy asset. The waves are written by the solve stage (ApplyRound68.cs). Safe to run
/// again. Run from the stage: bash Tools/PlayTest/stage.sh run ApplyRound88n.cs ApplyRound88n.Run
/// </summary>
public static class ApplyRound88n
{
    public static string Run() => Game.Editor.ProjectGenerator.ApplyFlightRoutes() + Game.Editor.ProjectGenerator.ApplyStrikes();
}

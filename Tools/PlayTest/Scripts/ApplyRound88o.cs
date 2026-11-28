/// <summary>
/// Round 88o without the full generator: the blows on guns of every enemy asset (EnemyDefinition.GunStrikes, GunDamage,
/// StrikeRest), the flyers' of round 88n and the walkers' of this round (ProjectGenerator's FlyerStrikes and
/// WalkerStrikes tables). Nothing else is written. Safe to run again.
/// Run from the stage: bash Tools/PlayTest/stage.sh run ApplyRound88o.cs ApplyRound88o.Run
/// </summary>
public static class ApplyRound88o
{
    public static string Run() => Game.Editor.ProjectGenerator.ApplyStrikes();
}

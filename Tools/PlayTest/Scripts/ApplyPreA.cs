/// <summary>
/// Round S5 Pre-A: the research budget of 844 in data (the Acid Sprayer's three upgrades, research per level, the
/// expected upgrade bonus) and the boss arenas' names as table keys. No wave is solved.
/// Run: bash Tools/PlayTest/stage.sh run ApplyPreA.cs ApplyPreA.Run
/// </summary>
public static class ApplyPreA
{
    public static string Run() => Game.Editor.ProjectGenerator.ApplyPreA();
}

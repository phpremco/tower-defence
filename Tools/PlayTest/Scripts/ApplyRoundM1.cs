/// <summary>
/// S5 round M1 without the full generator: the combat rules (the Railgun's armour bypass, the Acid row, the three
/// duels) and the Railgun's slug at 40 / 66 / 66. Both are in the calibration's input hash: re-stamp after it. Run:
/// bash Tools/PlayTest/stage.sh run ApplyRoundM1.cs ApplyRoundM1.Run
/// </summary>
public static class ApplyRoundM1
{
    public static string Run() => Game.Editor.ProjectGenerator.ApplyRoundM1();
}

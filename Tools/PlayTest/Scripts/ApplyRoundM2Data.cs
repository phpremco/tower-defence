/// <summary>
/// S5 round M2 without the full generator: the Acid Sprayer, the Lichenhide, Field Repair (Gate Repair's upgrade) and
/// the R.A.T.'s numbers on the ground drone, with their texts keyed (the lines are in en.data.txt by hand). Run:
/// bash Tools/PlayTest/stage.sh run ApplyRoundM2Data.cs ApplyRoundM2Data.Run
/// </summary>
public static class ApplyRoundM2Data
{
    public static string Run() => Game.Editor.ProjectGenerator.ApplyRoundM2Data();
}

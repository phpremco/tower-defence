/// <summary>
/// One campaign level's terrain pictures again (round 88k): the first line of Tools/PlayTest/relayout_arg.txt is the level
/// key (C1_03). The map, the waves and everything else stay. Run in the stage:
/// bash Tools/PlayTest/stage.sh run RebakeTerrain.cs RebakeTerrain.Run
/// </summary>
public static class RebakeTerrain
{
    public static string Run()
    {
        const string arg = "Tools/PlayTest/relayout_arg.txt";
        if (!System.IO.File.Exists(arg))
        {
            return "write the level key into " + arg + " first";
        }

        return Game.Editor.BalanceStages.RebakeTerrain(System.IO.File.ReadAllLines(arg)[0].Trim());
    }
}

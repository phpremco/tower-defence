using Game.Editor;

/// <summary>
/// S5 round M4f: the shader keepers again (Tools/Generate/Shader Keepers), so the Boot scene keeps Game/GlowAdditive
/// in a player build. Safe to run again.
/// Run: bash Tools/PlayTest/stage.sh run ApplyRoundM4f.cs ApplyRoundM4f.Run
/// </summary>
public static class ApplyRoundM4f
{
    public static string Run()
    {
        ProjectGenerator.GenerateShaderKeepersAndWireBoot();
        return "shader keepers written";
    }
}

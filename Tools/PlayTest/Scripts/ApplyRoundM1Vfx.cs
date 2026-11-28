/// <summary>
/// S5 round M1: the generator step "Blender VFX (sync, materials, effect library)" alone, for the Acid Sprayer's weapon
/// recipe (Weapon_Acid on the VfxLibrary). On the stage there is no ArtSource, so no texture is synced: the sheets in
/// Assets are kept. Run: bash Tools/PlayTest/stage.sh run ApplyRoundM1Vfx.cs ApplyRoundM1Vfx.Run
/// </summary>
public static class ApplyRoundM1Vfx
{
    public static string Run()
    {
        Game.Editor.BlenderVfxBuilder.BuildMenu();
        return "vfx library written";
    }
}

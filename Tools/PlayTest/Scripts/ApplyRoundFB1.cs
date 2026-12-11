/// <summary>
/// Round FB1 (Remco's playtest of 2026-12-09, ruling 228) without the full generator, three steps that are each safe
/// to run again:
/// - Data: the share of a blow a gun takes per difficulty (Medium 1.3), the repair drone's pause after a blow (3.5 s)
///   and the look of a boss's blow on a gate (Vfx_GateBlow on the VfxLibrary). None is in the calibration's input hash.
/// - GateClips: after Tools/Blender/rekey_gravemaw_gate.py and with its Gravemaw.fbx, Gravemaw_LOD1.fbx and
///   Gravemaw_report.json in Assets/_Project/Art/Models/Blender/Gravemaw: only the three gate clips' report facts
///   (burden per frame) on Data/Art/Gravemaw.asset. No rebuild: BlenderArtBuilder.RebuildOnly would reorder the clip list.
/// - Level: Glassdune Pass (C2_03) from its spec again; every other level's wave file is put back byte for byte.
/// Run: bash Tools/PlayTest/stage.sh run ApplyRoundFB1.cs ApplyRoundFB1.Data (or .GateClips, .Level)
/// </summary>
public static class ApplyRoundFB1
{
    public static string Data() => Game.Editor.ProjectGenerator.ApplyRoundFB1Data();

    public static string GateClips() =>
        "clips written " + Game.Editor.BlenderArtBuilder.RefreshClipFacts("Gravemaw", Game.Core.ModelClipRole.GateMount, Game.Core.ModelClipRole.GateStraddle, Game.Core.ModelClipRole.GateDismount);

    public static string Level() => Game.Editor.ProjectGenerator.ApplyRoundFB1Level();
}

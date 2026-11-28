using System.Text;
using Game.Editor;

/// <summary>
/// S5 round M2 without the full generator: the environment art of levels 7 to 20. Syncs the nine ground sets a level
/// may name as its own, the landmarks and props (causeway, supply pod, landmarks, falls, crust, span, surfacing
/// rocks, beacons) and writes them as the Crystal Plains set's landmarks; gives level 8 its glass ground and level
/// 10 its slate terrace tops (variant sets, LookSpec.GroundLayer / AltLayer); copies the dusk and night skies, the
/// reagent sheets and the S5 UI marks into Assets. Run:
/// bash Tools/PlayTest/stage.sh run ApplyRoundM2Env.cs ApplyRoundM2Env.Run
/// </summary>
public static class ApplyRoundM2Env
{
    public static string Run()
    {
        var report = new StringBuilder();
        report.Append("landmarks on the C1 set: ").Append(BlenderEnvironmentBuilder.RebuildLandmarks("C1")).Append('\n');
        report.Append(ProjectGenerator.ApplyLookVariants("C1_08", "C1_10"));
        // The variants were copied after the landmarks were written, so they carry them; once more for a re-run's order.
        BlenderEnvironmentBuilder.RebuildLandmarks("C1");
        report.Append("skies: ").Append(BlenderSync.SyncFiles("Skies", new[] { "Sky_C1_Dusk.png", "Sky_C1_Night.png" }, "Skies_S5_report.json")).Append(" file(s)\n");
        report.Append("vfx: ").Append(BlenderSync.SyncFiles("VFX", new[] { "Reagent_Splash.png", "Reagent_Steam.png" }, "VFX_S5_report.json")).Append(" file(s)\n");
        report.Append("ui: ").Append(BlenderSync.SyncFiles("UI", new[] { "UI_Icons_S5.png", "UI_Icons_S5@2x.png", "UI_RegrowChevrons.png", "UI_RegrowChevrons@2x.png", "UI_ConditionFilm.png", "UI_ConditionFilm@2x.png" }, "UI_Icons_S5.json")).Append(" file(s)\n");
        return report.ToString();
    }
}

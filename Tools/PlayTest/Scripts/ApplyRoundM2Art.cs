using System.Text;
using Game.Editor;
using Game.PathObjects;

/// <summary>
/// S5 round M2 without the full generator: the models that changed in Blender, each through its own targeted rebuild.
/// The Lichenhide and its corrupted skin, the Gravemaw with its weak point and two takes, the Acid Sprayer in the
/// reagent yellow, the R.A.T. with its Park take behind the ground drone's look, and Spencer with Slash_Wide (his
/// gear is seated again on the rebuilt model). Run after ApplyRoundM2Data:
/// bash Tools/PlayTest/stage.sh run ApplyRoundM2Art.cs ApplyRoundM2Art.Run
/// </summary>
public static class ApplyRoundM2Art
{
    public static string Run()
    {
        var report = new StringBuilder();
        report.Append("creatures: ").Append(BlenderArtBuilder.RebuildOnly("Lichenhide", "Lichenhide_Corrupted", "Gravemaw")).Append(" enemies wear a rebuilt model\n");
        report.Append("towers: ").Append(BlenderTowerBuilder.RebuildOnly(ProjectGenerator.AcidSprayerId)).Append(" wear a model\n");
        report.Append("R.A.T.: ").Append(BlenderColonyBuilder.RebuildGadget(PathObjectLook.GroundDrone)).Append(" path object(s) wear it\n");
        report.Append("Spencer rebuilt: ").Append(BlenderStoryBuilder.RebuildHero()).Append('\n');
        report.Append(ProjectGenerator.ApplyHeroGearArt());
        return report.ToString();
    }
}

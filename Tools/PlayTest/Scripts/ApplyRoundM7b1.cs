using System.Text;
using Game.Core;
using Game.Editor;
using UnityEditor;

/// <summary>
/// S5 round M7b-1: the travel of the Gravemaw's rise clip measured and written to its art (BossTravelBaker), then Drillhead
/// Prime (C1_20) from its spec for the moved burrow rocks: the level, its baked ground and its look. Safe to run again.
/// Run: bash Tools/PlayTest/stage.sh run ApplyRoundM7b1.cs ApplyRoundM7b1.Run
/// </summary>
public static class ApplyRoundM7b1
{
    private static readonly string[] Levels = { "C1_20" };

    public static string Run()
    {
        var report = new StringBuilder();
        BossTravelBaker.Bake(AssetDatabase.LoadAssetAtPath<ModelArtDefinition>("Assets/_Project/Data/Art/Gravemaw.asset"));
        AssetDatabase.SaveAssets();
        report.Append(ProjectGenerator.ApplyCampaignLevels(Levels));
        report.Append(ProjectGenerator.ApplyLookVariants(Levels));
        return report.ToString();
    }
}

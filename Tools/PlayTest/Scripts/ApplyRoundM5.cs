using System.Text;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using UnityEditor;

/// <summary>
/// S5 round M5 without the full generator: Lichen Terraces (C1_15), Corroded Basin (C1_16) and Ember Shelf (C1_17)
/// from their specs (LevelSpecs.Crystal.15_17.cs), as ApplyRoundM4 did for 11 to 14: theme, level, map, landmark,
/// baked ground, map site, story, scans, the waves of the campaign solved, the start money estimated, each level's
/// own ground layers and mist, the landmark meshes on the new variant sets, and the Lichenhide's row in the Codex.
/// Texts the English table lacks are printed as "key = text": add them to Resources/Localization/en.data.txt by
/// hand and run again. Safe to run again.
/// Run: bash Tools/PlayTest/stage.sh run ApplyRoundM5.cs ApplyRoundM5.Run
/// </summary>
public static class ApplyRoundM5
{
    private const string CodexPath = "Assets/_Project/Data/Levels/CodexCatalog.asset";
    private static readonly string[] Levels = { "C1_15", "C1_16", "C1_17" };
    private static readonly string[] CodexRows = { "Lichenhide" };

    public static string Run()
    {
        var report = new StringBuilder();
        report.Append(ProjectGenerator.ApplyCampaignLevels(Levels));
        report.Append(ProjectGenerator.ApplyLookVariants(Levels));
        report.Append("landmarks on the C1 sets: ").Append(BlenderEnvironmentBuilder.RebuildLandmarks("C1")).AppendLine();
        report.Append(AddCodexRows());
        return report.ToString();
    }

    // The full generator lists every creature of the bestiary; without it a new creature's row is appended here.
    private static string AddCodexRows()
    {
        var codex = AssetDatabase.LoadAssetAtPath<CodexCatalog>(CodexPath);
        var so = new SerializedObject(codex);
        SerializedProperty enemies = so.FindProperty("_enemies");
        int added = 0;
        foreach (string id in CodexRows)
        {
            var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"Assets/_Project/Data/Enemies/{id}.asset");
            bool listed = false;
            for (int i = 0; i < enemies.arraySize; i++)
            {
                listed |= enemies.GetArrayElementAtIndex(i).objectReferenceValue == enemy;
            }

            if (enemy != null && !listed)
            {
                enemies.arraySize++;
                enemies.GetArrayElementAtIndex(enemies.arraySize - 1).objectReferenceValue = enemy;
                added++;
            }
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(codex);
        AssetDatabase.SaveAssets();
        return $"codex: {added} row(s) added, {enemies.arraySize} creatures\n";
    }
}

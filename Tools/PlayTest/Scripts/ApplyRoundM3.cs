using UnityEditor;

/// <summary>
/// S5 round M3 without the full generator: the Acid Sprayer's film at 5.5 % (8 % from "Stronger reagent"), the
/// combat rules with the Regrowing reference fight and the sprayer's two duels, and the hero art's wide blade parts
/// (Wide Slash wears the forked emitter; BlenderStoryBuilder writes the same on a rebuild). The sprayer and the
/// rules are in the calibration's input hash: re-stamp after it (r88b_restamp.sh). Run:
/// bash Tools/PlayTest/stage.sh run ApplyRoundM3.cs ApplyRoundM3.Run
/// </summary>
public static class ApplyRoundM3
{
    public static string Run()
    {
        string report = Game.Editor.ProjectGenerator.ApplyRoundM2Data();
        var rules = Game.Editor.ProjectGenerator.CreateCombatRules();
        report += $"Combat rules: {rules.Duels.Length} duel(s)\n";
        foreach (string guid in AssetDatabase.FindAssets("t:HeroArtDefinition"))
        {
            var art = AssetDatabase.LoadAssetAtPath<Game.Hero.HeroArtDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            var so = new SerializedObject(art);
            Write(so.FindProperty("_wideBladeParts"), Game.Editor.BlenderStoryCatalog.WideBladeParts);
            Write(so.FindProperty("_plainBladeParts"), Game.Editor.BlenderStoryCatalog.PlainBladeParts);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(art);
            report += art.name + ": wide blade parts written\n";
        }

        AssetDatabase.SaveAssets();
        return report;
    }

    private static void Write(SerializedProperty array, string[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            array.GetArrayElementAtIndex(i).stringValue = values[i];
        }
    }
}

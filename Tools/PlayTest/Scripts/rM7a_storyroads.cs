using System.Text;
using Game.Levels;
using UnityEditor;

/// <summary>
/// S5 round M7a: a story trigger on a road (RouteChanged) was saved without its road, so its words never came (levels 17
/// and 19). The generator writes it now; this sets the same value on a level that is not made again in this round.
/// </summary>
public static class rM7aStoryRoads
{
    public static string Run()
    {
        var text = new StringBuilder();
        foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinition", new[] { "Assets/_Project/Data/Levels" }))
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if (level.Routes.Length != 1) continue;
            var so = new SerializedObject(level);
            SerializedProperty list = so.FindProperty("_story");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty trigger = list.GetArrayElementAtIndex(i);
                if (trigger.FindPropertyRelative("Kind").intValue != (int)StoryTriggerKind.RouteChanged) continue;
                SerializedProperty path = trigger.FindPropertyRelative("PathIndex");
                text.Append(level.name).Append(": path ").Append(path.intValue).Append(" -> ").Append(level.Routes[0].PathIndex).Append("; ");
                path.intValue = level.Routes[0].PathIndex;
            }

            if (so.ApplyModifiedPropertiesWithoutUndo()) AssetDatabase.SaveAssetIfDirty(level);
        }

        return text.ToString();
    }
}

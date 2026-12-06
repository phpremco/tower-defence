using Game.Core;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Writes the stops of the Gravemaw's rise scenes, and nothing else. Safe to run again. The boss generator does not
    /// set these fields, so a regenerate keeps them.
    /// </summary>
    public static class BossSceneData
    {
        private const string GravemawPath = "Assets/_Project/Data/Enemies/Bosses/GravemawBoss.asset";

        // Frame 26 at 30 a second: reared up, before the throw (frame 30) and before the body travels (frame 34).
        private const float GravemawShowTo = 26f / 30f;

        [MenuItem("Tools/Generate/Boss scene stops")]
        public static void Apply()
        {
            var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>(GravemawPath);
            if (boss == null)
            {
                Debug.LogError($"BossSceneData: no boss at {GravemawPath}.");
                return;
            }

            var so = new SerializedObject(boss);
            SerializedProperty stops = so.FindProperty("_scene._stops");
            stops.arraySize = 1;
            SerializedProperty stop = stops.GetArrayElementAtIndex(0);
            // intValue and not enumValueIndex: the role's number is stored, not its place in the list.
            stop.FindPropertyRelative("Clip").intValue = (int)ModelClipRole.SurfaceThrow;
            stop.FindPropertyRelative("ShowTo").floatValue = GravemawShowTo;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(boss);
        }
    }
}

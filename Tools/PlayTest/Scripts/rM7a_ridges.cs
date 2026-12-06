using System.Reflection;
using System.Text;
using Game.Levels;
using UnityEngine;

/// <summary>S5 round M7a: which far silhouettes of which levels lie end-on to the camera and are turned (reads only).</summary>
public static class rM7aRidges
{
    public static string Run()
    {
        var text = new StringBuilder();
        MethodInfo endOn = typeof(EnvironmentKitBuilder).GetMethod("StandsEndOn", BindingFlags.Static | BindingFlags.NonPublic);
        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:LevelDefinition", new[] { "Assets/_Project/Data/Levels" }))
        {
            var level = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
            EnvironmentSet set = level.Theme != null ? level.Theme.Environment : null;
            if (set == null || set.Silhouettes.Length == 0) continue;
            text.Append(level.name).Append(':');
            for (int i = 0; i < set.SilhouetteCount; i++)
            {
                EnvironmentMesh piece = set.Silhouettes[(int)(TerrainNoise.Hash(i, 7, 31) * set.Silhouettes.Length) % set.Silhouettes.Length];
                float yaw = TerrainNoise.Hash(i, 7, 32) * 360f;
                text.Append(' ').Append(piece.Mesh.name.Replace("Silhouette_", "")).Append(piece.Contact).Append((bool)endOn.Invoke(null, new object[] { piece, yaw }) ? " TURNED" : "");
            }

            text.Append('\n');
        }

        return text.ToString();
    }
}

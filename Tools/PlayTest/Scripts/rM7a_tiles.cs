using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Game.Levels;
using UnityEngine;

/// <summary>S5 round M7a: every piece the causeway builder lays on every level (mesh, place), to Logs/rM7a_tiles.txt; runs on older code too.</summary>
public static class rM7aTiles
{
    public static string Run()
    {
        var lines = new List<string>();
        var text = new StringBuilder();
        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:LevelDefinition", new[] { "Assets/_Project/Data/Levels" }))
        {
            var level = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
            if (level == null || level.Theme == null || level.Theme.Environment == null) continue;
            var holder = new GameObject("tiles");
            EnvironmentInstancer instancer = EnvironmentInstancer.Create(holder.transform);
            int placed = CausewayBuilder.Build(level, level.Theme.Environment, instancer, false);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            foreach (object batch in (IEnumerable)typeof(EnvironmentInstancer).GetField("_batches", flags).GetValue(instancer))
            {
                var mesh = (Mesh)batch.GetType().GetField("Mesh", flags).GetValue(batch);
                foreach (Matrix4x4 m in (IEnumerable)batch.GetType().GetField("Building", flags).GetValue(batch))
                {
                    Vector3 p = m.GetColumn(3);
                    lines.Add($"{level.name} {mesh.name} cell {level.Grid.WorldToCell(p)} at {p.ToString("0.000")} turn {m.rotation.eulerAngles.ToString("0.0")} scale {m.lossyScale.ToString("0.000")}");
                }
            }

            if (placed > 0) text.Append(level.name).Append(": ").Append(placed).Append(" tiles; ");
            Object.DestroyImmediate(holder);
        }

        lines.Sort(System.StringComparer.Ordinal);
        System.IO.File.WriteAllLines("Logs/rM7a_tiles.txt", lines);
        return text.ToString() + lines.Count + " pieces";
    }
}

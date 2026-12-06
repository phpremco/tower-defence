using System.Collections.Generic;
using System.Text;
using Game.Levels;
using UnityEngine;

/// <summary>S5 round M7a: how many road rungs each level reads as a bridge at a shore of two cells and of one.</summary>
public static class rM7aCauseway
{
    public static string Run()
    {
        var text = new StringBuilder();
        for (int n = 1; n <= 20; n++)
        {
            string key = $"C1_{n:00}";
            var level = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");
            if (level == null) continue;
            text.Append(key).Append(": ").Append(Count(level, 2)).Append(" / ").Append(Count(level, 1)).Append('\n');
        }
        return text.ToString();
    }

    private static int Count(LevelDefinition level, int shore)
    {
        var done = new HashSet<Vector2Int>();
        int count = 0;
        foreach (Vector2Int cell in level.Road.Cells)
        {
            if (level.Road.IsPlaza(cell)) continue;
            Vector2Int[] rung = level.Road.Rung(cell);
            if (rung.Length < 2 || !done.Add(rung[0])) continue;
            Vector2Int across = rung[rung.Length - 1] - rung[rung.Length - 2];
            bool left = false, right = false;
            for (int i = 1; i <= shore; i++)
            {
                left |= level.ViewTerrain.IsLiquid(rung[0] - across * i);
                right |= level.ViewTerrain.IsLiquid(rung[rung.Length - 1] + across * i);
            }
            if (left && right) count++;
        }
        return count;
    }
}

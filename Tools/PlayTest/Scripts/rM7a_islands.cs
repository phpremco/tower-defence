using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

/// <summary>S5 round M7a: the larger atlas islands of the lava fall in the lower left of its sheet, where its streams are painted.</summary>
public static class rM7aIslands
{
    public static string Run()
    {
        var set = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.LevelDefinition>("Assets/_Project/Data/Levels/Level_C1_18.asset").Theme.Environment;
        var piece = set.Landmark("LavaFall");
        Mesh mesh = piece.Mesh;
        Vector3[] v = mesh.vertices; Vector2[] uv = mesh.uv; int[] t = mesh.triangles;
        var weld = new Dictionary<(int, int), int>();
        var root = new int[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var key = (Mathf.RoundToInt(uv[i].x * 4096), Mathf.RoundToInt(uv[i].y * 4096));
            if (!weld.TryGetValue(key, out int first)) { weld[key] = i; first = i; }
            root[i] = first;
        }
        int Find(int a) { while (root[a] != a) a = root[a] = root[root[a]]; return a; }
        for (int i = 0; i < t.Length; i += 3) { int a = Find(t[i]); root[Find(t[i + 1])] = a; root[Find(t[i + 2])] = Find(a); }
        var text = new StringBuilder();
        foreach (var g in Enumerable.Range(0, t.Length / 3).GroupBy(i => Find(t[i * 3])).OrderByDescending(g => g.Count()).Take(40))
        {
            var ids = g.SelectMany(i => new[] { t[i * 3], t[i * 3 + 1], t[i * 3 + 2] }).ToArray();
            float u0 = ids.Min(i => uv[i].x), u1 = ids.Max(i => uv[i].x), v0 = ids.Min(i => uv[i].y), v1 = ids.Max(i => uv[i].y);
            var b = new Bounds(piece.Node.MultiplyPoint3x4(v[ids[0]]), Vector3.zero);
            foreach (int i in ids) b.Encapsulate(piece.Node.MultiplyPoint3x4(v[i]));
            text.Append($"{g.Count()} tris uv ({u0:0.00},{v0:0.00})-({u1:0.00},{v1:0.00}) pos {b.min.ToString("0.00")} {b.max.ToString("0.00")}\n");
        }
        return text.ToString();
    }
}

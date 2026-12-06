using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>S5 round M7a: the loose parts of the lava fall's mesh (welded by position): triangles and bounds in the piece's own frame.</summary>
public static class rM7aParts
{
    public static string Run()
    {
        var set = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.LevelDefinition>("Assets/_Project/Data/Levels/Level_C1_18.asset").Theme.Environment;
        var piece = set.Landmark("LavaFall");
        Mesh mesh = piece.Mesh;
        Vector3[] v = mesh.vertices;
        Vector2[] uv = mesh.uv;
        int[] t = mesh.triangles;
        var weld = new Dictionary<Vector3Int, int>();
        var root = new int[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var key = Vector3Int.RoundToInt(piece.Node.MultiplyPoint3x4(v[i]) * 2000f);
            if (!weld.TryGetValue(key, out int first)) { weld[key] = i; first = i; }
            root[i] = first;
        }
        int Find(int a) { while (root[a] != a) a = root[a] = root[root[a]]; return a; }
        for (int i = 0; i < t.Length; i += 3) { int a = Find(t[i]); root[Find(t[i + 1])] = a; root[Find(t[i + 2])] = Find(a); }
        var parts = new Dictionary<int, (int n, Bounds b, Bounds u)>();
        for (int i = 0; i < t.Length; i += 3)
        {
            int r = Find(t[i]);
            for (int k = 0; k < 3; k++)
            {
                Vector3 p = piece.Node.MultiplyPoint3x4(v[t[i + k]]);
                Vector3 q = uv[t[i + k]];
                if (!parts.TryGetValue(r, out var e)) e = (0, new Bounds(p, Vector3.zero), new Bounds(q, Vector3.zero));
                e.b.Encapsulate(p); e.u.Encapsulate(q); if (k == 0) e.n++;
                parts[r] = e;
            }
        }
        var text = new StringBuilder();
        text.Append(mesh.name).Append(" readable ").Append(mesh.isReadable).Append(" sub ").Append(mesh.subMeshCount).Append(" tris ").Append(t.Length / 3).Append(" mat ").Append(piece.MaterialFor(false).shader.name).Append('\n');
        foreach (var e in parts.Values) text.Append(e.n).Append(" min ").Append(e.b.min.ToString("0.00")).Append(" max ").Append(e.b.max.ToString("0.00")).Append(" uv ").Append(e.u.min.ToString("0.00")).Append(e.u.max.ToString("0.00")).Append('\n');
        return text.ToString();
    }
}

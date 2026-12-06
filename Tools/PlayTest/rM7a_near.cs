// S5 round M7a: the instanced pieces nearest a point ("x z radius" in rM7a_near_arg.txt): mesh, place, bounds (reads only).
var ic = System.Globalization.CultureInfo.InvariantCulture;
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/rM7a_near_arg.txt").Trim().Split(' ');
float x = float.Parse(a[0], ic), z = float.Parse(a[1], ic), radius = float.Parse(a[2], ic);
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
var sb = new System.Text.StringBuilder();
foreach (var inst in UnityEngine.Object.FindObjectsByType<Game.Levels.EnvironmentInstancer>(UnityEngine.FindObjectsSortMode.None))
foreach (object batch in (System.Collections.IEnumerable)typeof(Game.Levels.EnvironmentInstancer).GetField("_batches", flags).GetValue(inst))
{
    var mesh = (UnityEngine.Mesh)batch.GetType().GetField("Mesh", flags).GetValue(batch);
    var all = (UnityEngine.Matrix4x4[])batch.GetType().GetField("All", flags).GetValue(batch) ?? (UnityEngine.Matrix4x4[])batch.GetType().GetField("Matrices", flags).GetValue(batch);
    if (all == null) continue;
    var shown = (UnityEngine.Matrix4x4[])batch.GetType().GetField("Matrices", flags).GetValue(batch);
    foreach (var m in all)
    {
        var b = UnityEngine.GeometryUtility.CalculateBounds(new[] { mesh.bounds.min, mesh.bounds.max, new UnityEngine.Vector3(mesh.bounds.min.x, mesh.bounds.max.y, mesh.bounds.min.z), new UnityEngine.Vector3(mesh.bounds.max.x, mesh.bounds.min.y, mesh.bounds.max.z) }, m);
        float dx = b.center.x - x, dz = b.center.z - z;
        if (dx * dx + dz * dz < radius * radius && b.size.magnitude > 2.5f) sb.Append(mesh.name).Append(" centre ").Append(b.center.ToString("0.0")).Append(" size ").Append(b.size.ToString("0.0")).Append(" shown ").Append(shown != null ? shown.Length : 0).Append('/').Append(all.Length).Append("; ");
    }
}
return sb.ToString();

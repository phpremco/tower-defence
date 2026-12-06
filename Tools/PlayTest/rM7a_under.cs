// S5 round M7a: which renderers stand over a point of the still that was last aimed (reads only). Tools/PlayTest/rM7a_under_arg.txt:
// "x z size px py w h": the aim of the still and a pixel of it. Prints the renderers whose bounds the ray through it meets.
var ic = System.Globalization.CultureInfo.InvariantCulture;
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/rM7a_under_arg.txt").Trim().Split(' ');
System.Func<int, float> f = i => float.Parse(a[i], ic);
var camera = UnityEngine.Camera.main;
var forward = camera.transform.forward;
float size = f(2), w = f(5), h = f(6);
var point = new UnityEngine.Vector3(f(0), 0f, f(1));
var at = point - forward * (camera.transform.position.y / -forward.y);
var origin = at + camera.transform.right * ((f(3) / w - 0.5f) * 2f * size * w / h) + camera.transform.up * ((0.5f - f(4) / h) * 2f * size);
var ray = new UnityEngine.Ray(origin - forward * 60f, forward);
var ground = origin + forward * (origin.y / -forward.y);
var found = new System.Collections.Generic.List<(float, string)>();
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None))
{
    if (!r.enabled || !r.bounds.IntersectRay(ray, out float d)) continue;
    var t = r.transform; string name = t.name;
    for (int k = 0; k < 3 && t.parent != null; k++) { t = t.parent; name = t.name + "/" + name; }
    found.Add((r.bounds.size.magnitude, name + " [" + (r.sharedMaterial != null ? r.sharedMaterial.name + " " + r.sharedMaterial.shader.name + " q" + r.sharedMaterial.renderQueue : "-") + "] " + r.bounds.center.ToString("0.0") + " size " + r.bounds.size.ToString("0.0")));
}
foreach (var inst in UnityEngine.Object.FindObjectsByType<Game.Levels.EnvironmentInstancer>(UnityEngine.FindObjectsSortMode.None))
foreach (object batch in (System.Collections.IEnumerable)typeof(Game.Levels.EnvironmentInstancer).GetField("_batches", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(inst))
{
    var mesh = (UnityEngine.Mesh)batch.GetType().GetField("Mesh").GetValue(batch);
    var all = (UnityEngine.Matrix4x4[])batch.GetType().GetField("All").GetValue(batch);
    if (all == null) continue;
    foreach (var m in all)
    {
        var local = new UnityEngine.Ray(m.inverse.MultiplyPoint3x4(ray.origin), m.inverse.MultiplyVector(ray.direction));
        if (!mesh.bounds.IntersectRay(local)) continue;
        found.Add((-1000f + m.lossyScale.x, "PIECE " + mesh.name + " at " + ((UnityEngine.Vector3)m.GetColumn(3)).ToString("0.0") + " scale " + m.lossyScale.ToString("0.00") + " mesh " + mesh.bounds.size.ToString("0.0")));
    }
}
found.Sort((x, y) => x.Item1.CompareTo(y.Item1));
var sb = new System.Text.StringBuilder("ground " + ground.ToString("0.0") + "; ");
for (int i = 0; i < found.Count && i < 18; i++) sb.Append(found[i].Item2).Append("; ");
return sb.ToString().Replace('"', ' ');

// S5 round M4f: the scene fog, and every renderer whose material's shader takes no fog or whose name says liquid, ice or fall.
var inv = System.Globalization.CultureInfo.InvariantCulture;
var sb = new System.Text.StringBuilder();
sb.Append("fog ").Append(UnityEngine.RenderSettings.fog).Append(" density ").Append(UnityEngine.RenderSettings.fogDensity.ToString("0.000", inv)).Append(" colour ").Append(UnityEngine.RenderSettings.fogColor);
var seen = new System.Collections.Generic.HashSet<string>();
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None))
{
    string path = r.name + "<" + (r.transform.parent != null ? r.transform.parent.name : "") + ">";
    string low = path.ToLowerInvariant();
    if (!(low.Contains("liquid") || low.Contains("ice") || low.Contains("lake") || low.Contains("fall") || low.Contains("overlay") || low.Contains("water") || low.Contains("sheet"))) continue;
    var m = r.sharedMaterial;
    string key = path + " " + (m != null ? m.shader.name + " q" + m.renderQueue : "null");
    if (seen.Add(key)) sb.Append(" | ").Append(key).Append(" @").Append(r.bounds.center.x.ToString("0.0", inv)).Append(",").Append(r.bounds.center.z.ToString("0.0", inv)).Append(" ").Append(r.bounds.size.x.ToString("0.0", inv)).Append("x").Append(r.bounds.size.z.ToString("0.0", inv));
}
return sb.ToString();

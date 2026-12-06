// S5 round M7b-1: samples a Gravemaw clip (edit mode): each bone's forward (z) and height per few frames, in model units.
var ic = System.Globalization.CultureInfo.InvariantCulture;
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/rM7b1_clip_arg.txt").Trim().Split(' ');
var art = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Core.ModelArtDefinition>("Assets/_Project/Data/Art/Gravemaw.asset");
Game.Core.ModelClip clip = null;
foreach (var c in art.Clips) if (c.Role.ToString() == a[0]) clip = c;
if (clip == null) return "no clip";
var prefabProp = typeof(Game.Core.ModelArtDefinition).GetProperties();
UnityEngine.GameObject prefab = null;
foreach (var p in prefabProp) if (p.PropertyType == typeof(UnityEngine.GameObject)) { var g = (UnityEngine.GameObject)p.GetValue(art); if (g != null && prefab == null) prefab = g; }
var go = UnityEngine.Object.Instantiate(prefab);
var sb = new System.Text.StringBuilder(prefab.name + " len " + clip.Length.ToString(ic) + " scale " + go.transform.localScale + " | ");
int every = int.Parse(a[1]);
if (a.Length < 3) { foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>()) sb.Append(t.name).Append(","); UnityEngine.Object.DestroyImmediate(go); return sb.ToString(); }
for (int f = 0; f <= clip.Length * 30f + 0.01f; f += every)
{
    clip.Clip.SampleAnimation(go, f / 30f);
    sb.Append("f").Append(f);
    for (int i = 2; i < a.Length; i++)
        foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>())
            if (t.name == a[i]) { sb.Append(" ").Append(t.position.x.ToString("0.00", ic)).Append("/").Append(t.position.z.ToString("0.00", ic)).Append("^").Append(t.position.y.ToString("0.00", ic)); break; }
    sb.Append("; ");
}
UnityEngine.Object.DestroyImmediate(go);
return sb.ToString();

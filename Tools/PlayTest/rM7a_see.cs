// S5 round M7a (rM7a_see_arg.txt): "where" prints the middle of the living prowlers; "prowlers" shows only their bodies (no bars,
// no shadows), "none" no creature, "all" everything again.
string what = System.IO.File.ReadAllText("Tools/PlayTest/rM7a_see_arg.txt").Trim();
var ic = System.Globalization.CultureInfo.InvariantCulture;
var mid = UnityEngine.Vector3.zero; int n = 0;
foreach (var e in UnityEngine.Object.FindObjectsByType<Game.Enemies.Enemy>(UnityEngine.FindObjectsSortMode.None))
{
    if (!e.IsAlive || !e.gameObject.activeInHierarchy) continue;
    bool prowler = e.Definition.name == "Prowler";
    if (prowler) { mid += e.Position; n++; }
    foreach (var r in e.GetComponentsInChildren<UnityEngine.Renderer>(true))
        r.forceRenderingOff = what != "all" && what != "where" && (what == "none" || !prowler || !(r is UnityEngine.SkinnedMeshRenderer));
}
mid /= UnityEngine.Mathf.Max(1, n);
return mid.x.ToString("0.0", ic) + " " + mid.z.ToString("0.0", ic) + " prowlers " + n;

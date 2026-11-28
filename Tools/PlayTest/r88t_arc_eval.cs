// Round 88t: how far the root of every arc in the air stands from the bone its boss fires from (the art's beam
// socket, "Core" on the Core Wisp), and how far that bone has moved since the first call (Tools/PlayTest/r88t_arc_mark.txt).
var inv = System.Globalization.CultureInfo.InvariantCulture;
UnityEngine.Transform core = null;
foreach (var view in UnityEngine.Object.FindObjectsByType<Game.Enemies.BossAbilityView>(UnityEngine.FindObjectsSortMode.None))
{
    var enemyView = view.GetComponent<Game.Enemies.EnemyView>();
    core = enemyView != null ? enemyView.FindBeamSocket() : null;
    if (core == null) core = view.transform;
}
if (core == null) return "no boss";
string markPath = "Tools/PlayTest/r88t_arc_mark.txt";
UnityEngine.Vector3 first = core.position;
if (System.IO.File.Exists(markPath))
{
    var m = System.IO.File.ReadAllText(markPath).Trim().Split(' ');
    first = new UnityEngine.Vector3(float.Parse(m[0], inv), float.Parse(m[1], inv), float.Parse(m[2], inv));
}
else System.IO.File.WriteAllText(markPath, core.position.x.ToString(inv) + " " + core.position.y.ToString(inv) + " " + core.position.z.ToString(inv));
int arcs = 0; float worst = 0f;
foreach (var line in UnityEngine.Object.FindObjectsByType<UnityEngine.LineRenderer>(UnityEngine.FindObjectsSortMode.None))
{
    if (line.name != "Arc" || !line.gameObject.activeInHierarchy) continue;
    arcs++;
    worst = UnityEngine.Mathf.Max(worst, UnityEngine.Vector3.Distance(line.GetPosition(0), core.position));
}
return "arcs " + arcs + ", root off the core by at most " + worst.ToString("0.000", inv) + ", core moved " + UnityEngine.Vector3.Distance(first, core.position).ToString("0.000", inv) + " since the volley";

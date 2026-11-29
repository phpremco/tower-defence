// S5 round M6b: the spans' warning pools (RouteSpanView): each holder's children, active or not, and the routes' nearness.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var sb = new System.Text.StringBuilder("wave " + c.WaveNumber + ": ");
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{
    if (t.name != "SpanWarning") continue;
    sb.Append("[holder active ").Append(t.gameObject.activeInHierarchy).Append(" children ").Append(t.childCount);
    foreach (UnityEngine.Transform child in t) sb.Append(' ').Append(child.name).Append('=').Append(child.gameObject.activeSelf);
    sb.Append("] ");
}

foreach (var w in c.Routes.Windows) sb.Append("road ").Append(w.PathIndex).Append(" nearness ").Append(c.Routes.Nearness(w, c.WaveNumber)).Append(' ');
return sb.ToString();

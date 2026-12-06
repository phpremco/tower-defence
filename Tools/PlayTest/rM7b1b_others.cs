// S5 round M7b-1b: every creature but the boss: kind, cell, road progress, road still ahead, and its next waypoint's cell.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var t = new System.Text.StringBuilder();
var ic = System.Globalization.CultureInfo.InvariantCulture;
foreach (var e in UnityEngine.Object.FindObjectsByType<Game.Enemies.Enemy>(UnityEngine.FindObjectsSortMode.None))
{
    if (!e.IsAlive) continue;
    var route = e.RemainingRoute();
    var next = route.Length > 1 ? route[1] : route[0];
    t.Append(e.Definition.name + " at " + (e.Position.x + 21.5f).ToString("0.0", ic) + "," + (e.Position.z + 11.5f).ToString("0.0", ic) + " road " + c.Level.Road.IsRoad(c.Level.Grid.WorldToCell(e.Position)) + " prog " + e.PathProgress.ToString("0.0", ic) + " left " + e.DistanceToGoal.ToString("0.0", ic) + " next " + (next.x + 21.5f).ToString("0.0", ic) + "," + (next.z + 11.5f).ToString("0.0", ic) + " of " + (route.Length - 1) + "; ");
}
return t.ToString();

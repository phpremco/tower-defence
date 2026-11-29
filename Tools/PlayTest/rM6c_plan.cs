// rM6c: why the Gravemaw's dive from the rig to the road's start finds no way (PlanCrack's steps, reported).
var brain = UnityEngine.Object.FindAnyObjectByType<Game.Bosses.ContinentBossBrain>();
if (brain == null) { return "no boss"; }
var field = (Game.Bosses.BossField)typeof(Game.Bosses.ContinentBossBrain).GetField("_field", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(brain);
var level = field.Level;
var road = level.MainRoad;
var sb = new System.Text.StringBuilder();
float share = brain.Boss.Burrow.ReturnToRoadShare;
int index = UnityEngine.Mathf.Clamp(UnityEngine.Mathf.RoundToInt(share * (road.Length - 1)), 0, road.Length - 1);
sb.Append("road points ").Append(road.Length).Append(" index ").Append(index).Append(" cell ").Append(road[index]);
var dest = level.Road.CentreOf(road[index]);
var along = level.Road.DirectionAt(field.Grid.WorldToCell(dest));
sb.Append(" dest ").Append(dest.ToString("0.0")).Append(" along ").Append(along.ToString("0"));
for (float d = 4f * field.Grid.CellSize; d > 1f; d -= field.Grid.CellSize)
{
    var at = dest + along * d;
    var cell = field.Grid.WorldToCell(at);
    sb.Append(" | d").Append(d.ToString("0")).Append(" cell ").Append(cell).Append(" in ").Append(field.Grid.Contains(cell)).Append(" road ").Append(field.Grid.Contains(cell) && level.Road.IsRoad(cell)).Append(" clear ").Append(Game.Bosses.BossRoutes.Clear(field, at, at + along * 3f));
}
sb.Append(" rig ").Append(field.RigPosition.ToString("0.0")).Append(" pos ").Append(brain.transform.position.ToString("0.0"));
var pts = new System.Collections.Generic.List<UnityEngine.Vector3>();
sb.Append(" crack ").Append(Game.Bosses.BossRoutes.Crack(field, brain.transform.position, dest + along * 3f, brain.Boss.Burrow.QuicksandFactor, pts)).Append(" pts ").Append(pts.Count);
var centres = new UnityEngine.Vector3[road.Length];
for (int i = 0; i < road.Length; i++) { centres[i] = level.Road.CentreOf(road[i]); }
bool leg = Game.Bosses.RoadLeg.LeavingNearest(centres, dest, out UnityEngine.Vector3 turn, out UnityEngine.Vector3 heading, out float legLength);
sb.Append(" || leg ").Append(leg).Append(" turn ").Append(turn.ToString("0.0")).Append(" heading ").Append(heading.ToString("0.0")).Append(" len ").Append(legLength.ToString("0.0"));
foreach (float travel in new[] { 1f, 3f, 5f, 8f })
{
    bool on = Game.Bosses.BossRoutes.SurfaceOnRoad(field, turn, heading, UnityEngine.Mathf.Min(4f, legLength), travel, out UnityEngine.Vector3 pivot);
    sb.Append(" travel ").Append(travel).Append(" on ").Append(on).Append(" pivot ").Append(pivot.ToString("0.0"));
    if (on) { sb.Append(" crack ").Append(Game.Bosses.BossRoutes.Crack(field, brain.transform.position, pivot + heading * 2f, brain.Boss.Burrow.QuicksandFactor, pts)); }
}
for (int i = 0; i < road.Length; i++) { sb.Append(" wp").Append(road[i]); }
return sb.ToString();


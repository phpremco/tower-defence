// S5 round M7b-1b: the old return dive's numbers, step by step (BurrowSignature.RoadPoint and PlanCrack), on the level now played.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var ic = System.Globalization.CultureInfo.InvariantCulture;
var director = UnityEngine.Object.FindAnyObjectByType<Game.Bosses.BossDirector>();
var field = (Game.Bosses.BossField)typeof(Game.Bosses.BossDirector).GetMethod("Field", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(director, null);
field.Refresh();
var level = c.Level;
var power = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Enemies.EnemyDefinition>("Assets/_Project/Data/Enemies/Gravemaw.asset").Boss.Burrow;
var road = level.MainRoad;
float raw = power.ReturnToRoadShare * (road.Length - 1);
int index = UnityEngine.Mathf.RoundToInt(raw);
var from = level.Road.CentreOf(road[index]);
var landings = new Game.Levels.BurrowLandings(level, power.SpotBesideRoad, power.GateClearance);
var art = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Core.ModelArtDefinition>("Assets/_Project/Data/Art/Gravemaw.asset");
float forward = art.Clips[art.IndexOf(Game.Core.ModelClipRole.SurfaceThrow)].EndOffset.x * 0.8f;
System.Func<UnityEngine.Vector3, string> on = p => "(" + (p.x + 21.5f).ToString("0.00", ic) + "," + (p.z + 11.5f).ToString("0.00", ic) + ") road " + landings.Road.Project(p, out float off).ToString("0.00", ic);
var t = new System.Text.StringBuilder();
t.Append("waypoints " + road.Length + ", road length " + landings.Road.Length.ToString("0.00", ic) + ", share x length " + (power.ReturnToRoadShare * landings.Road.Length).ToString("0.00", ic));
t.Append("; share x (waypoints-1) " + raw.ToString("0.00", ic) + " -> waypoint " + index + " " + road[index] + " = " + on(from));
var along = level.Road.DirectionAt(field.Grid.WorldToCell(from));
bool ahead = Game.Bosses.BossRoutes.SurfaceOnRoad(field, from, along, 4f, forward, out var pivot);
t.Append("; direction there " + along + ", surface ahead of it: " + ahead);
if (!ahead)
{
    var centres = new UnityEngine.Vector3[road.Length];
    for (int i = 0; i < road.Length; i++) centres[i] = level.Road.CentreOf(road[i]);
    bool leaving = Game.Bosses.RoadLeg.LeavingNearest(centres, from, out var turn, out along, out float leg);
    bool found = Game.Bosses.BossRoutes.SurfaceOnRoad(field, turn, along, UnityEngine.Mathf.Min(4f, leg), forward, out pivot);
    t.Append("; leaving leg " + leaving + " from " + on(turn) + " heading " + along + " length " + leg + ", searched from 4 ahead: " + found);
}
t.Append("; comes up at " + on(pivot) + "; its clip carries it " + forward.ToString("0.00", ic) + " to " + on(pivot + along * forward));
bool back = landings.TryReturn(power.ReturnToRoadShare, out var landing);
t.Append("; NEW return landing: " + (back ? "spot " + level.BurrowSpots[landing.Spot] + " stand " + on(landing.Stand) + " rock " + on(landing.Rock.Value) : "none"));
foreach (var l in landings.All) t.Append("; spot " + level.BurrowSpots[l.Spot] + " road " + l.Progress.ToString("0.00", ic));
for (float g = landings.NextGateAfter(0f); !float.IsInfinity(g); g = landings.NextGateAfter(g)) t.Append("; gate " + g.ToString("0.00", ic));
return t.ToString();

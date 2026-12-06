// S5 round M7a: where the Gravemaw really comes up for each burrow spot (view check, reads only).
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var ic = System.Globalization.CultureInfo.InvariantCulture;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var director = UnityEngine.Object.FindAnyObjectByType<Game.Bosses.BossDirector>();
var field = (Game.Bosses.BossField)typeof(Game.Bosses.BossDirector).GetMethod("Field", flags).Invoke(director, null);
field.Refresh();
var level = c.Level;
var sb = new System.Text.StringBuilder();
foreach (var spot in level.BurrowSpots)
{
    UnityEngine.Vector3 from = level.Grid.CellToWorld(spot);
    UnityEngine.Vector3 along = level.Road.DirectionAt(spot);
    UnityEngine.Vector3 pivot;
    bool ok = Game.Bosses.BossRoutes.SurfaceOnRoad(field, from, along, 4f, 3.45f, out pivot);
    var end = pivot + along * 3.45f;
    sb.Append(spot).Append(" along ").Append(along).Append(ok ? " pivot cell " : " NO pivot ").Append(level.Grid.WorldToCell(pivot)).Append(" end cell ").Append(level.Grid.WorldToCell(end)).Append(" road ").Append(level.Road.IsRoad(level.Grid.WorldToCell(end))).Append("; ");
}
return sb.ToString();

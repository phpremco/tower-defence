// S5 round M7a: what the bosses see of the decor: every formation, the climb layer and the ground, to Logs/rM7a_climb_<level>.txt
// (reads only; the same file runs on older code, so two dumps can be compared).
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var ic = System.Globalization.CultureInfo.InvariantCulture;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var director = UnityEngine.Object.FindAnyObjectByType<Game.Bosses.BossDirector>();
var field = (Game.Bosses.BossField)typeof(Game.Bosses.BossDirector).GetMethod("Field", flags).Invoke(director, null);
var lines = new System.Collections.Generic.List<string>();
int formations = 0;
foreach (var f in field.Decor.Formations)
{
    formations++;
    lines.Add("F " + field.Grid.WorldToCell(f.Centre) + " " + f.Contact + " at " + f.Centre.x.ToString("0.000", ic) + " " + f.Centre.z.ToString("0.000", ic) + " top " + f.Top.ToString("0.000", ic) + " r " + f.PlanRadius.ToString("0.000", ic) + (field.Grid.Contains(field.Grid.WorldToCell(f.Centre)) ? " field" : " outside"));
}
lines.Sort(System.StringComparer.Ordinal);
var size = field.Grid.Size;
for (int y = 0; y < size.y; y++)
    for (int x = 0; x < size.x; x++)
    {
        var cell = new UnityEngine.Vector2Int(x, y);
        lines.Add("C " + cell + " " + field.Climb.KindAt(cell) + " h " + field.Climb.HeightAt(cell).ToString("0.000", ic) + " decor " + field.Climb.DecorTopAt(cell).ToString("0.000", ic) + " ground " + field.GroundAt(field.Grid.CellToWorld(cell)).ToString("0.000", ic));
    }
lines.Add("RIG " + field.HasRig + " " + field.RigPosition);
System.IO.File.WriteAllLines("Logs/rM7a_climb_" + c.Level.name + ".txt", lines);
return c.Level.name + ": " + formations + " formations, " + size;

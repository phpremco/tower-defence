// rM6c: builds the first available gun on every buildable cell of the rectangles in Tools/PlayTest/rM6c_wall_arg.txt
// ("x0 y0 x1 y1" per line) through the real placement path: a dense field for the Gravemaw's dives.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var placement = UnityEngine.Object.FindAnyObjectByType<Game.Levels.PlacementController>();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var type = typeof(Game.Levels.PlacementController);
var towers = (System.Collections.Generic.Dictionary<UnityEngine.Vector2Int, Game.Towers.Tower>)type.GetField("_towers", flags).GetValue(placement);
Game.Towers.TowerDefinition definition = c.AvailableTowers[0];
int built = 0;
foreach (string line in System.IO.File.ReadAllLines("Tools/PlayTest/rM6c_wall_arg.txt"))
{
    string[] p = line.Trim().Split(' ');
    if (p.Length < 4) continue;
    for (int x = int.Parse(p[0]); x <= int.Parse(p[2]); x++)
    {
        for (int y = int.Parse(p[1]); y <= int.Parse(p[3]); y++)
        {
            var at = new UnityEngine.Vector2Int(x, y);
            if (towers.ContainsKey(at) || !(bool)type.GetMethod("CanBuildTower", flags).Invoke(placement, new object[] { at })) continue;
            c.Wallet.Add(definition.BuildCost);
            c.SelectedPlacedTower = null;
            type.GetField("_cursor", flags).SetValue(placement, at);
            c.SelectTower(definition);
            type.GetMethod("TryPlace", flags).Invoke(placement, null);
            if (towers.ContainsKey(at)) built++;
        }
    }
}
c.SelectTower(null);
c.Mode = Game.Levels.PlacementMode.Browsing;
type.GetMethod("Refresh", flags).Invoke(placement, null);
return "built " + built;

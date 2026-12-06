// S5 round M7b-2: Remco's own guns of Drillhead Prime, through the real placement path (rM7b1_guns.cs with a kind and
// a number of upgrades per gun). rM7b2_guns_arg.txt: one gun per line, "x y Kind upgrades" (Kind is the asset name of a
// gun the level offers; upgrades 0 to 2). Lines that start with # are skipped. A refused cell or an unknown kind is named.
// UNTESTED as written (prepared outside Unity): it differs from rM7b1_guns.cs only in how a line is read.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var placement = UnityEngine.Object.FindAnyObjectByType<Game.Levels.PlacementController>();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var type = typeof(Game.Levels.PlacementController);
var towers = (System.Collections.Generic.Dictionary<UnityEngine.Vector2Int, Game.Towers.Tower>)type.GetField("_towers", flags).GetValue(placement);
string[] lines = System.IO.File.ReadAllLines("Tools/PlayTest/rM7b2_guns_arg.txt");
var text = new System.Text.StringBuilder();
int built = 0, spent = 0, upgraded = 0;
for (int i = 0; i < lines.Length; i++)
{
    string line = lines[i].Trim();
    if (line.Length == 0 || line[0] == '#') continue;
    string[] p = line.Split(' ');
    if (p.Length < 4) { text.Append(" BADLINE@").Append(i + 1); continue; }
    var at = new UnityEngine.Vector2Int(int.Parse(p[0]), int.Parse(p[1]));
    int kind = -1;
    for (int k = 0; k < c.AvailableTowers.Count; k++) if (c.AvailableTowers[k].name == p[2]) kind = k;
    if (kind < 0) { text.Append(" UNKNOWN:").Append(p[2]); continue; }
    var definition = c.AvailableTowers[kind];
    int upgrades = int.Parse(p[3]);
    if (!(bool)type.GetMethod("CanBuildTower", flags).Invoke(placement, new object[] { at })) { text.Append(" REFUSED@").Append(at); continue; }
    c.Wallet.Add(definition.BuildCost);
    spent += definition.BuildCost;
    c.SelectedPlacedTower = null;
    type.GetField("_cursor", flags).SetValue(placement, at);
    c.SelectTower(definition);
    type.GetMethod("TryPlace", flags).Invoke(placement, null);
    if (!towers.TryGetValue(at, out var tower)) { text.Append(" FAILED@").Append(at); continue; }
    for (int u = 0; u < upgrades; u++) { tower.Upgrade(); upgraded++; }
    built++;
    text.Append(' ').Append(definition.name).Append('@').Append(at.x).Append(',').Append(at.y).Append('+').Append(upgrades);
}
c.SelectTower(null);
c.Mode = Game.Levels.PlacementMode.Browsing;
type.GetMethod("Refresh", flags).Invoke(placement, null);
return "built " + built + " upgrades " + upgraded + " build coins " + spent + ":" + text;

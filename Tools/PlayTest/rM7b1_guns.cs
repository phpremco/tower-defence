// S5 round M7b-1: the fixed guns of the sanity fight, through the real placement path. rM7b1_guns_arg.txt: first line
// "<upgrades per gun>", then "x y" per line; the kinds are the level's available guns in turn. Every cell is free on the
// old and the new map, so both fights have the same guns; a refused cell is named.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var placement = UnityEngine.Object.FindAnyObjectByType<Game.Levels.PlacementController>();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var type = typeof(Game.Levels.PlacementController);
var towers = (System.Collections.Generic.Dictionary<UnityEngine.Vector2Int, Game.Towers.Tower>)type.GetField("_towers", flags).GetValue(placement);
string[] lines = System.IO.File.ReadAllLines("Tools/PlayTest/rM7b1_guns_arg.txt");
int upgrades = int.Parse(lines[0].Trim());
var text = new System.Text.StringBuilder();
int n = 0;
for (int i = 1; i < lines.Length; i++)
{
    string[] p = lines[i].Trim().Split(' ');
    if (p.Length < 2) continue;
    var at = new UnityEngine.Vector2Int(int.Parse(p[0]), int.Parse(p[1]));
    var definition = c.AvailableTowers[n++ % c.AvailableTowers.Count];
    if (!(bool)type.GetMethod("CanBuildTower", flags).Invoke(placement, new object[] { at })) { text.Append(" REFUSED@").Append(at); continue; }
    c.Wallet.Add(definition.BuildCost);
    c.SelectedPlacedTower = null;
    type.GetField("_cursor", flags).SetValue(placement, at);
    c.SelectTower(definition);
    type.GetMethod("TryPlace", flags).Invoke(placement, null);
    if (!towers.TryGetValue(at, out var tower)) { text.Append(" FAILED@").Append(at); continue; }
    for (int u = 0; u < upgrades; u++) tower.Upgrade();
    text.Append(' ').Append(definition.name).Append('@').Append(at.x).Append(',').Append(at.y);
}
c.SelectTower(null);
c.Mode = Game.Levels.PlacementMode.Browsing;
type.GetMethod("Refresh", flags).Invoke(placement, null);
return "upgrades " + upgrades + ":" + text;

// S5 round M4e: builds guns beside the main road through the real placement path, for a play still with towers built
// and creatures walking (rM4e_stills.sh). Tools/PlayTest/rM4e_towers_arg.txt: "<count>". The guns are the level's own
// available towers in turn, every third road cell on both sides of the first gate.
int gateIndex = System.IO.File.Exists("Tools/PlayTest/rM4e_gate_arg.txt") ? int.Parse(System.IO.File.ReadAllText("Tools/PlayTest/rM4e_gate_arg.txt").Trim()) : 0;
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
int wanted = int.Parse(System.IO.File.ReadAllText("Tools/PlayTest/rM4e_towers_arg.txt").Trim());
var placement = UnityEngine.Object.FindAnyObjectByType<Game.Levels.PlacementController>();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var type = typeof(Game.Levels.PlacementController);
var towers = (System.Collections.Generic.Dictionary<UnityEngine.Vector2Int, Game.Towers.Tower>)type.GetField("_towers", flags).GetValue(placement);
var available = new System.Collections.Generic.List<Game.Towers.TowerDefinition>(c.AvailableTowers);
if (available.Count == 0) return "no towers available";
UnityEngine.Vector2Int[] road = c.Level.MainRoad;
// Round the first gate: the creatures stop there, so one frame holds the guns, the gate and the fight.
int nearest = 0;
if (c.Level.Blockades.Length > gateIndex)
{
    UnityEngine.Vector2Int gate = c.Level.Blockades[gateIndex].Cell;
    for (int i = 0; i < road.Length; i++) if ((road[i] - gate).sqrMagnitude < (road[nearest] - gate).sqrMagnitude) nearest = i;
}
int built = 0;
var text = new System.Text.StringBuilder();
for (int n = 0; n < wanted; n++)
{
    UnityEngine.Vector2Int origin = road[UnityEngine.Mathf.Clamp(nearest + (n - wanted / 2) * 3, 0, road.Length - 1)];
    Game.Towers.TowerDefinition definition = available[n % available.Count];
    bool done = false;
    for (int ring = 1; ring <= 4 && !done; ring++)
    {
        for (int dx = -ring; dx <= ring && !done; dx++)
        {
            for (int dy = -ring; dy <= ring && !done; dy++)
            {
                var at = new UnityEngine.Vector2Int(origin.x + dx, origin.y + dy);
                if (UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(dx), UnityEngine.Mathf.Abs(dy)) != ring || towers.ContainsKey(at)) continue;
                if (!(bool)type.GetMethod("CanBuildTower", flags).Invoke(placement, new object[] { at })) continue;
                c.Wallet.Add(definition.BuildCost);
                c.SelectedPlacedTower = null;
                type.GetField("_cursor", flags).SetValue(placement, at);
                c.SelectTower(definition);
                type.GetMethod("TryPlace", flags).Invoke(placement, null);
                if (towers.ContainsKey(at)) { built++; done = true; text.Append(' ').Append(definition.name).Append('@').Append(at.x).Append(',').Append(at.y); }
            }
        }
    }
}
c.SelectTower(null);
c.Mode = Game.Levels.PlacementMode.Browsing;
type.GetMethod("Refresh", flags).Invoke(placement, null);
return "built " + built + ":" + text;

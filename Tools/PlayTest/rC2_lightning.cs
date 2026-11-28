// S5 round C2: the level's own lightning for a still. Stands a Gun Turret and a Tesla beside the first cell the loaded
// level's lightning event names and marks that cell (LevelEventSchedule.Trigger), as the level does from its strike wave on.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
Game.Levels.LevelEvent lightning = null;
foreach (var e in c.Level.Events) { if (e.Kind == Game.Levels.LevelEventKind.Lightning) lightning = e; }
if (lightning == null) return "the level has no lightning";
UnityEngine.Vector2Int struck = lightning.Cells[0];
UnityEngine.Vector3 centre = c.Level.Grid.CellToWorld(struck);
float cell = c.Level.CellSize;
string[] ids = { "PulseRifle", "Tesla" };
for (int i = 0; i < ids.Length; i++)
{
    var def = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>("Assets/_Project/Data/Towers/" + ids[i] + ".asset");
    var go = new UnityEngine.GameObject("LightningProbe" + ids[i]);
    go.transform.position = centre + UnityEngine.Vector3.right * (cell * (i == 0 ? -1f : 1f));
    var tower = go.AddComponent<Game.Towers.Tower>();
    go.AddComponent<Game.Towers.TowerView>();
    tower.Initialize(def, c.Targets, c.Projectiles, c.ModifiersFor(def));
    tower.Register(c.Structures);
}
c.Events.Trigger(lightning, struck);
return "lightning marked on cell " + struck;

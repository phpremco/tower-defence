// S5 round B: the lightning of a level for a still. Stands a Gun Turret and a Tesla beside a cell of the loaded level's
// road, marks the cell with a lightning event (LevelEventSchedule.Trigger) and puts the play camera on it.
// Tools/PlayTest/rB_lightning_arg.txt: "<path index> <share 0-1> <zoom>"
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var inv = System.Globalization.CultureInfo.InvariantCulture;
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/rB_lightning_arg.txt").Trim().Split(' ');
int path = int.Parse(a[0]);
float share = float.Parse(a[1], inv);
float zoom = float.Parse(a[2], inv);
Game.Levels.EnemySpawner spawner = null;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
foreach (var behaviour in UnityEngine.Object.FindObjectsByType<UnityEngine.MonoBehaviour>(UnityEngine.FindObjectsSortMode.None))
{
    foreach (var f in behaviour.GetType().GetFields(flags))
    {
        if (f.FieldType == typeof(Game.Levels.EnemySpawner)) { spawner = (Game.Levels.EnemySpawner)f.GetValue(behaviour); }
        if (spawner != null) break;
    }
    if (spawner != null) break;
}
if (spawner == null) return "no spawner";
var points = spawner.PathPoints(path);
float length = 0f;
for (int i = 1; i < points.Count; i++) length += UnityEngine.Vector3.Distance(points[i - 1], points[i]);
float want = length * share, walked = 0f;
UnityEngine.Vector3 at = points[0], along = UnityEngine.Vector3.forward;
for (int i = 1; i < points.Count; i++)
{
    float leg = UnityEngine.Vector3.Distance(points[i - 1], points[i]);
    if (walked + leg >= want) { along = (points[i] - points[i - 1]).normalized; at = points[i - 1] + along * (want - walked); break; }
    walked += leg;
}
float cell = c.Level.CellSize;
UnityEngine.Vector3 side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, along);
UnityEngine.Vector2Int struck = c.Level.Grid.WorldToCell(at + side * (cell * 2f));
UnityEngine.Vector3 centre = c.Level.Grid.CellToWorld(struck);
string[] ids = { "PulseRifle", "Tesla" };
for (int i = 0; i < ids.Length; i++)
{
    var def = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>("Assets/_Project/Data/Towers/" + ids[i] + ".asset");
    var go = new UnityEngine.GameObject("LightningProbe" + ids[i]);
    go.transform.position = centre + along * (cell * (i == 0 ? -1f : 1f));
    var tower = go.AddComponent<Game.Towers.Tower>();
    go.AddComponent<Game.Towers.TowerView>();
    tower.Initialize(def, c.Targets, c.Projectiles, c.ModifiersFor(def));
    tower.Register(c.Structures);
}
var lightning = new Game.Levels.LevelEvent(Game.Levels.LevelEventKind.Lightning, 1, 0, new[] { struck });
c.Events.Trigger(lightning, struck);
var rig = UnityEngine.Object.FindAnyObjectByType<Game.Levels.FixedCameraRig>();
var pan = rig != null ? rig.GetComponent<Game.Levels.CameraPanZoom>() : null;
if (pan != null) pan.enabled = false;
if (rig != null) rig.SetView(centre, zoom);
return "lightning marked on cell " + struck + " at " + centre.ToString("0.0") + ", fuse " + lightning.Seconds.ToString("0.0", inv) + " s";

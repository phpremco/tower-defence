// Round 88o: a creature mid-wind-up for a still. Spawns one creature on a path of the loaded level at a share of the
// path's length, stands a silent probe gun beside the path a little ahead, steps the editor until the creature has
// braced and most of its wind-up has run, and puts the play camera on it.
// Tools/PlayTest/r88o_brace_arg.txt: "<EnemyId> <path index> <share 0-1> <zoom> [wind-up share to stop at, default 0.8]"
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var inv = System.Globalization.CultureInfo.InvariantCulture;
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/r88o_brace_arg.txt").Trim().Split(' ');
var kind = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Enemies.EnemyDefinition>("Assets/_Project/Data/Enemies/" + a[0] + ".asset");
if (kind == null) return "no enemy " + a[0];
int path = int.Parse(a[1]);
float share = float.Parse(a[2], inv);
float zoom = float.Parse(a[3], inv);
float stopAt = a.Length > 4 ? float.Parse(a[4], inv) : 0.8f;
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
if (points.Count < 2) return "no path " + path;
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
var towerDef = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>("Assets/_Project/Data/Towers/" + (kind.Flies ? "Rocket" : "PulseRifle") + ".asset");
var go = new UnityEngine.GameObject("BraceProbeTower");
UnityEngine.Vector3 side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, along);
go.transform.position = new UnityEngine.Vector3(at.x, 0f, at.z) + along * (cell * 2.5f) + side * (cell * 1.6f);
var tower = go.AddComponent<Game.Towers.Tower>();
go.AddComponent<Game.Towers.TowerView>();
tower.Initialize(towerDef, c.Targets, c.Projectiles, c.ModifiersFor(towerDef));
tower.Register(c.Structures);
tower.enabled = false;
var enemy = spawner.SpawnOnPath(kind, at, path);
if (enemy == null) return "spawn failed";
var cooldown = typeof(Game.Enemies.Enemy).GetField("_attackCooldown", flags);
var recovery = typeof(Game.Enemies.Enemy).GetField("_strikeRecovery", flags);
UnityEditor.EditorApplication.isPaused = true;
int frames = 0;
string state = "never braced";
for (; frames < 1500; frames++)
{
    UnityEditor.EditorApplication.Step();
    if (!enemy.IsAlive) { state = "died"; break; }
    if (enemy.IsStriking && (float)recovery.GetValue(enemy) <= 0f)
    {
        float left = (float)cooldown.GetValue(enemy);
        if (left <= kind.StrikeWindUp * (1f - stopAt)) { state = "braced, " + left.ToString("0.00", inv) + " s of " + kind.StrikeWindUp.ToString("0.00", inv) + " s wind-up left"; break; }
    }
}
var rig = UnityEngine.Object.FindAnyObjectByType<Game.Levels.FixedCameraRig>();
var pan = rig != null ? rig.GetComponent<Game.Levels.CameraPanZoom>() : null;
if (pan != null) pan.enabled = false;
if (rig != null) rig.SetView(enemy.Position, zoom);
return a[0] + " on path " + path + ": " + state + " after " + frames + " frames; creature at " + enemy.Position.ToString("0.0") + ", gun at " + go.transform.position.ToString("0.0");

// Round 88t: r88r_probe.cs with one more moment, "volleymove": the boss is NOT held, it walks on while its volley is
// in the air, and the camera stays where the boss stood when the volley left (so its drift shows in the stills).
// A boss power or a siege blow for a run of stills. Spawns one creature on a path of the loaded level at a
// share of the path's length and steps the editor until the asked moment is about to happen, with the play camera on it.
// Tools/PlayTest/r88o_brace_arg.txt: "<EnemyId> <path index> <share 0-1> <zoom> <moment>"
//   volley | pulse | laser: the creature is held where it stands, three silent probe guns stand round it, and the editor
//                           stops just before the power fires (a pulse: half a second before, to show its mark building)
//   gate:                   a probe gate stands on the road ahead; stops a quarter second before a blow on it
//   base:                   spawn it near the end of the road (share 0.97); stops a quarter second before a blow on the base
// Probe guns and gates of an earlier call are taken off the field first.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var inv = System.Globalization.CultureInfo.InvariantCulture;
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/r88o_brace_arg.txt").Trim().Split(' ');
var kind = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Enemies.EnemyDefinition>("Assets/_Project/Data/Enemies/" + a[0] + ".asset");
if (kind == null) return "no enemy " + a[0];
int path = int.Parse(a[1]);
float share = float.Parse(a[2], inv);
float zoom = float.Parse(a[3], inv);
string moment = a.Length > 4 ? a[4] : "volley";
bool moving = moment == "volleymove";
if (moving) moment = "volley";
foreach (var old in UnityEngine.Object.FindObjectsByType<Game.Towers.Tower>(UnityEngine.FindObjectsSortMode.None))
{
    if (old.name == "BraceProbeTower") { old.Retire(); UnityEngine.Object.Destroy(old.gameObject); }
}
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
UnityEngine.Vector3 side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, along);
System.Func<string, UnityEngine.Vector3, Game.Towers.Tower> stand = (id, where) =>
{
    var def = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>("Assets/_Project/Data/Towers/" + id + ".asset");
    var go = new UnityEngine.GameObject("BraceProbeTower");
    go.transform.position = new UnityEngine.Vector3(where.x, 0f, where.z);
    var tower = go.AddComponent<Game.Towers.Tower>();
    go.AddComponent<Game.Towers.TowerView>();
    tower.Initialize(def, c.Targets, c.Projectiles, c.ModifiersFor(def));
    tower.Register(c.Structures);
    tower.enabled = false;
    return tower;
};
bool power = moment == "volley" || moment == "pulse" || moment == "laser";
UnityEngine.Vector3 look = at;
if (power)
{
    stand("PulseRifle", at + along * (cell * 2.4f) + side * (cell * 1.5f));
    stand("Cannon", at + along * (cell * 0.6f) - side * (cell * 2.3f));
    stand("PulseRifle", at - along * (cell * 2.2f) + side * (cell * 1.2f));
}
else if (moment == "gate")
{
    look = at + along * (cell * 2.2f);
    stand("Blockade", look);
}
var enemy = spawner.SpawnOnPath(kind, at, path);
if (enemy == null) return "spawn failed";
var abilities = enemy.GetComponent<Game.Enemies.BossAbilities>();
if (power && !moving) enemy.SetDirected(true);
var cooldown = typeof(Game.Enemies.Enemy).GetField("_attackCooldown", flags);
UnityEditor.EditorApplication.isPaused = true;
int frames = 0;
string state = "never came";
for (; frames < 1800; frames++)
{
    UnityEditor.EditorApplication.Step();
    if (!enemy.IsAlive) { state = "died"; break; }
    if (power)
    {
        var which = moment == "volley" ? Game.Enemies.BossAbilityKind.Volley : moment == "pulse" ? Game.Enemies.BossAbilityKind.Pulse : Game.Enemies.BossAbilityKind.Laser;
        float due = abilities != null ? abilities.SecondsUntil(which) : float.PositiveInfinity;
        if (float.IsInfinity(due)) { state = "has no " + moment; break; }
        // Not its first use: the first delay may fall before the model is built.
        if (frames > 45 && due <= (moment == "volley" ? 0.04f : 0.5f)) { state = moment + " due in " + due.ToString("0.00", inv) + " s"; break; }
    }
    else if (enemy.IsBesieging)
    {
        float left = (float)cooldown.GetValue(enemy);
        if (frames > 45 && left > 0f && left <= 0.25f) { state = "blow in " + left.ToString("0.00", inv) + " s"; look = enemy.Position; break; }
    }
}
var rig = UnityEngine.Object.FindAnyObjectByType<Game.Levels.FixedCameraRig>();
var pan = rig != null ? rig.GetComponent<Game.Levels.CameraPanZoom>() : null;
if (pan != null) pan.enabled = false;
if (rig != null) rig.SetView(power ? enemy.Position : look, zoom);
var aura = enemy.GetComponent<Game.Enemies.BossAuraView>();
return a[0] + " " + moment + ": " + state + " after " + frames + " frames; at " + enemy.Position.ToString("0.0") + "; boss aura " + (aura == null ? "none" : aura.Showing ? "showing" : "hidden");

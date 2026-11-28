// S5 round M4f: spawns creatures on the main road ahead of a gate, for stills of their blows and skills.
// Tools/PlayTest/rM4f_spawn_arg.txt: "<enemy asset name> <count> <cells before the gate> [gate index]".
string[] args = System.IO.File.ReadAllText("Tools/PlayTest/rM4f_spawn_arg.txt").Trim().Split(' ');
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
Game.Levels.EnemySpawner spawner = null;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
foreach (var behaviour in UnityEngine.Object.FindObjectsByType<UnityEngine.MonoBehaviour>(UnityEngine.FindObjectsSortMode.None))
{
    foreach (var f in behaviour.GetType().GetFields(flags))
    {
        if (f.FieldType == typeof(Game.Levels.EnemySpawner)) { spawner = (Game.Levels.EnemySpawner)f.GetValue(behaviour); }
        if (spawner != null) { break; }
    }
    if (spawner != null) { break; }
}
if (spawner == null) { return "no spawner"; }
var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Enemies.EnemyDefinition>("Assets/_Project/Data/Enemies/" + args[0] + ".asset");
if (definition == null) return "no enemy " + args[0];
int count = int.Parse(args[1]);
int before = int.Parse(args[2]);
int gateIndex = args.Length > 3 ? int.Parse(args[3]) : 0;
UnityEngine.Vector3 gate = c.Level.Road.CentreOf(c.Level.Blockades[gateIndex].Cell);
var path = spawner.PathPoints(0);
// The point of the path nearest the gate, then back along the path by the asked distance (world units = cells here).
int seg = 0; float best = float.MaxValue; float along = 0f;
for (int i = 0; i + 1 < path.Count; i++)
{
    UnityEngine.Vector3 d = path[i + 1] - path[i];
    float t = UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(gate - path[i], d) / UnityEngine.Mathf.Max(0.0001f, d.sqrMagnitude));
    float dist = (path[i] + d * t - gate).sqrMagnitude;
    if (dist < best) { best = dist; seg = i; along = t * d.magnitude; }
}
var inv = System.Globalization.CultureInfo.InvariantCulture;
var text = new System.Text.StringBuilder();
for (int n = 0; n < count; n++)
{
    float back = before + n * 1.2f;
    int s = seg; float a = along;
    while (back > a && s > 0) { back -= a; s--; a = (path[s + 1] - path[s]).magnitude; }
    UnityEngine.Vector3 point = path[s] + (path[s + 1] - path[s]).normalized * UnityEngine.Mathf.Max(0f, a - back);
    Game.Enemies.Enemy enemy = spawner.SpawnOnPath(definition, point, 0);
    text.Append(' ').Append(enemy != null ? enemy.Position.x.ToString("0.0", inv) + "," + enemy.Position.z.ToString("0.0", inv) : "null");
}
return "spawned " + count + " " + args[0] + " at" + text + " gate " + gate.x.ToString("0.0", inv) + "," + gate.z.ToString("0.0", inv);

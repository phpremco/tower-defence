// S5 round B: Wide Slash for a still. Gives the hero of the loaded level the perk's modifiers (he was built without
// it), hangs the slash view on him, sends a pack of creatures to the gate he guards and puts the play camera on him.
// Tools/PlayTest/rB_wide_slash_arg.txt: "<EnemyId> <count> <zoom>"
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var inv = System.Globalization.CultureInfo.InvariantCulture;
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/rB_wide_slash_arg.txt").Trim().Split(' ');
var kind = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Enemies.EnemyDefinition>("Assets/_Project/Data/Enemies/" + a[0] + ".asset");
int count = int.Parse(a[1]);
float zoom = float.Parse(a[2], inv);
var hero = c.Hero;
if (hero == null || kind == null) return "no hero or no enemy";
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
var perk = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Hero.HeroPerkDefinition>("Assets/_Project/Data/Hero/Perks/Perk_WideSlash.asset");
typeof(Game.Hero.Commander).GetField("_perks", flags).SetValue(hero, Game.Hero.HeroPerkModifiers.From(new[] { perk }));
Game.Hero.WideSlashView.Create(hero.transform.parent, hero, hero.Definition.Weapon.Color);
Game.Levels.EnemySpawner spawner = null;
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
// The road point nearest him, on any walked road, and the direction of travel there.
UnityEngine.Vector3 heroAt = hero.transform.position;
int bestPath = -1; float best = float.PositiveInfinity; UnityEngine.Vector3 at = heroAt, along = UnityEngine.Vector3.forward;
for (int path = 0; path < 4; path++)
{
    System.Collections.Generic.IReadOnlyList<UnityEngine.Vector3> points;
    try { points = spawner.PathPoints(path); } catch { continue; }
    if (points == null || points.Count < 2 || points[0].y > 0.5f) continue;
    for (int i = 1; i < points.Count; i++)
    {
        UnityEngine.Vector3 leg = points[i] - points[i - 1];
        float t = UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(heroAt - points[i - 1], leg) / leg.sqrMagnitude);
        UnityEngine.Vector3 p = points[i - 1] + leg * t;
        float d = (new UnityEngine.Vector3(p.x, 0f, p.z) - new UnityEngine.Vector3(heroAt.x, 0f, heroAt.z)).sqrMagnitude;
        if (d < best) { best = d; bestPath = path; at = p; along = leg.normalized; }
    }
}
if (bestPath < 0) return "no road beside the hero";
float cell = c.Level.CellSize;
int sent = 0;
for (int i = 0; i < count; i++)
{
    var enemy = spawner.SpawnOnPath(kind, at - along * (cell * (2.2f + 0.45f * i)), bestPath);
    if (enemy != null) sent++;
}
var rig = UnityEngine.Object.FindAnyObjectByType<Game.Levels.FixedCameraRig>();
var pan = rig != null ? rig.GetComponent<Game.Levels.CameraPanZoom>() : null;
if (pan != null) pan.enabled = false;
if (rig != null) rig.SetView(heroAt, zoom);
return "wide slash: " + sent + " " + a[0] + " sent to the hero at " + heroAt.ToString("0.0") + " on path " + bestPath + ", reach " + hero.MeleeReach.ToString("0.00", inv) + ", targets " + hero.Perks.MeleeTargets;

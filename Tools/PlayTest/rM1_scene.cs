// S5 round M1: the in-play checks of the merged mechanics, one scene per call, on a loaded level with the waves off.
// Tools/PlayTest/rM1_arg.txt holds the scene and its arguments:
//   "railgun <path> <share> <zoom>"   a Bulwark on the path and a Railgun (level 3) beside it; the camera on the creature
//   "acid <path> <share> <zoom>"      five Prowlers and a sprayer made at run time from the Gun Turret's definition
//                                     (4 % of the body a second for 6 s, capped at 30: no AcidSprayer asset exists yet)
//   "repair <zoom>"                   two half-broken Gun Turrets by the hero; his Gate Repair slot holds a Field Repair
//                                     made at run time (radius 3.5, 0.4 on the gate, 0.3 on the guns)
//   "repair_use"                      uses that slot through Commander.TryUse
//   "preview8"                        the next wave is a made-up wave of eight kinds; the strip is refreshed
//   "preview_back"                    the level's own next wave again
//   "report"                          what the last scene's creatures, guns and the HUD say now
// The scene's objects are kept in a static holder so "report" and "repair_use" find them.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var inv = System.Globalization.CultureInfo.InvariantCulture;
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/rM1_arg.txt").Trim().Split(' ');
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
var holder = UnityEngine.GameObject.Find("RM1Scene");
if (holder == null) holder = new UnityEngine.GameObject("RM1Scene");
var text = new System.Text.StringBuilder();

System.Func<string, Game.Enemies.EnemyDefinition> enemyDef = id => UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Enemies.EnemyDefinition>("Assets/_Project/Data/Enemies/" + id + ".asset");
System.Func<string, Game.Towers.TowerDefinition> towerDef = id => UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>("Assets/_Project/Data/Towers/" + id + ".asset");
System.Func<Game.Towers.TowerDefinition, UnityEngine.Vector3, string, Game.Towers.Tower> build = (def, at, name) =>
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(holder.transform, true);
    go.transform.position = at;
    var tower = go.AddComponent<Game.Towers.Tower>();
    go.AddComponent<Game.Towers.TowerView>();
    tower.Initialize(def, c.Targets, c.Projectiles, c.ModifiersFor(def));
    tower.Register(c.Structures);
    return tower;
};
System.Action<UnityEngine.Vector3, float> look = (at, zoom) =>
{
    var rig = UnityEngine.Object.FindAnyObjectByType<Game.Levels.FixedCameraRig>();
    var pan = rig != null ? rig.GetComponent<Game.Levels.CameraPanZoom>() : null;
    if (pan != null) pan.enabled = false;
    if (rig != null) rig.SetView(at, zoom);
};

if (a[0] == "report")
{
    foreach (var enemy in UnityEngine.Object.FindObjectsByType<Game.Enemies.Enemy>(UnityEngine.FindObjectsSortMode.None))
    {
        if (!enemy.gameObject.activeInHierarchy) continue;
        text.Append(enemy.Definition.name).Append(enemy.IsAlive ? " alive" : " dead").Append(" body ").Append(enemy.Health.Current.ToString("0.#", inv)).Append('/').Append(enemy.Health.Max.ToString("0.#", inv))
            .Append(" plate ").Append(enemy.Health.Armor.ToString("0.#", inv)).Append('/').Append(enemy.Health.ArmorMax.ToString("0.#", inv)).Append(enemy.IsConditioned ? " FILM" : string.Empty).Append("; ");
    }

    foreach (var tower in holder.GetComponentsInChildren<Game.Towers.Tower>())
    {
        text.Append(tower.name).Append(" L").Append(tower.LevelIndex + 1).Append(" health ").Append(tower.Health.Current.ToString("0.#", inv)).Append('/').Append(tower.Health.Max.ToString("0.#", inv)).Append("; ");
    }

    var strip = UnityEngine.Object.FindAnyObjectByType<Game.UI.WavePreviewView>();
    if (strip != null) text.Append("preview shows ").Append(strip.ShownEntries).Append(" at scale ").Append(strip.ChipScale.ToString("0.00", inv)).Append("; ");
    text.Append("wave ").Append(c.WaveNumber).Append(" next hidden ").Append(c.NextWaveHidden).Append(" preview wave ").Append(c.PreviewWave != null ? "seen" : "none")
        .Append(" squall ").Append(c.Events != null && c.Events.Whiteout != null).Append(" fog ").Append(UnityEngine.RenderSettings.fogDensity.ToString("0.0000", inv));
    return text.ToString();
}

if (a[0] == "preview8" || a[0] == "preview_back")
{
    var strip = UnityEngine.Object.FindAnyObjectByType<Game.UI.WavePreviewView>();
    if (strip == null) return "no preview strip";
    if (a[0] == "preview8")
    {
        string[] kinds = { "Skitter", "Prowler", "Cragback", "Bulwark", "Roller", "Stinger", "Wisp", "Skyray" };
        var groups = new System.Collections.Generic.List<Game.Levels.SpawnGroup>();
        for (int i = 0; i < kinds.Length; i++)
        {
            groups.Add(new Game.Levels.SpawnGroup { Enemy = enemyDef(kinds[i]), Count = 3 + i, PathIndex = 0, Interval = 1f });
        }

        c.NextWave = new Game.Levels.WaveDefinition(groups);
    }
    else
    {
        var own = c.Level.GetWaves(c.Difficulty);
        c.NextWave = c.WaveNumber < own.Length ? own[c.WaveNumber] : null;
    }

    strip.Refresh();
    return a[0] + ": " + strip.ShownEntries + " entries, chip scale " + strip.ChipScale.ToString("0.00", inv);
}

if (a[0] == "repair" || a[0] == "repair_use")
{
    Game.Hero.Commander hero = c.Hero;
    if (hero == null) return "no hero";
    var abilitiesField = typeof(Game.Hero.Commander).GetField("_abilities", flags);
    var states = (Game.Hero.HeroAbilityState[])abilitiesField.GetValue(hero);
    if (a[0] == "repair")
    {
        int slot = -1;
        for (int i = 0; i < states.Length; i++)
        {
            if (states[i] != null && states[i].Definition.Kind == Game.Hero.HeroAbilityKind.GateRepair) slot = i;
        }

        if (slot < 0) return "no gate repair slot";
        var field = UnityEngine.Object.Instantiate(states[slot].Definition);
        field.name = "Ability_FieldRepair_rM1";
        var so = new UnityEditor.SerializedObject(field);
        so.FindProperty("_kind").intValue = (int)Game.Hero.HeroAbilityKind.FieldRepair;
        so.FindProperty("_radius").floatValue = 3.5f;
        so.FindProperty("_fraction").floatValue = 0.4f;
        so.FindProperty("_structureFraction").floatValue = 0.3f;
        so.ApplyModifiedPropertiesWithoutUndo();
        states[slot] = new Game.Hero.HeroAbilityState(field);
        float cell = c.Level.CellSize;
        UnityEngine.Vector3 at = hero.transform.position;
        Game.Towers.TowerDefinition gun = towerDef("PulseRifle");
        var offsets = new[] { new UnityEngine.Vector3(1.6f, 0f, 1.4f), new UnityEngine.Vector3(-1.2f, 0f, 2.0f), new UnityEngine.Vector3(5.5f, 0f, 0.5f) };
        for (int i = 0; i < offsets.Length; i++)
        {
            Game.Towers.Tower tower = build(gun, new UnityEngine.Vector3(at.x, 0f, at.z) + offsets[i] * cell, i < 2 ? "GunInReach" + i : "GunOutOfReach");
            tower.Health.TakeDamage(tower.Health.Max * 0.5f);
        }

        look(at + new UnityEngine.Vector3(1f, 0f, 1f) * cell, float.Parse(a[1], inv));
        return "field repair in slot " + slot + " (" + field.Kind + ", radius " + field.Radius + ", gate " + field.Fraction + ", guns " + field.StructureFraction + "); hero at " + at.ToString("0.0") + " flying " + hero.IsFlying + " walking " + hero.IsWalking + "; can use " + hero.CanUse(slot);
    }

    for (int i = 0; i < states.Length; i++)
    {
        if (states[i] != null && states[i].Definition.Kind == Game.Hero.HeroAbilityKind.FieldRepair)
        {
            bool can = hero.CanUse(i);
            bool used = hero.TryUse(i);
            return "can use " + can + ", used " + used + ", again at once " + hero.CanUse(i);
        }
    }

    return "no field repair slot";
}

// railgun, acid: a point on a path of the level.
int path = int.Parse(a[1]);
float share = float.Parse(a[2], inv);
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
var points = spawner.PathPoints(path);
if (points.Count < 2) return "no path " + path;
float length = 0f;
for (int i = 1; i < points.Count; i++) length += UnityEngine.Vector3.Distance(points[i - 1], points[i]);
System.Func<float, UnityEngine.Vector3[]> pointAt = want =>
{
    float walked = 0f;
    for (int i = 1; i < points.Count; i++)
    {
        float leg = UnityEngine.Vector3.Distance(points[i - 1], points[i]);
        if (walked + leg >= want) { UnityEngine.Vector3 dir = (points[i] - points[i - 1]).normalized; return new[] { points[i - 1] + dir * (want - walked), dir }; }
        walked += leg;
    }
    return new[] { points[points.Count - 1], UnityEngine.Vector3.forward };
};
UnityEngine.Vector3[] spot = pointAt(length * share);
UnityEngine.Vector3 along = spot[1];
UnityEngine.Vector3 side = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, along);
float size = c.Level.CellSize;
UnityEngine.Vector3 gunAt = new UnityEngine.Vector3(spot[0].x, 0f, spot[0].z) + along * (size * 2.5f) + side * (size * 1.8f);

if (a[0] == "railgun")
{
    Game.Towers.Tower railgun = build(towerDef("Railgun"), gunAt, "Railgun");
    railgun.Upgrade();
    railgun.Upgrade();
    var bulwark = spawner.SpawnOnPath(enemyDef("Bulwark"), spot[0], path);
    look(spot[0] + along * size, float.Parse(a[3], inv));
    return "Bulwark body " + bulwark.Health.Max + " plate " + bulwark.Health.ArmorMax + "; Railgun level " + (railgun.LevelIndex + 1) + " slug " + railgun.Definition.GetLevel(railgun.LevelIndex).Damage + " type " + railgun.Definition.DamageType + " bypass " + railgun.Definition.Profile.BypassesArmour;
}

if (a[0] == "acid")
{
    var sprayerDef = UnityEngine.Object.Instantiate(towerDef("PulseRifle"));
    sprayerDef.name = "AcidSprayer_rM1";
    var so = new UnityEditor.SerializedObject(sprayerDef);
    var first = so.FindProperty("_levels").GetArrayElementAtIndex(0);
    first.FindPropertyRelative("Damage").floatValue = 4f;
    first.FindPropertyRelative("FireInterval").floatValue = 0.5f;
    first.FindPropertyRelative("Range").floatValue = 3.4f;
    for (int i = 0; i < so.FindProperty("_levels").arraySize; i++)
    {
        var level = so.FindProperty("_levels").GetArrayElementAtIndex(i);
        level.FindPropertyRelative("ConditionShare").floatValue = 0.04f;
        level.FindPropertyRelative("ConditionSeconds").floatValue = 6f;
        level.FindPropertyRelative("ConditionCap").floatValue = 30f;
    }
    so.FindProperty("_targets").intValue = (int)Game.Core.TargetLayers.Ground;
    so.FindProperty("_damageType").intValue = (int)Game.Core.DamageType.Acid;
    so.FindProperty("_projectileStyle").intValue = (int)Game.Combat.ProjectileStyle.AcidSpray;
    so.ApplyModifiedPropertiesWithoutUndo();
    Game.Towers.Tower sprayer = build(sprayerDef, gunAt, "AcidSprayer");
    int spawned = 0;
    for (int i = 0; i < 5; i++)
    {
        UnityEngine.Vector3[] at = pointAt(length * share - i * size * 0.7f);
        if (spawner.SpawnOnPath(enemyDef("Prowler"), at[0], path) != null) spawned++;
    }

    look(spot[0] + along * size, float.Parse(a[3], inv));
    return spawned + " Prowlers; sprayer lays a film " + sprayerDef.LaysCondition + " problem '" + sprayerDef.ConditionProblem() + "' type " + sprayerDef.DamageType;
}

return "unknown scene " + a[0];

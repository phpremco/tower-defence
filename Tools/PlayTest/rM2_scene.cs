// S5 round M2: the in-play checks of the imported art (rM1_scene.cs with the real assets and more scenes).
// Tools/PlayTest/rM2_arg.txt holds the scene and its arguments:
//   "info"                          the level, its environment set, where the field and the camera are
//   "look <x> <z> <zoom>"           the camera on that point
//   "lichen <path> <share> <zoom>"  three Lichenhides on the path (waves off), the camera on them
//   "hurt <fraction>"               every living Lichenhide is hurt down to that share of its body
//   "acid <path> <share> <zoom>"    the Acid Sprayer asset beside the path, two Lichenhides and three Prowlers
//   "pod <zoom>"                    a supply drop marked beside the hero (120 coins; lands after 3 s)
//   "gravemaw_art <path> <share> <zoom> <second>"  two Gravemaw models on the road, the right one in its weak-point take
//   "exposed 0 <second> <zoom>"     the Gravemaw of the scene holds its weak-point take at that second
//   "slash 0 0 <zoom>"              the hero gets the Wide Slash perk's numbers and three Skitters at his post
//   "report", "repair", "preview8", "preview_back", "railgun": as rM1_scene.cs
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var inv = System.Globalization.CultureInfo.InvariantCulture;
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/rM2_arg.txt").Trim().Split(' ');
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
var holder = UnityEngine.GameObject.Find("RM2Scene");
if (holder == null) holder = new UnityEngine.GameObject("RM2Scene");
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


if (a[0] == "info")
{
    var grid = c.Level.Grid;
    var set = c.Level.Theme.Environment;
    var cam = UnityEngine.Camera.main;
    text.Append(c.Level.name + " set " + set.name + " landmarks " + set.Landmarks.Length + " cell0 " + grid.CellToWorld(UnityEngine.Vector2Int.zero).ToString("0.#") + " cell(20,10) " + grid.CellToWorld(new UnityEngine.Vector2Int(20, 10)).ToString("0.#"));
    text.Append(" cam size " + cam.orthographicSize.ToString("0.##", inv) + " hero " + c.Hero.transform.position.ToString("0.#") + " fog " + UnityEngine.RenderSettings.fogDensity.ToString("0.####", inv));
    var inst = UnityEngine.Object.FindAnyObjectByType<Game.Levels.EnvironmentInstancer>();
    text.Append(" causeway span " + (set.Landmark("Causeway_Span") != null) + " pod " + (set.Landmark("SupplyPod_Open") != null));
    return text.ToString();
}

if (a[0] == "look")
{
    look(new UnityEngine.Vector3(float.Parse(a[1], inv), 0f, float.Parse(a[2], inv)), float.Parse(a[3], inv));
    return "looking";
}

if (a[0] == "hurt")
{
    int n = 0;
    foreach (var enemy in UnityEngine.Object.FindObjectsByType<Game.Enemies.Enemy>(UnityEngine.FindObjectsSortMode.None))
    {
        if (!enemy.gameObject.activeInHierarchy || !enemy.IsAlive || enemy.Definition.name != "Lichenhide") continue;
        float want = enemy.Health.Max * float.Parse(a[1], inv);
        if (enemy.Health.Current > want) { enemy.Health.TakeDamage(enemy.Health.Current - want); n++; }
    }
    return n + " Lichenhide(s) hurt";
}

if (a[0] == "pod")
{
    var grid = c.Level.Grid;
    UnityEngine.Vector3 at = c.Hero.transform.position + new UnityEngine.Vector3(1.5f, 0f, -1.5f);
    var cell = grid.WorldToCell(at);
    var drop = Game.Levels.LevelEvent.SupplyDrop(c.WaveNumber + 1, cell, 120, 0, 0f, 3f);
    var view = UnityEngine.Object.FindAnyObjectByType<Game.Levels.SupplyDropView>();
    typeof(Game.Levels.SupplyDropView).GetMethod("OnMarked", flags).Invoke(view, new object[] { drop, cell, 3f });
    look(grid.CellToWorld(cell), float.Parse(a[1], inv));
    return "pod marked at " + cell;
}

if (a[0] == "pod_land")
{
    var view = UnityEngine.Object.FindAnyObjectByType<Game.Levels.SupplyDropView>();
    var pods = (System.Collections.IList)typeof(Game.Levels.SupplyDropView).GetField("_pods", flags).GetValue(view);
    var pod = pods[0];
    var cell = (UnityEngine.Vector2Int)pod.GetType().GetField("Cell").GetValue(pod);
    var drop = Game.Levels.LevelEvent.SupplyDrop(c.WaveNumber + 1, cell, 120, 0, 0f, 3f);
    typeof(Game.Levels.SupplyDropView).GetMethod("OnLanded", flags).Invoke(view, new object[] { drop, cell });
    return "pod landed";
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
    Game.Towers.Tower sprayer = build(towerDef("AcidSprayer"), gunAt, "AcidSprayer");
    int spawned = 0;
    for (int i = 0; i < 5; i++)
    {
        UnityEngine.Vector3[] at = pointAt(length * share - i * size * 0.9f);
        if (spawner.SpawnOnPath(enemyDef(i < 2 ? "Lichenhide" : "Prowler"), at[0], path) != null) spawned++;
    }

    look(spot[0] + along * size, float.Parse(a[3], inv));
    return spawned + " creatures; sprayer " + sprayer.Definition.name + " lays a film " + sprayer.Definition.LaysCondition + " type " + sprayer.Definition.DamageType + " art " + (sprayer.Definition.Art != null);
}

if (a[0] == "lichen")
{
    int spawned = 0;
    for (int i = 0; i < 3; i++)
    {
        UnityEngine.Vector3[] at = pointAt(length * share - i * size * 1.6f);
        var enemy = spawner.SpawnOnPath(enemyDef("Lichenhide"), at[0], path);
        if (enemy != null) spawned++;
    }

    look(spot[0] - along * size * 1.2f, float.Parse(a[3], inv));
    return spawned + " Lichenhides, art " + (enemyDef("Lichenhide").Art != null ? enemyDef("Lichenhide").Art.name + " shed bones " + enemyDef("Lichenhide").Art.ShedBones.Length : "none");
}

if (a[0] == "gravemaw")
{
    var boss = spawner.SpawnOnPath(enemyDef("Gravemaw"), spot[0], path);
    look(spot[0], float.Parse(a[3], inv));
    return boss != null ? "Gravemaw on the road, art clips " + boss.Definition.Art.Clips.Length + " exposed index " + boss.Definition.Art.IndexOf(Game.Core.ModelClipRole.Exposed) : "no boss";
}

if (a[0] == "gravemaw_art")
{
    // S5 M3, art only: the boss's model twice on the road (the continent boss's brain takes a spawned one off the
    // road at once): on the left as it walks, on the right its weak-point take held at the given second.
    var def = enemyDef("Gravemaw");
    float second = float.Parse(a[4], inv);
    for (int i = 0; i < 2; i++)
    {
        var display = Game.Enemies.CreatureDisplay.Build(holder.transform, def);
        display.position = new UnityEngine.Vector3(spot[0].x, 0f, spot[0].z) + UnityEngine.Vector3.right * (i == 0 ? -3.2f : 3.2f);
        display.rotation = UnityEngine.Quaternion.LookRotation(new UnityEngine.Vector3(-0.5f, 0f, -1f), UnityEngine.Vector3.up);
        var component = display.GetComponent<Game.Enemies.CreatureDisplay>();
        component.enabled = false;
        var model = (Game.Enemies.CreatureModel)typeof(Game.Enemies.CreatureDisplay).GetField("_model", flags).GetValue(component);
        int index = model.Art.IndexOf(i == 0 ? Game.Core.ModelClipRole.Walk : Game.Core.ModelClipRole.ExposedLoop);
        model.Player.Loop(index, 0f, i == 0 ? 0.3f : second);
        model.Player.Evaluate();
    }

    look(spot[0], float.Parse(a[3], inv));
    return "two Gravemaw models, the right one exposed at " + second + " s";
}

if (a[0] == "exposed")
{
    // The weak-point window's take on the boss of the scene: held at the given second (the gland is out from 0.33 s).
    foreach (var view in UnityEngine.Object.FindObjectsByType<Game.Enemies.EnemyView>(UnityEngine.FindObjectsSortMode.None))
    {
        var model = typeof(Game.Enemies.EnemyView).GetField("_model", flags).GetValue(view) as Game.Enemies.CreatureModel;
        if (model == null || model.Art == null || model.Art.name != "Gravemaw" || !view.gameObject.activeInHierarchy) continue;
        int index = model.Art.IndexOf(Game.Core.ModelClipRole.ExposedLoop);
        model.Player.Loop(index, 1f, float.Parse(a[2], inv));
        look(view.transform.position, float.Parse(a[3], inv));
        return "Exposed_Loop on " + view.name + " (clip " + index + ")";
    }
    return "no Gravemaw view";
}

if (a[0] == "slash")
{
    Game.Hero.Commander hero = c.Hero;
    var perk = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Hero.HeroPerkDefinition>("Assets/_Project/Data/Hero/Perks/Perk_WideSlash.asset");
    typeof(Game.Hero.Commander).GetField("_perks", flags).SetValue(hero, Game.Hero.HeroPerkModifiers.From(new[] { perk }));
    UnityEngine.Vector3 h = hero.transform.position;
    int spawned = 0;
    for (int i = 0; i < 3; i++)
    {
        UnityEngine.Vector3 at = h + UnityEngine.Quaternion.Euler(0f, -40f + 40f * i, 0f) * (hero.Facing * 1.1f);
        if (spawner.SpawnOnPath(enemyDef("Prowler"), at, path) != null) spawned++;
    }

    // S5 M3: the perk is given after the hero's view was built, so the scene does what the view does when it is built
    // with the perk (HeroArtView.BuildWeapons): the wide hilt and blade in place of the plain pair, and the arc view.
    var heroView = UnityEngine.Object.FindAnyObjectByType<Game.Hero.HeroArtView>();
    var heroArt = (Game.Hero.HeroArtDefinition)typeof(Game.Hero.HeroArtView).GetField("_art", flags).GetValue(heroView);
    int swapped = 0;
    foreach (string field in new[] { "_hilt", "_blade" })
    {
        var model = (Game.Core.ArtModel)typeof(Game.Hero.HeroArtView).GetField(field, flags).GetValue(heroView);
        if (model == null) continue;
        foreach (var renderer in model.Renderers) { renderer.enabled = !heroArt.Hides(renderer.name, true); if (renderer.enabled) swapped++; }
    }

    Game.Hero.WideSlashView.Create(heroView.transform.parent, hero, (UnityEngine.Color)typeof(Game.Hero.HeroArtView).GetField("_bladeColour", flags).GetValue(heroView));
    look(h, float.Parse(a[3], inv));
    return spawned + " Prowlers at the hero; blade cuts " + hero.Perks.MeleeTargets + "; weapon parts shown " + swapped;
}

return "unknown scene " + a[0];

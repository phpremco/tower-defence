// S5 round M6: the marks of the stills of levels 18 to 20 (rM6_stills.sh). Tools/PlayTest/rM6_arg.txt holds one word:
//   "where"    world "x z" of: the level's first landmark, its spans, its burrow spots, the colony rig (name x z; ...)
//   "weak"     the Gravemaw on the field: its weak-point window is opened for 30 s in its exposed take; prints its "x z"
//   "boss"     where the first living boss stands and its brain's state
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var ic = System.Globalization.CultureInfo.InvariantCulture;
string what = System.IO.File.ReadAllText("Tools/PlayTest/rM6_arg.txt").Trim();
var level = c.Level;
System.Func<UnityEngine.Vector3, string> xz = p => p.x.ToString("0.0", ic) + " " + p.z.ToString("0.0", ic);
if (what == "where")
{
    var sb = new System.Text.StringBuilder();
    foreach (var landmark in level.Landmarks) sb.Append("landmark ").Append(xz(level.Grid.CellToWorld(landmark.Cell))).Append(';');
    for (int i = 0; i < level.Spans.Length; i++) sb.Append("span").Append(i).Append(' ').Append(xz((level.Road.CentreOf(level.Spans[i].From) + level.Road.CentreOf(level.Spans[i].To)) * 0.5f)).Append(';');
    for (int i = 0; i < level.BurrowSpots.Length; i++) sb.Append("spot").Append(i).Append(' ').Append(xz(level.Road.CentreOf(level.BurrowSpots[i]))).Append(';');
    var rig = UnityEngine.Object.FindAnyObjectByType<Game.Levels.ColonyRigView>();
    if (rig != null) sb.Append("rig ").Append(xz(rig.transform.position)).Append(';');
    return sb.ToString();
}

foreach (var brain in UnityEngine.Object.FindObjectsByType<Game.Bosses.ContinentBossBrain>(UnityEngine.FindObjectsSortMode.None))
{
    if (!brain.gameObject.activeInHierarchy) continue;
    if (what == "weak" && brain.Signature is Game.Bosses.BurrowSignature burrow)
    {
        var enemy = brain.GetComponent<Game.Enemies.Enemy>();
        burrow.Window.Open(30f, enemy.Health.Max + enemy.Health.ArmorMax, 0.04f);
        var view = brain.GetComponent<Game.Enemies.EnemyView>();
        if (view.HasClip(Game.Core.ModelClipRole.ExposedLoop)) view.LoopScripted(Game.Core.ModelClipRole.ExposedLoop);
    }

    return xz(brain.transform.position) + " " + brain.State + " hidden " + brain.Hidden;
}

return "0 0 noboss";

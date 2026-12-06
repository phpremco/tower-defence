// S5 round M7b-3: rM7b1_log.cs with more view fields at the end of a line (it reads, it changes nothing): every gate's
// health, the base's, thresholds fired, whether the next is due, and the spot BurrowTarget.Plan gives for it now (-1:
// walk, -9: no spots; the line is not searched). Drive mode "ongate": a quarter of the bar is taken off on its 45th frame in OnGate (each gate).
// S5 round M7b-1: the Gravemaw on every frame, to Logs/rM7b1_boss.txt: rM7a_bosslog.cs plus where its body is drawn.
// Arg file rM7b1_arg.txt: "<frames> <stop state or -> [pics]". "seed" first: seeds and clears. "pics" draws every
// frame with the game's own camera (moved over the boss through CameraPanZoom), with and without the body, counts the
// pixels the body changes and saves the frame to Logs/rM7b1/live. Fields before "#" are the game's, after it the view's:
// M7b-1b: "by" is who dealt the frame's damage (DamagedBy's source; without one, the class and method that dealt it), "ann"
// and "up" the spot announced and surfaced at on that frame (as "ann=x,z;seconds").
// "gap" is the drawn body (the middle of its spine, less the idle pose's own place over the pivot) to the aim point
// (Enemy.Position); "h" the spine's height over the ground (idle about 0.48, under the ground below 0).
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/rM7b1_arg.txt").Trim().Split(' ');
var ic = System.Globalization.CultureInfo.InvariantCulture;
string path = "Logs/rM7b1_boss.txt";
if (a[0] == "seed") { UnityEngine.Random.InitState(7); System.IO.File.WriteAllText(path, ""); System.IO.File.WriteAllText("Logs/rM7b1_road.txt", "0 0"); return "seeded"; }
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var brain = UnityEngine.Object.FindAnyObjectByType<Game.Bosses.ContinentBossBrain>();
if (brain == null) return "no boss";
const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var enemy = brain.GetComponent<Game.Enemies.Enemy>();
var view = brain.GetComponent<Game.Enemies.EnemyView>();
var body = (UnityEngine.Transform)typeof(Game.Enemies.EnemyView).GetField("_body", flags).GetValue(view);
var model = (Game.Enemies.CreatureModel)typeof(Game.Enemies.EnemyView).GetField("_model", flags).GetValue(view);
string[] names = { "Seg_1", "Seg_2", "Seg_3", "Seg_5" };
var bones = new UnityEngine.Transform[4];
foreach (var t in model.Root.GetComponentsInChildren<UnityEngine.Transform>()) for (int b = 0; b < 4; b++) if (bones[b] == null && t.name == names[b]) bones[b] = t;
float scale = view.ModelScale;
const float Rest = 0.515f;
bool pics = a.Length > 2 && a[2] == "pics";
bool drive = !(a.Length > 3 && (a[3] == "nodrive" || a[3] == "ongate"));
var camera = UnityEngine.Camera.main;
var pan = UnityEngine.Object.FindAnyObjectByType<Game.Levels.CameraPanZoom>();
UnityEngine.RenderTexture rt = null; UnityEngine.Texture2D tex = null;
const int W = 640, H = 360;
if (pics) { rt = new UnityEngine.RenderTexture(W, H, 24, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB); tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false); System.IO.Directory.CreateDirectory("Logs/rM7b1/live"); }
System.Func<byte[]> draw = () =>
{
    float aspect = camera.aspect; camera.targetTexture = rt; camera.aspect = (float)W / H; camera.Render(); camera.targetTexture = null; camera.aspect = aspect;
    var was = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = was;
    return tex.GetRawTextureData();
};
string[] kept = System.IO.File.ReadAllText("Logs/rM7b1_road.txt").Split(' ');
int road = int.Parse(kept[0]), frame = int.Parse(kept[1]);
var lines = new System.Collections.Generic.List<string>();
int frames = int.Parse(a[0]);
UnityEditor.EditorApplication.isPaused = true;
var dealers = new System.Collections.Generic.SortedDictionary<string, float>();
string cues = "";
System.Action<Game.Enemies.Enemy, object, float> onDamage = (e, source, dealt) =>
{
    string who = source is UnityEngine.Object o && o != null ? source.GetType().Name + ":" + o.name.Replace(' ', '_') : source != null ? source.GetType().Name : "";
    if (who == "")
    {
        var trace = new System.Diagnostics.StackTrace(false);
        for (int k = 0; k < trace.FrameCount && who == ""; k++)
        {
            var m = trace.GetFrame(k).GetMethod();
            string full = m != null && m.DeclaringType != null ? m.DeclaringType.FullName : "";
            if (full.StartsWith("Game.") && !full.StartsWith("Game.Enemies.Enemy") && full != "Game.Combat.Hits") who = "none/" + full + "." + m.Name;
        }
        if (who == "") who = "none/tool";
    }
    dealers.TryGetValue(who, out float had);
    dealers[who] = had + dealt;
};
System.Action<UnityEngine.Vector3, float> onAnnounce = (at, sec) => cues += " ann=" + at.x.ToString("0.0", ic) + "," + at.z.ToString("0.0", ic) + ";" + sec.ToString("0.0", ic);
System.Action<UnityEngine.Vector3> onUp = at => cues += " up=" + at.x.ToString("0.0", ic) + "," + at.z.ToString("0.0", ic);
enemy.DamagedBy += onDamage;
var heard = brain.Signature as Game.Bosses.BurrowSignature;
if (heard != null) { heard.SurfaceAnnounced += onAnnounce; heard.Surfaced += onUp; }
var kind = typeof(Game.Bosses.BurrowSignature);
System.Func<string, object> part = name => heard == null ? null : kind.GetField(name, flags)?.GetValue(heard);
System.Func<string> extra = () =>
{
    var gates = new System.Collections.Generic.List<string>();
    for (int s = 0; s < c.Structures.Count; s++) if (c.Structures[s] is Game.Towers.Tower g && g.Definition.BlocksGroundEnemies) gates.Add(c.Level.Grid.WorldToCell(g.Position).x + "," + c.Level.Grid.WorldToCell(g.Position).y + "=" + g.Health.Current.ToString("0.0", ic) + "/" + g.Health.Max.ToString("0", ic));
    var tracker = part("_burrows") as Game.Bosses.ThresholdTracker;
    var spots = part("_spots") as Game.Bosses.BurrowSpots;
    var lands = part("_landings") as Game.Levels.BurrowLandings;
    var windows = part("_windows") as Game.Bosses.BurrowWindows;
    int plan = -9;
    // The reach was the signature's own before M7b-3; since then GateBurrow holds it.
    object held = part("_reach");
    if (held == null && part("_gateBurrow") is object gateBurrow) held = gateBurrow.GetType().GetField("_reach", flags).GetValue(gateBurrow);
    var reach = held != null ? (Game.Bosses.BurrowReach)held : default;
    if (spots != null && tracker != null && !tracker.Done)
    {
        var before = typeof(Game.Bosses.BurrowWindows).GetField("_last", flags).GetValue(windows).ToString();
        float broken = before == "None" ? 0f : heard.Window.Break;
        plan = Game.Bosses.BurrowTarget.Plan(spots, enemy.PathProgress, tracker.Passed + 1 >= brain.Boss.Burrow.Thresholds.Length, broken, lands.LastGateProgress, reach, windows.Offered, lands.NextGateAfter(enemy.PathProgress)).Spot;
    }
    return " gates " + string.Join(";", gates) + " base " + c.BaseHealth.Current.ToString("0.0", ic) + " fired " + (tracker != null ? tracker.Passed : -1) + " due " + (tracker != null && tracker.IsDue(enemy.Health.BarFraction)) + " offered " + (windows != null && windows.Offered) + " plan " + plan;
};
bool onGate = a.Length > 3 && a[3] == "ongate";
string seen = "", last = brain.State;
int thrown = brain.Thrown.Count;
for (int i = 0; i < frames; i++)
{
    if (pics && pan != null) pan.SetView(enemy.Position, pan.PlayZoom);
    dealers.Clear(); cues = "";
    UnityEditor.EditorApplication.Step();
    frame++;
    if (enemy == null || !enemy.IsAlive) { seen = "dead"; break; }
    road = brain.State == (onGate ? "OnGate" : "Road") ? road + 1 : 0;
    if (onGate && road == 45 && enemy.Health.BarFraction > 0.2f) enemy.Health.TakeDamage((enemy.Health.Max + enemy.Health.ArmorMax) * 0.25f, 1f);
    if (drive && road == 45 && enemy.Health.BarFraction > 0.2f) enemy.Health.TakeDamage((enemy.Health.Max + enemy.Health.ArmorMax) * 0.25f, 1f);
    double structures = 0;
    for (int s = 0; s < c.Structures.Count; s++) if (c.Structures[s] is Game.Towers.Tower t) structures += t.Health.Current;
    var burrow = brain.Signature as Game.Bosses.BurrowSignature;
    var p = enemy.Position;
    var mid = (bones[0].position + bones[1].position + bones[2].position + bones[3].position) * 0.25f;
    var fwd = body.forward; fwd.y = 0f; fwd.Normalize();
    var drawn = mid - fwd * (Rest * scale);
    float gap = new UnityEngine.Vector2(drawn.x - p.x, drawn.z - p.z).magnitude;
    string px = "-";
    if (pics && (brain.State == "Surfacing" || brain.State == "Exposed" || brain.State == "Road" || brain.State == "Roar" || brain.State == "Walking"))
    {
        foreach (var r in model.Renderers) r.forceRenderingOff = true;
        byte[] without = (byte[])draw().Clone();
        foreach (var r in model.Renderers) r.forceRenderingOff = false;
        byte[] with = draw();
        int n = 0;
        for (int k = 0; k + 2 < with.Length; k += 3) if (System.Math.Abs(with[k] - without[k]) + System.Math.Abs(with[k + 1] - without[k + 1]) + System.Math.Abs(with[k + 2] - without[k + 2]) > 24) n++;
        px = n.ToString();
        System.IO.File.WriteAllBytes("Logs/rM7b1/live/f" + frame.ToString("00000") + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex));
    }
    lines.Add(brain.State + " " + p.x.ToString("0.0000", ic) + " " + p.z.ToString("0.0000", ic) + " head " + enemy.Heading.x.ToString("0.000", ic) + " " + enemy.Heading.z.ToString("0.000", ic) + " conc " + enemy.IsConcealed + " prog " + enemy.PathProgress.ToString("0.000", ic) + " hp " + enemy.Health.Current.ToString("0.00", ic) + "/" + enemy.Health.Armor.ToString("0.00", ic) + " win " + (burrow != null && burrow.Window.IsOpen) + " tw " + structures.ToString("0.00", ic) + " thrown " + brain.Thrown.Count
        + " # n " + frame + " t " + UnityEngine.Time.time.ToString("0.000", ic) + " gap " + gap.ToString("0.00", ic) + " h " + mid.y.ToString("0.00", ic) + " drawn " + drawn.x.ToString("0.00", ic) + " " + drawn.z.ToString("0.00", ic) + " px " + px + " by " + (dealers.Count == 0 ? "-" : string.Join("|", System.Linq.Enumerable.Select(dealers, d => d.Key + "=" + d.Value.ToString("0.00", ic)))) + cues + extra());
    if (brain.Thrown.Count > thrown)
    {
        thrown = brain.Thrown.Count;
        var gun = brain.Thrown[thrown - 1];
        float far = gun != null ? new UnityEngine.Vector2(gun.Position.x - p.x, gun.Position.z - p.z).magnitude : -1f;
        System.IO.File.AppendAllText("Logs/rM7b1_thrown.txt", "frame " + frame + " threw " + (gun != null ? gun.Definition.name + " at " + c.Level.Grid.WorldToCell(gun.Position) : "-") + " from " + c.Level.Grid.WorldToCell(p) + " drawn " + c.Level.Grid.WorldToCell(drawn) + " reach " + far.ToString("0.00", ic) + System.Environment.NewLine);
    }
    if (a[1] != "-" && brain.State == a[1] && last != a[1]) { seen = "reached " + a[1] + " after " + (i + 1); break; }
    last = brain.State;
}
if (enemy != null) enemy.DamagedBy -= onDamage;
if (heard != null) { heard.SurfaceAnnounced -= onAnnounce; heard.Surfaced -= onUp; }
System.IO.File.AppendAllLines(path, lines);
System.IO.File.WriteAllText("Logs/rM7b1_road.txt", road + " " + frame);
if (pics) { rt.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex); }
if (enemy == null) return "gone";
return enemy.Position.x.ToString("0.00", ic) + " " + enemy.Position.z.ToString("0.00", ic) + " " + brain.State + " " + seen;

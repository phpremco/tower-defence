// S5 round M7a: the Gravemaw's game state on every frame (rM7a_boss.sh), to Logs/rM7a_boss.txt. Arg file rM7a_boss_arg.txt: "<frames> <stop state or ->".
// "seed" as first word: seeds the random stream, sets the boss aside for the log and clears it. Whenever it has walked its
// road for 45 frames it loses a quarter of its health, so it dives again. View-only values are behind the "#".
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/rM7a_boss_arg.txt").Trim().Split(' ');
var ic = System.Globalization.CultureInfo.InvariantCulture;
string path = "Logs/rM7a_boss.txt";
if (a[0] == "seed") { UnityEngine.Random.InitState(7); System.IO.File.WriteAllText(path, ""); System.IO.File.WriteAllText("Logs/rM7a_boss_road.txt", "0"); return "seeded"; }
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var brain = UnityEngine.Object.FindAnyObjectByType<Game.Bosses.ContinentBossBrain>();
if (brain == null) return "no boss";
var enemy = brain.GetComponent<Game.Enemies.Enemy>();
var view = brain.GetComponent<Game.Enemies.EnemyView>();
var shown = typeof(Game.Enemies.EnemyView).GetProperty("ShownPosition");
var bodyField = typeof(Game.Enemies.EnemyView).GetField("_body", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var burrow = brain.Signature as Game.Bosses.BurrowSignature;
int road = int.Parse(System.IO.File.ReadAllText("Logs/rM7a_boss_road.txt"));
var lines = new System.Collections.Generic.List<string>();
int frames = int.Parse(a[0]);
UnityEditor.EditorApplication.isPaused = true;
string seen = "";
string last = brain.State;
for (int i = 0; i < frames; i++)
{
    UnityEditor.EditorApplication.Step();
    if (enemy == null || !enemy.IsAlive) { seen = "dead"; break; }
    road = brain.State == "Road" ? road + 1 : 0;
    if (road == 45 && enemy.Health.BarFraction > 0.2f)
    {
        float before = enemy.Health.Current;
        enemy.Health.TakeDamage((enemy.Health.Max + enemy.Health.ArmorMax) * 0.25f, 1f);
    }

    double structures = 0;
    for (int s = 0; s < c.Structures.Count; s++) if (c.Structures[s] is Game.Towers.Tower t) structures += t.Health.Current;
    var p = enemy.Position;
    lines.Add(brain.State + " " + p.x.ToString("0.0000", ic) + " " + p.z.ToString("0.0000", ic) + " head " + enemy.Heading.x.ToString("0.000", ic) + " " + enemy.Heading.z.ToString("0.000", ic) + " conc " + enemy.IsConcealed + " prog " + enemy.PathProgress.ToString("0.000", ic) + " hp " + enemy.Health.Current.ToString("0.00", ic) + "/" + enemy.Health.Armor.ToString("0.00", ic) + " win " + (burrow != null && burrow.Window.IsOpen) + " tw " + structures.ToString("0.00", ic)
        + " # t " + UnityEngine.Time.time.ToString("0.000", ic) + " rnd " + UnityEngine.JsonUtility.ToJson(UnityEngine.Random.state).GetHashCode() + " shown " + (shown != null ? ((UnityEngine.Vector3)shown.GetValue(view)).ToString("0.00", ic) : "-"));
    if (a.Length > 1 && a[1] != "-" && brain.State == a[1] && last != a[1]) { seen = "reached " + a[1] + " after " + (i + 1); break; }
    last = brain.State;
}
System.IO.File.AppendAllLines(path, lines);
System.IO.File.WriteAllText("Logs/rM7a_boss_road.txt", road.ToString());
if (enemy == null) return "gone";
var body = (UnityEngine.Transform)bodyField.GetValue(view);
var sp = shown != null ? (UnityEngine.Vector3)shown.GetValue(view) : enemy.Position;
return sp.x.ToString("0.00", ic) + " " + sp.z.ToString("0.00", ic) + " " + enemy.Position.x.ToString("0.00", ic) + " " + enemy.Position.z.ToString("0.00", ic) + " " + brain.State + " " + seen;

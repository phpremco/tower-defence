// S5 round M7b-1: sends the Gravemaw, walking its road, to one known spot by its own way (BurrowSignature.BurrowToSpot),
// whatever the plan would choose. Arg file rM7b1_force_arg.txt: "<index in road order>", or "heal", or "strike" (a blast
// on it under the ground), or "fall" (the first gate is destroyed).
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
string arg = System.IO.File.ReadAllText("Tools/PlayTest/rM7b1_force_arg.txt").Trim();
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
if (arg == "fall")
{
    var cell = c.Level.Blockades[0].Cell;
    for (int s = 0; s < c.Structures.Count; s++)
        if (c.Structures[s] is Game.Towers.Tower t && t.Definition.BlocksGroundEnemies && (t.Position - c.Level.Road.CentreOf(cell)).magnitude < 1.5f) { t.TakeDamage(1e6f); return "fell: gate at " + cell + " alive " + t.IsAlive; }
    return "no gate found";
}
var brain = UnityEngine.Object.FindAnyObjectByType<Game.Bosses.ContinentBossBrain>();
if (brain == null) return "no boss";
var enemy = brain.GetComponent<Game.Enemies.Enemy>();
if (arg == "heal") { typeof(Game.Combat.Health).GetProperty("Current").SetValue(enemy.Health, enemy.Health.Max); return "hp " + enemy.Health.Current; }
if (arg == "strike") { enemy.TakeDamageFrom(1f, null, true); return "struck at " + c.Level.Grid.WorldToCell(enemy.Position) + " state " + brain.State; }
var signature = (Game.Bosses.BurrowSignature)brain.Signature;
var landings = (Game.Levels.BurrowLandings)signature.GetType().GetField("_landings", flags).GetValue(signature);
var life = brain.GetType().GetField("_life", flags);
brain.StopCoroutine((UnityEngine.Coroutine)life.GetValue(brain));
var field = (Game.Bosses.BossField)brain.GetType().GetField("_field", flags).GetValue(brain);
enemy.SetDirected(true);
field.Refresh();
signature.GetType().GetMethod("MarkScarred", flags).Invoke(signature, null);
typeof(Game.Bosses.ContinentBossBrain).GetProperty("State").SetValue(brain, "Burrow");
var landing = landings.All[int.Parse(arg)];
var way = (System.Collections.IEnumerator)signature.GetType().GetMethod("BurrowToSpot", flags).Invoke(signature, new object[] { landing, 3f });
life.SetValue(brain, brain.StartCoroutine(way));
return "to spot " + c.Level.BurrowSpots[landing.Spot] + " landing " + c.Level.Grid.WorldToCell(landing.Stand) + " from " + c.Level.Grid.WorldToCell(enemy.Position) + " state " + brain.State;

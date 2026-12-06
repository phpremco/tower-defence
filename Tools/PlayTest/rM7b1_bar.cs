// S5 round M7b-1: the Medium Gravemaw of wave 60: its data times the finale multiplier 0.25 (a bar of 9956).
var boss = UnityEngine.Object.FindAnyObjectByType<Game.Bosses.ContinentBossBrain>();
if (boss == null) return "no boss";
var h = boss.GetComponent<Game.Enemies.Enemy>().Health;
var t = typeof(Game.Combat.Health);
t.GetProperty("Max").SetValue(h, 6637.5f); t.GetProperty("Current").SetValue(h, 6637.5f);
t.GetProperty("ArmorMax").SetValue(h, 3318.75f); t.GetProperty("Armor").SetValue(h, 3318.75f);
return "bar " + (h.Max + h.ArmorMax) + " fraction " + h.BarFraction;

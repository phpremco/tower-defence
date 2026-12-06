// S5 round M7b-2: the Gravemaw's bar set from a file. rM7b2_bar_arg.txt: "<bar>" (body plus armour, as spawned). The
// body is two thirds and the armour one third, as the asset has them (26550 and 13275 at book health). UNTESTED as
// written: rM7b1_bar.cs with the two numbers read from the file.
var boss = UnityEngine.Object.FindAnyObjectByType<Game.Bosses.ContinentBossBrain>();
if (boss == null) return "no boss";
float bar = float.Parse(System.IO.File.ReadAllText("Tools/PlayTest/rM7b2_bar_arg.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture);
float body = bar * 2f / 3f, armour = bar / 3f;
var h = boss.GetComponent<Game.Enemies.Enemy>().Health;
var t = typeof(Game.Combat.Health);
t.GetProperty("Max").SetValue(h, body); t.GetProperty("Current").SetValue(h, body);
t.GetProperty("ArmorMax").SetValue(h, armour); t.GetProperty("Armor").SetValue(h, armour);
return "bar " + (h.Max + h.ArmorMax) + " fraction " + h.BarFraction;

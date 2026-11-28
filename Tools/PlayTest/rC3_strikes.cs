// S5 round C3: the state of the level's lightning clocks (a diagnosis for the stills).
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var list = (System.Collections.IList)typeof(Game.Levels.LevelEventSchedule).GetField("_strikes", flags).GetValue(c.Events);
string s = "wave " + c.WaveNumber + " scale " + UnityEngine.Time.timeScale + " dt " + UnityEngine.Time.deltaTime + " time " + UnityEngine.Time.time + " strikes " + list.Count;
foreach (object o in list)
{
    var t = o.GetType();
    s += " [cell " + t.GetField("Cell").GetValue(o) + " wait " + t.GetField("Wait").GetValue(o) + " fuse " + t.GetField("Fuse").GetValue(o) + " marked " + t.GetField("Marked").GetValue(o) + "]";
}
return s;

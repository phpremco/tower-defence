// S5 round M7b-4: reads (never writes) the running level's origins director and the nest the code gives each Roller of the
// wave that just started; "None" means SpawnFromNest falls back to the road start for a creature without an element.
var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var lc = UnityEngine.Object.FindAnyObjectByType<Game.Levels.LevelController>();
var origins = typeof(Game.Levels.LevelController).GetField("_origins", f).GetValue(lc);
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var nests = c.Level.Nests;
return "origins " + (origins == null ? "NULL" : "set") + ", spawnOrigins asset " + (c.Level.SpawnOrigins == null ? "NULL" : c.Level.SpawnOrigins.name) + ", nests " + nests.Length + (nests.Length > 0 ? " first " + nests[0].Cell + " element " + nests[0].Element : "") + ", wave " + c.WaveNumber + ", fast forward " + c.FastForwardAllowed;

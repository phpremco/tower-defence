// S5 round M7a, stage only: every dialogue counts as never seen, in memory.
if (!UnityEngine.Application.productName.Contains("stage")) return "not the stage";
var progress = Game.Core.Services.Get<Game.Economy.ProgressService>();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
var data = (Game.Economy.ProgressData)typeof(Game.Economy.ProgressService).GetProperty("Data", flags).GetValue(progress);
int n = data.SeenStoryIds.Count;
data.SeenStoryIds.Clear();
return "seen dialogues cleared: " + n;

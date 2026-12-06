// S5 round M1: loads campaign node "<index> <difficulty> [whiteout <from> <to>]" (Tools/PlayTest/rM1_load_arg.txt) from a
// Boot play session. With "whiteout" the level is a run-time copy that also carries a squall over those waves, so the
// blank preview can be seen on a level that has none; the level asset is not touched.
string[] args = System.IO.File.ReadAllText("Tools/PlayTest/rM1_load_arg.txt").Trim().Split(' ');
var catalog = Game.Core.Services.Get<Game.Levels.CampaignCatalog>();
var node = catalog.Nodes[int.Parse(args[0])];
var difficulty = catalog.Difficulties[int.Parse(args[1])];
Game.Levels.LevelDefinition level = node.Level;
if (args.Length > 4 && args[2] == "whiteout")
{
    level = UnityEngine.Object.Instantiate(node.Level);
    level.name = node.Level.name;
    var events = new System.Collections.Generic.List<Game.Levels.LevelEvent>(level.Events);
    events.Add(Game.Levels.LevelEvent.Whiteout(int.Parse(args[3]), int.Parse(args[4])));
    typeof(Game.Levels.LevelDefinition).GetField("_events", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(level, events.ToArray());
}

Game.Core.Services.Register(new Game.Levels.LevelSession(level, difficulty, seed: 7));
UnityEngine.SceneManagement.SceneManager.LoadScene(Game.Core.SceneNames.Level);
return "loading " + level.name + " on " + difficulty.name + " with " + level.Events.Length + " event(s)";

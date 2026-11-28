// Round 88m: r37_load.cs with the story on (a briefing session, as the map's play button starts one), for stills of a
// dialogue. Tools/PlayTest/r37_load_arg.txt: "<node index> <difficulty index>".
string[] args = System.IO.File.ReadAllText("Tools/PlayTest/r37_load_arg.txt").Trim().Split(' ');
var catalog = Game.Core.Services.Get<Game.Levels.CampaignCatalog>();
var node = catalog.Nodes[int.Parse(args[0])];
var difficulty = catalog.Difficulties[int.Parse(args[1])];
Game.Core.Services.Register(new Game.Levels.LevelSession(node.Level, difficulty, true));
UnityEngine.SceneManagement.SceneManager.LoadScene(Game.Core.SceneNames.Level);
return "loading " + node.Level.name + " on " + difficulty.name + " with its story";

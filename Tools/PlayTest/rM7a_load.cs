// S5 round M7a: rM1_load.cs as the game starts a level for a player: with the briefing, the recon, the story and the focus moments.
// Tools/PlayTest/rM1_load_arg.txt: "<node index> <difficulty>". Stage only: marks the level's dialogues unseen in the stage's own save.
if (!UnityEngine.Application.productName.Contains("stage")) return "not the stage";
string[] args = System.IO.File.ReadAllText("Tools/PlayTest/rM1_load_arg.txt").Trim().Split(' ');
var catalog = Game.Core.Services.Get<Game.Levels.CampaignCatalog>();
var node = catalog.Nodes[int.Parse(args[0])];
var difficulty = catalog.Difficulties[int.Parse(args[1])];
Game.Core.Services.Register(new Game.Levels.LevelSession(node.Level, difficulty, true));
UnityEngine.SceneManagement.SceneManager.LoadScene(Game.Core.SceneNames.Level);
return "loading " + node.Level.name + " on " + difficulty.name + " with the briefing";

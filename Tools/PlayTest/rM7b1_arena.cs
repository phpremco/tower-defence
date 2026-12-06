// S5 round M7b-1: the Gravemaw's boss arena with a session seed, from a Boot play session (GravemawArenaTests' own way in).
var catalog = Game.Core.Services.Get<Game.Levels.CampaignCatalog>();
var arena = catalog.BossArena;
var gravemaw = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Enemies.EnemyDefinition>("Assets/_Project/Data/Enemies/Gravemaw.asset");
Game.Core.Services.Register(new Game.Levels.LevelSession(arena.Level, arena.Difficulty, false, null, arena.WavesFor(gravemaw), arena.StartingMoney, 7));
UnityEngine.SceneManagement.SceneManager.LoadScene(Game.Core.SceneNames.Level);
return "loading " + arena.Level.name;

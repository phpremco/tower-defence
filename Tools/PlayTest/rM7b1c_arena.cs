// S5 round M7b-1c: rM7b1_arena.cs for any boss of the arena, on that boss's own arena level (rM7b1c_arena_arg.txt: its name).
var catalog = Game.Core.Services.Get<Game.Levels.CampaignCatalog>();
var arena = catalog.BossArena;
var boss = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Enemies.EnemyDefinition>("Assets/_Project/Data/Enemies/" + System.IO.File.ReadAllText("Tools/PlayTest/rM7b1c_arena_arg.txt").Trim() + ".asset");
Game.Core.Services.Register(new Game.Levels.LevelSession(arena.LevelFor(boss), arena.Difficulty, false, null, arena.WavesFor(boss), arena.StartingMoney, 7));
UnityEngine.SceneManagement.SceneManager.LoadScene(Game.Core.SceneNames.Level);
return "loading " + arena.LevelFor(boss).name + " for " + boss.name;

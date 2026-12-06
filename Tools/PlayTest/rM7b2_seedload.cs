// S5 round M7b-2: rM7a_seedload.cs with the player's permanent upgrades set in memory before the level loads (never
// through a save file). Tools/PlayTest/rM1_load_arg.txt: "<node> <difficulty>". Tools/PlayTest/rM7b2_player_arg.txt:
//   KEEP                      the session's own ProgressService, untouched (what the stage's Boot scene registered)
//   BOT                       the bot games' player of this node and difficulty (ProbePlayer.StateFor, not fresh)
//   SET Id=level ... perk:Id  exactly these upgrade levels and hero perks, every gun of the level owned
// BOT and SET go through ProbePlayer.Install, the same in-memory ProgressService the probe's bot games play on.
string[] args = System.IO.File.ReadAllText("Tools/PlayTest/rM1_load_arg.txt").Trim().Split(' ');
string[] player = System.IO.File.ReadAllText("Tools/PlayTest/rM7b2_player_arg.txt").Trim().Split(' ');
var catalog = Game.Core.Services.Get<Game.Levels.CampaignCatalog>();
int node = int.Parse(args[0]), difficultyIndex = int.Parse(args[1]);
Game.Levels.LevelDefinition level = catalog.Nodes[node].Level;
var difficulty = catalog.Difficulties[difficultyIndex];
string said = "KEEP";
if (player[0] != "KEEP")
{
    System.Type probe = null;
    foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
    {
        probe = assembly.GetType("Game.Tests.ProbePlayer");
        if (probe != null) break;
    }
    if (probe == null) return "no ProbePlayer";
    const System.Reflection.BindingFlags statics = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
    Game.Balance.PlayerState state;
    if (player[0] == "BOT")
    {
        state = (Game.Balance.PlayerState)probe.GetMethod("StateFor", statics).Invoke(null, new object[] { catalog, node, difficultyIndex, false });
    }
    else
    {
        state = new Game.Balance.PlayerState();
        for (int i = 1; i < player.Length; i++)
        {
            if (player[i].StartsWith("perk:")) state.HeroPerks.Add(player[i].Substring(5));
            else state.UpgradeLevels[player[i].Split('=')[0]] = int.Parse(player[i].Split('=')[1]);
        }
    }
    var owned = new System.Collections.Generic.List<string>();
    foreach (var tower in level.AvailableTowers) owned.Add(tower.Id);
    var install = probe.GetMethod("Install", statics, null, new[] { typeof(Game.Levels.CampaignCatalog), typeof(Game.Balance.PlayerState), typeof(System.Collections.Generic.IEnumerable<string>) }, null);
    install.Invoke(null, new object[] { catalog, state, owned });
    var keys = new System.Collections.Generic.List<string>();
    foreach (var pair in state.UpgradeLevels) keys.Add(pair.Key + "=" + pair.Value);
    keys.Sort(System.StringComparer.Ordinal);
    var perks = new System.Collections.Generic.List<string>(state.HeroPerks);
    perks.Sort(System.StringComparer.Ordinal);
    said = player[0] + " upgrades " + string.Join(" ", keys) + " perks " + string.Join(" ", perks);
}

Game.Core.Services.Register(new Game.Levels.LevelSession(level, difficulty, seed: 7));
UnityEngine.SceneManagement.SceneManager.LoadScene(Game.Core.SceneNames.Level);
return "loading " + level.name + " on " + difficulty.name + ", player " + said;

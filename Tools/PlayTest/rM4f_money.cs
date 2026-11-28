// S5 round M4f: the start money of Basalt Gate per difficulty as the game reads it.
var level = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.LevelDefinition>("Assets/_Project/Data/Levels/Level_C1_11.asset");
var sb = new System.Text.StringBuilder();
foreach (string d in new[] { "Easy", "Medium", "Hard", "Psycho" })
{
    var difficulty = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.DifficultyProfile>("Assets/_Project/Data/Difficulty/" + d + ".asset");
    sb.Append(d).Append(' ').Append(level.TryGetStartMoney(difficulty, out int money) ? money.ToString() : "shared").Append(" | ");
}
return sb.ToString();

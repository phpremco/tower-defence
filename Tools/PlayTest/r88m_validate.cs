// Round 88m: the level validator on every level asset, one line a level ("name: N errors" and the errors).
var sb = new System.Text.StringBuilder();
foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:LevelDefinition", new[] { "Assets/_Project/Data/Levels" }))
{
    var level = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.LevelDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
    var errors = new System.Collections.Generic.List<string>();
    Game.Levels.LevelValidator.Validate(level, errors);
    sb.Append(level.name).Append(": ").Append(errors.Count).Append(" errors");
    foreach (string error in errors) sb.Append("\n  ").Append(error);
    sb.Append('\n');
}
return sb.ToString();

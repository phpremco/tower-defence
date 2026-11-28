// Round 88k: a level's cleared-ground values as its theme holds them. A VisualTheme field added while the editor is up
// keeps the value of its first compile in the loaded asset: restart the stage's editor after changing a field's default.
// Tools/PlayTest/r88i_probe_arg.txt: the level asset name.
string name = System.IO.File.ReadAllText("Tools/PlayTest/r88i_probe_arg.txt").Trim();
var level = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Levels.LevelDefinition>("Assets/_Project/Data/Levels/" + name + ".asset");
return UnityEditor.AssetDatabase.GetAssetPath(level.Theme) + ": cracks " + level.Theme.ClearedCracks + " crack glow " + level.Theme.ClearedCrackGlow + " darkening " + level.Theme.ClearedDarkening;

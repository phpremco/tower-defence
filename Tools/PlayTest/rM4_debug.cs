// S5 round M4: what the loaded level's landmarks became in the scene (the set's piece, its bounds, the ground's height, the lights).
var session = Game.Core.Services.Get<Game.Levels.LevelSession>();
Game.Levels.LevelDefinition level = session.Level;
var text = new System.Text.StringBuilder();
foreach (Game.Levels.LevelLandmark landmark in level.Landmarks)
{
    Game.Levels.EnvironmentMesh mesh = level.Theme.Environment.Landmark(landmark.Mesh);
    text.Append(landmark.Mesh).Append(mesh == null ? " NOT IN SET" : " bounds " + mesh.Mesh.bounds + " material " + mesh.MaterialFor(false).name + " shader " + mesh.MaterialFor(false).shader.name).Append(" | ");
}
foreach (UnityEngine.Light light in UnityEngine.Object.FindObjectsByType<UnityEngine.Light>(UnityEngine.FindObjectsSortMode.None))
{
    if (light.name.StartsWith("Landmark")) text.Append(light.name).Append(' ').Append(light.transform.position).Append(" i ").Append(light.intensity).Append(" r ").Append(light.range).Append(" | ");
}
var instancer = UnityEngine.Object.FindFirstObjectByType<Game.Levels.EnvironmentInstancer>();
var batches = (System.Collections.IList)typeof(Game.Levels.EnvironmentInstancer).GetField("_batches", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(instancer);
foreach (object batch in batches)
{
    var mesh = (UnityEngine.Mesh)batch.GetType().GetField("Mesh").GetValue(batch);
    if (mesh == null || !mesh.name.Contains("Landmark")) continue;
    var all = batch.GetType().GetField("All").GetValue(batch) as UnityEngine.Matrix4x4[];
    var shown = batch.GetType().GetField("Matrices").GetValue(batch) as UnityEngine.Matrix4x4[];
    text.Append("batch ").Append(mesh.name).Append(" all ").Append(all == null ? -1 : all.Length).Append(" shown ").Append(shown == null ? -1 : shown.Length);
    if (all != null && all.Length > 0) text.Append(" at ").Append(all[0].GetPosition()).Append(" scale ").Append(all[0].lossyScale);
    text.Append(" | ");
}
text.Append("batches ").Append(batches.Count).Append(" low ").Append(Game.Core.ModelQuality.IsLow);
return text.ToString();

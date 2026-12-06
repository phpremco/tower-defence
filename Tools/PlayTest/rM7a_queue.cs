// S5 round M7a: what is said, queued and waiting, and the seen flag of the dialogues that matter (reads only).
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
var listener = UnityEngine.Object.FindAnyObjectByType<Game.Levels.LevelStoryListener>();
var sb = new System.Text.StringBuilder();
sb.Append("wave ").Append(c.WaveNumber).Append(" focus ").Append(c.Focus != null && c.Focus.IsActive).Append(" talk ").Append(c.Dialogue != null && c.Dialogue.IsPlaying ? c.Dialogue.Current.name : "-").Append(" queue");
var queue = (System.Collections.IEnumerable)c.Dialogue.GetType().GetField("_queue", flags).GetValue(c.Dialogue);
foreach (Game.Levels.DialogueDefinition d in queue) sb.Append(' ').Append(d.name);
foreach (string list in new[] { "_pendingWave", "_pending" })
{
    sb.Append(" | ").Append(list);
    foreach (Game.Levels.DialogueDefinition d in (System.Collections.IEnumerable)listener.GetType().GetField(list, flags).GetValue(listener)) sb.Append(' ').Append(d.name);
}
var progress = Game.Core.Services.Get<Game.Economy.ProgressService>();
foreach (string id in new[] { "Dlg_L19_SpanFalls", "Dlg_L19_Span", "Dlg_L17_Larva", "Dlg_L20_Cameo" }) sb.Append(" | seen ").Append(id).Append(' ').Append(progress.HasSeenStory(id));
return sb.ToString();

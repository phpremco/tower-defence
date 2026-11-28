// Round 88m: what the story and the lean marker are doing right now (for the swing call's still).
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var hud = UnityEngine.Object.FindAnyObjectByType<Game.UI.HudView>();
string id = c.Dialogue != null && c.Dialogue.Current != null ? c.Dialogue.Current.Id : "";
return "story " + c.StoryEnabled + " briefing " + c.BriefingPending + " recon " + c.ReconPending + " playing " + (c.Dialogue != null && c.Dialogue.IsPlaying) + " " + id + " queued " + (c.Dialogue != null ? c.Dialogue.QueuedCount : -1) + " countdown " + c.NextWaveCountdown.ToString("0.0") + " marker " + (hud != null && hud.FrontLeanMarker != null && hud.FrontLeanMarker.Showing);

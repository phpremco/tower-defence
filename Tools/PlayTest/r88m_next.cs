// Round 88m: pins the HUD on the countdown to one wave of the loaded level, for stills of the next-wave preview's road
// rows and the pulse at the heavy entrance: the wave timeline is switched off, the context's next wave and countdown
// are set and the HUD is refreshed. Tools/PlayTest/r88m_next_arg.txt: "<wave number> [countdown seconds]".
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
string[] a = System.IO.File.ReadAllText("Tools/PlayTest/r88m_next_arg.txt").Trim().Split(' ');
var controller = UnityEngine.Object.FindAnyObjectByType<Game.Levels.LevelController>();
if (controller != null) controller.enabled = false;
var waves = c.Level.GetWaves(c.Difficulty);
int number = int.Parse(a[0]);
c.WaveNumber = number - 1;
c.NextWave = waves[number - 1];
c.NextWaveCountdown = a.Length > 1 ? float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture) : 9f;
c.Changed.Raise();
var hud = UnityEngine.Object.FindAnyObjectByType<Game.UI.HudView>();
var sb = new System.Text.StringBuilder("next wave " + number + " lean path " + c.NextWave.LeanPath + " swing " + Game.Levels.FrontSplit.IsSwing(waves, number - 1));
if (hud != null && hud.WavePreview != null && hud.WavePreview.Roads != null)
{
    sb.Append(" rows");
    foreach (var share in hud.WavePreview.Roads.Shares) sb.Append(' ').Append(share.PathIndex).Append(':').Append(share.Count).Append(share.Heavy ? "H" : "");
    sb.Append(" marker ").Append(hud.FrontLeanMarker != null && hud.FrontLeanMarker.Showing);
}
return sb.ToString();

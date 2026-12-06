// S5 round M7b-2: why a waves-off run stops: time scale, the level's outcome, the base's health and the living creatures.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var ic = System.Globalization.CultureInfo.InvariantCulture;
int alive = 0;
var names = new System.Collections.Generic.SortedDictionary<string, int>();
foreach (var e in UnityEngine.Object.FindObjectsByType<Game.Enemies.Enemy>(UnityEngine.FindObjectsSortMode.None))
{
    if (!e.IsAlive) continue;
    alive++;
    string key = e.name.Replace("(Clone)", "");
    names[key] = names.TryGetValue(key, out int n) ? n + 1 : 1;
}
var text = new System.Text.StringBuilder();
foreach (var pair in names) text.Append(' ').Append(pair.Key).Append('x').Append(pair.Value);
return "timeScale " + UnityEngine.Time.timeScale.ToString("0.##", ic) + " outcome " + c.Outcome + " base " + c.BaseHealth.Current.ToString("0", ic) + "/" + c.BaseHealth.Max.ToString("0", ic)
    + " paused " + c.Paused + " held " + c.Held + " storyBusy " + c.StoryBusy + " wave " + c.WaveNumber + " money " + c.Wallet.Money + " alive " + alive + ":" + text;

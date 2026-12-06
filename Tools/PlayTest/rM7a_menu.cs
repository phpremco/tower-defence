// S5 round M7a: leaves the level through the pause menu's own buttons: the first call presses "quit to map", the second its
// confirmation; each prints the scene and the labels on show.
string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
var view = UnityEngine.Object.FindAnyObjectByType<Game.UI.PauseMenuView>();
if (view == null) return scene + " (no pause menu)";
var sb = new System.Text.StringBuilder(scene + ":");
UnityEngine.UI.Button press = null;
foreach (var b in view.GetComponentsInChildren<UnityEngine.UI.Button>(false))
{
    var label = b.GetComponentInChildren<UnityEngine.UI.Text>();
    string text = label != null ? label.text : b.name;
    sb.Append(" [").Append(text).Append(']');
    string low = text.ToLowerInvariant();
    if (press == null && (low.Contains("map") || low.Contains("leave") || low.Contains("quit") || low.Contains("yes"))) press = b;
}
if (press != null) { press.onClick.Invoke(); sb.Append(" pressed ").Append(press.name); }
return sb.ToString();

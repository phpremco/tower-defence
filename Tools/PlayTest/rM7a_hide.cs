// S5 round M7a: hides every renderer whose name (with its parent's) holds the text in Tools/PlayTest/rM7a_hide_arg.txt; "-" shows
// what was hidden again. "instanced" hides the instanced environment.
string arg = System.IO.File.ReadAllText("Tools/PlayTest/rM7a_hide_arg.txt").Trim();
int n = 0;
foreach (var i in UnityEngine.Object.FindObjectsByType<Game.Levels.EnvironmentInstancer>(UnityEngine.FindObjectsSortMode.None)) { i.enabled = arg != "instanced"; }
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None))
{
    if (r.forceRenderingOff) r.forceRenderingOff = false;
    string name = (r.transform.parent != null ? r.transform.parent.name + "/" : "") + r.name;
    if (arg != "-" && name.Contains(arg)) { r.forceRenderingOff = true; n++; }
}
return "hidden " + n + " for " + arg;

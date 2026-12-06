// S5 round M7a: every living creature is coated with the Acid Sprayer's film (level 3), as hundreds would be in a late
// wave; prints how many, how many numbers have shown and the last one.
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var def = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>("Assets/_Project/Data/Towers/AcidSprayer.asset");
int n = 0, big = 0; float x = 0f, z = 0f;
foreach (var e in UnityEngine.Object.FindObjectsByType<Game.Enemies.Enemy>(UnityEngine.FindObjectsSortMode.None))
{
    if (!e.IsAlive || !e.gameObject.activeInHierarchy) continue;
    e.ApplyCondition(def.ConditionAt(def.MaxLevelIndex), null);
    n++;
    if (e.Health.Max > 250f) { big++; x = e.Position.x; z = e.Position.z; }
}
var view = UnityEngine.Object.FindAnyObjectByType<Game.Levels.FilmNumbersView>();
int showing = 0;
foreach (UnityEngine.Transform t in view.transform) if (t.name == "FilmNumber" && t.gameObject.activeSelf) showing++;
var ic = System.Globalization.CultureInfo.InvariantCulture;
return "coated " + n + " big " + big + " shown " + view.Count + " last " + view.Last + " showing " + showing + " at " + x.ToString("0.0", ic) + " " + z.ToString("0.0", ic);

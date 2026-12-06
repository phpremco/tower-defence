// S5 round M7a: coats every living creature with the Acid Sprayer's film (level 3); prints "boss x z;big x z;small x z;mid x z".
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var def = UnityEditor.AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>("Assets/_Project/Data/Towers/AcidSprayer.asset");
var ic = System.Globalization.CultureInfo.InvariantCulture;
var at = new System.Collections.Generic.Dictionary<string, UnityEngine.Vector3>();
var count = new System.Collections.Generic.Dictionary<string, int>();
foreach (var e in UnityEngine.Object.FindObjectsByType<Game.Enemies.Enemy>(UnityEngine.FindObjectsSortMode.None))
{
    if (!e.IsAlive || !e.gameObject.activeInHierarchy) continue;
    e.ApplyCondition(def.ConditionAt(def.MaxLevelIndex), null);
    string key = e.Definition.IsBoss ? "boss" : e.Health.Max > 150f ? "big" : "small";
    foreach (string k in new[] { key, "mid" })
    {
        if (!at.ContainsKey(k)) { at[k] = UnityEngine.Vector3.zero; count[k] = 0; }
        at[k] += e.Position; count[k]++;
    }
}
var sb = new System.Text.StringBuilder();
foreach (var k in at.Keys) { var p = at[k] / count[k]; sb.Append(k).Append(' ').Append(p.x.ToString("0.0", ic)).Append(' ').Append(p.z.ToString("0.0", ic)).Append(';'); }
foreach (var k in count.Keys) sb.Append("n_").Append(k).Append(' ').Append(count[k]).Append(" 0;");
return sb.ToString();

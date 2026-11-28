// S5 round M4f: the state of every living boss: body, plate, what it is doing; with "strip <share>" in
// Tools/PlayTest/rM4f_warlord_arg.txt its plate is first cut to that share (so a regrowth has something to grow),
// with "regrow" its Regrow power is primed to fire in half a second.
string arg = System.IO.File.Exists("Tools/PlayTest/rM4f_warlord_arg.txt") ? System.IO.File.ReadAllText("Tools/PlayTest/rM4f_warlord_arg.txt").Trim() : "";
var inv = System.Globalization.CultureInfo.InvariantCulture;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var sb = new System.Text.StringBuilder();
foreach (var enemy in UnityEngine.Object.FindObjectsByType<Game.Enemies.Enemy>(UnityEngine.FindObjectsSortMode.None))
{
    if (!enemy.IsAlive || !enemy.Definition.IsBoss) continue;
    var h = enemy.Health;
    if (arg.StartsWith("strip"))
    {
        float share = float.Parse(arg.Split(' ')[1], inv);
        h.LowerTo(h.Current, h.Armor * share);
    }
    var abilities = enemy.GetComponent<Game.Enemies.BossAbilities>();
    if (arg == "regrow" && abilities != null)
    {
        var timers = (float[])typeof(Game.Enemies.BossAbilities).GetField("_timers", flags).GetValue(abilities);
        for (int i = 0; i < enemy.Definition.Abilities.Length && i < timers.Length; i++) if (enemy.Definition.Abilities[i].Kind == Game.Enemies.BossAbilityKind.Regrow) timers[i] = 0.5f;
    }
    sb.Append(enemy.Definition.name).Append(" at ").Append(enemy.Position.x.ToString("0.0", inv)).Append(",").Append(enemy.Position.z.ToString("0.0", inv)).Append(" body ").Append(h.Current.ToString("0", inv)).Append("/").Append(h.Max.ToString("0", inv)).Append(" plate ").Append(h.Armor.ToString("0", inv)).Append("/").Append(h.ArmorMax.ToString("0", inv)).Append(" | ");
}
return sb.Length > 0 ? sb.ToString() : "no boss";

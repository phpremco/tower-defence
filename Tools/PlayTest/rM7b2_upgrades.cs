// S5 round M7b-2: which permanent upgrades the level session really plays with, and what they do to the guns that
// stand: the ProgressService's upgrade levels and hero perks, the level's global modifiers, the first gate's and the
// base's health, and for every kind of gun built the damage, range and fire interval of its level by the book and
// as that gun fires (its own modifiers, read off the Tower).
if (!Game.Core.Services.TryGet(out Game.Levels.LevelContext c)) return "no context";
var ic = System.Globalization.CultureInfo.InvariantCulture;
var progress = Game.Core.Services.Get<Game.Economy.ProgressService>();
var ups = new System.Collections.Generic.List<string>();
foreach (var u in progress.Data.Upgrades) if (u.Level > 0) ups.Add(u.Id + "=" + u.Level);
ups.Sort(System.StringComparer.Ordinal);
var perks = new System.Collections.Generic.List<string>(progress.Data.UnlockedHeroPerkIds);
perks.Sort(System.StringComparer.Ordinal);
var g = c.GlobalModifiers;
var text = new System.Text.StringBuilder();
text.Append("upgrades [").Append(string.Join(" ", ups)).Append("] perks [").Append(string.Join(" ", perks)).Append("]");
text.Append(" global: gates x").Append(g.BlockadeHealthMultiplier.ToString("0.###", ic)).Append(" base +").Append(g.BaseHealthBonus).Append(" base weapon ").Append(g.BaseWeaponLevel)
    .Append(" hero damage x").Append(g.HeroDamageMultiplier.ToString("0.###", ic)).Append(" hero health x").Append(g.HeroHealthMultiplier.ToString("0.###", ic));
text.Append(" | base ").Append(c.BaseHealth.Current.ToString("0", ic)).Append("/").Append(c.BaseHealth.Max.ToString("0", ic));
var field = typeof(Game.Towers.Tower).GetField("_modifiers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var seen = new System.Collections.Generic.HashSet<string>();
var towers = new System.Collections.Generic.List<Game.Towers.Tower>(UnityEngine.Object.FindObjectsByType<Game.Towers.Tower>(UnityEngine.FindObjectsSortMode.None));
towers.Sort((x, y) => string.CompareOrdinal(x.Definition.name + x.LevelIndex, y.Definition.name + y.LevelIndex));
float gate = 0f;
foreach (var t in towers)
{
    if (t.Definition.BlocksGroundEnemies) { gate = gate <= 0f ? t.Health.Max : gate; continue; }
    if (t.Definition.IsBaseDefence || !seen.Add(t.Definition.name + t.LevelIndex)) continue;
    var m = (Game.Core.PlayerModifiers)field.GetValue(t);
    var level = t.Definition.GetLevel(t.LevelIndex);
    text.Append(" | ").Append(t.Definition.name).Append(" L").Append(t.LevelIndex + 1)
        .Append(" damage ").Append(level.Damage.ToString("0.##", ic)).Append("->").Append((level.Damage * m.TowerDamageMultiplier).ToString("0.##", ic))
        .Append(" range ").Append(level.Range.ToString("0.##", ic)).Append("->").Append(t.Range.ToString("0.##", ic))
        .Append(" interval ").Append(level.FireInterval.ToString("0.###", ic)).Append("->").Append((level.FireInterval / m.TowerFireRateMultiplier).ToString("0.###", ic))
        .Append(" dps ").Append((level.Damage / level.FireInterval).ToString("0.#", ic)).Append("->").Append((level.Damage * m.TowerDamageMultiplier * m.TowerFireRateMultiplier / level.FireInterval).ToString("0.#", ic));
}
text.Append(" | first gate health ").Append(gate.ToString("0", ic));
return text.ToString();

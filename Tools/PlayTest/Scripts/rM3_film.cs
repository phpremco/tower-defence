using System.Collections.Generic;
using System.Text;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using static System.FormattableString;

/// <summary>
/// S5 round M3: the Acid Sprayer's paper numbers. Per moment, every tower's rate on the Regrowing reference fight
/// (three Lichenhides) and on the two crowd duels, per 100 coins a second, with the sprayer's ratio beside it. Run:
/// bash Tools/PlayTest/stage.sh run rM3_film.cs RM3Film.Run
/// </summary>
public static class RM3Film
{
    public static string Run()
    {
        CombatRules rules = RoleMatrix.Rules();
        var text = new StringBuilder();
        foreach (RoleChecks.Moment moment in RoleChecks.Moments)
        {
            List<RoleMatrix.Source> towers = RoleMatrix.Towers(rules, moment.Level);
            RoleMatrix.Source sprayer = towers.Find(t => t.Id == "AcidSprayer");
            text.Append("== ").Append(moment.Name).Append('\n');
            foreach (RoleScenario scenario in rules.Scenarios)
            {
                if (scenario.Trait != EnemyTraits.Regrowing)
                {
                    continue;
                }

                Row(text, "3 Lichenhides", towers, sprayer, scenario, rules, moment, true);
            }

            foreach (RoleDuel duel in rules.Duels)
            {
                if (duel.Loser == "AcidSprayer")
                {
                    Row(text, duel.Count + " x " + duel.Enemy, towers, sprayer, duel.Scenario, rules, moment, false);
                }
            }
        }

        return text.ToString();
    }

    private static void Row(StringBuilder text, string name, List<RoleMatrix.Source> towers, RoleMatrix.Source sprayer, RoleScenario scenario, CombatRules rules, RoleChecks.Moment moment, bool sprayerOver)
    {
        EnemyDefinition enemy = RoleMatrix.Enemy(scenario.Enemy);
        float own = RoleChecks.Rate(sprayer, scenario, enemy, rules, moment);
        text.Append(Invariant($"{name}: sprayer {own:0.0000}"));
        foreach (RoleMatrix.Source tower in towers)
        {
            if (tower == sprayer || tower.Kind != RoleMatrix.SourceKind.Tower)
            {
                continue;
            }

            float rate = RoleChecks.Rate(tower, scenario, enemy, rules, moment);
            float ratio = sprayerOver ? (rate > 0f ? own / rate : 0f) : (rate > 0f ? own / rate : 0f);
            text.Append(Invariant($" | {tower.Id} {rate:0.0000} (sprayer x{ratio:0.000})"));
        }

        text.Append('\n');
    }
}

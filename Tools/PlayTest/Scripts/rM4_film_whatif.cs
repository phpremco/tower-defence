using System.Collections.Generic;
using System.Text;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using static System.FormattableString;

/// <summary>
/// S5 round M4: what-ifs on the level-3 sprayer at the two later moments: the Regrowing row over the Gun Turret and
/// the two own-gun duels, for a film share and ceiling other than the asset's. The permanent damage upgrade
/// multiplies the share (RoleMatrix), so "share / boost" reads as "no multiplier".
/// bash Tools/PlayTest/stage.sh run rM4_film_whatif.cs RM4FilmWhatIf.Run
/// </summary>
public static class RM4FilmWhatIf
{
    public static string Run()
    {
        CombatRules rules = RoleMatrix.Rules();
        var text = new StringBuilder();
        RoleMatrix.Boost boost = RoleChecks.TopUpgrades("AcidSprayer");
        text.Append(Invariant($"sprayer top upgrades: damage x{boost.Damage:0.00} rate x{boost.Rate:0.00}\n"));
        for (int m = 1; m < RoleChecks.Moments.Length; m++)
        {
            RoleChecks.Moment moment = RoleChecks.Moments[m];
            List<RoleMatrix.Source> towers = RoleMatrix.Towers(rules, moment.Level);
            RoleMatrix.Source sprayer = towers.Find(t => t.Id == "AcidSprayer");
            text.Append("== ").Append(moment.Name).Append('\n');
            foreach (float share in new[] { 0.12f, 0.10f, 0.08f, 0.07f, 0.06f })
            {
                foreach (float cap in new[] { 150f })
                {
                    sprayer.Film = new Condition(share, 10f, cap, sprayer.Profile);
                    text.Append(Invariant($"share {share:0.00} cap {cap:0}:"));
                    foreach (RoleScenario scenario in rules.Scenarios)
                    {
                        if (scenario.Trait == EnemyTraits.Regrowing)
                        {
                            text.Append(Invariant($" regrow/gun {Ratio(sprayer, towers, "PulseRifle", scenario, rules, moment):0.000}"));
                        }
                    }

                    foreach (RoleDuel duel in rules.Duels)
                    {
                        if (duel.Loser == "AcidSprayer")
                        {
                            text.Append(Invariant($" {duel.Enemy}/{duel.Winner} {Ratio(sprayer, towers, duel.Winner, duel.Scenario, rules, moment):0.000}"));
                        }
                    }

                    text.Append('\n');
                }
            }
        }

        return text.ToString();
    }

    private static float Ratio(RoleMatrix.Source sprayer, List<RoleMatrix.Source> towers, string other, RoleScenario scenario, CombatRules rules, RoleChecks.Moment moment)
    {
        EnemyDefinition enemy = RoleMatrix.Enemy(scenario.Enemy);
        float rate = RoleChecks.Rate(towers.Find(t => t.Id == other), scenario, enemy, rules, moment);
        return rate > 0f ? RoleChecks.Rate(sprayer, scenario, enemy, rules, moment) / rate : 0f;
    }
}

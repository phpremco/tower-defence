using System.Collections.Generic;
using System.Text;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using static System.FormattableString;

/// <summary>
/// S5 round M3: what the sprayer's steps would have to be for the Regrowing row to hold past level 1. Variants of
/// the level-3 sprayer (total coins, share, cap) against the best other tower, at "level 3" and at the upgraded moment.
/// bash Tools/PlayTest/stage.sh run rM3_film_sweep.cs RM3FilmSweep.Run
/// </summary>
public static class RM3FilmSweep
{
    public static string Run()
    {
        CombatRules rules = RoleMatrix.Rules();
        var text = new StringBuilder();
        RoleScenario regrow = default;
        foreach (RoleScenario scenario in rules.Scenarios)
        {
            if (scenario.Trait == EnemyTraits.Regrowing)
            {
                regrow = scenario;
            }
        }

        EnemyDefinition lichen = RoleMatrix.Enemy(regrow.Enemy);
        for (int m = 1; m < RoleChecks.Moments.Length; m++)
        {
            RoleChecks.Moment moment = RoleChecks.Moments[m];
            List<RoleMatrix.Source> towers = RoleMatrix.Towers(rules, moment.Level);
            RoleMatrix.Source sprayer = towers.Find(t => t.Id == "AcidSprayer");
            float best = 0f;
            string bestName = "";
            foreach (RoleMatrix.Source tower in towers)
            {
                if (tower != sprayer && tower.Kind != RoleMatrix.SourceKind.Structure)
                {
                    float rate = RoleChecks.Rate(tower, regrow, lichen, rules, moment);
                    if (rate > best)
                    {
                        best = rate;
                        bestName = tower.Id;
                    }
                }
            }

            text.Append(Invariant($"== {moment.Name}: best other {bestName} {best:0.0000}\n"));
            foreach (int coins in new[] { 190, 200, 220, 240, 260, 280 })
            {
                foreach (float share in new[] { 0.08f, 0.10f, 0.12f, 0.14f })
                {
                    text.Append(Invariant($"coins {coins} share {share:0.00}:"));
                    foreach (float cap in new[] { 45f, 60f, 90f, 150f, 0f })
                    {
                        sprayer.Coins = coins;
                        sprayer.Film = new Condition(share, 10f, cap, sprayer.Profile);
                        float rate = RoleChecks.Rate(sprayer, regrow, lichen, rules, moment);
                        text.Append(Invariant($" cap{cap:0} x{rate / best:0.00}"));
                    }

                    text.Append('\n');
                }
            }
        }

        return text.ToString();
    }
}

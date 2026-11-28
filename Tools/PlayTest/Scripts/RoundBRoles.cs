using System.Text;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using UnityEditor;

/// <summary>
/// S5 round B, a report: what a hundred coins of every standard tower clear per second on the reference fight of the
/// bunched runners (the Tesla's) and on a group of Wisps (the Laser's, with the arc's share on energy bodies).
/// Run: bash Tools/PlayTest/stage.sh run RoundBRoles.cs RoundBRoles.Run
/// </summary>
public static class RoundBRoles
{
    public static string Run()
    {
        CombatRules rules = ProjectGenerator.CreateCombatRules();
        AssetDatabase.SaveAssets();
        var text = new StringBuilder();
        var wisps = new RoleScenario { Trait = EnemyTraits.None, Enemy = "Wisp", Count = 4, Spacing = 0.8f, Moving = true, Margin = 1f };
        rules.TryScenario(ProjectGenerator.BunchedRunners, out RoleScenario runners);
        foreach (RoleScenario scenario in new[] { runners, wisps })
        {
            EnemyDefinition enemy = RoleMatrix.Enemy(scenario.Enemy);
            foreach (RoleChecks.Moment moment in RoleChecks.Moments)
            {
                text.Append(scenario.Enemy).Append(" x").Append(scenario.Count).Append(" at ").Append(moment.Name).Append(": ");
                foreach (RoleMatrix.Source tower in RoleMatrix.Towers(rules, moment.Level))
                {
                    if (tower.Kind == RoleMatrix.SourceKind.Tower)
                    {
                        text.Append(tower.Name).Append(' ').Append(RoleChecks.Rate(tower, scenario, enemy, rules, moment).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)).Append("; ");
                    }
                }

                text.Append('\n');
            }
        }

        return text.ToString();
    }
}

using System.Collections.Generic;
using Game.Balance;
using Game.Core;
using Game.Levels;
using Game.Towers;

namespace Game.Editor
{
    /// <summary>
    /// What the plan search's tower type cap (<see cref="TowerTypeCap"/>) needs of a cell: the roles its creatures ask for
    /// (their traits by the combat rules, a boss's among them) and, per role, the owned guns the tower data files under it.
    /// </summary>
    public static class PlanRoles
    {
        private static readonly TowerRole[] Fighting = { TowerRole.LightFire, TowerRole.Splash, TowerRole.AntiArmour, TowerRole.AntiAir };

        /// <summary>Every trait a creature of the level's waves on this difficulty has.</summary>
        public static EnemyTraits Asked(LevelDefinition level, DifficultyProfile difficulty, CombatRules rules)
        {
            EnemyTraits asked = EnemyTraits.None;
            WaveDefinition[] waves = level.GetWaves(difficulty);
            for (int w = 0; waves != null && w < waves.Length; w++)
            {
                foreach (SpawnGroup group in waves[w].Groups)
                {
                    asked |= group.Enemy != null ? RoleMatrix.TraitsOf(rules, group.Enemy) : EnemyTraits.None;
                }
            }

            return asked;
        }

        /// <summary>Per role the level asks for, the owned guns made for it (roles nobody owns a gun for are left out).</summary>
        public static List<string[]> RoleGuns(LevelDefinition level, DifficultyProfile difficulty, IReadOnlyList<TowerStats> owned, CombatRules rules)
        {
            var roleGuns = new List<string[]>();
            EnemyTraits asked = Asked(level, difficulty, rules);
            foreach (TowerRole role in Fighting)
            {
                if ((CombatRules.Answers(role) & asked) == EnemyTraits.None)
                {
                    continue;
                }

                var guns = new List<string>();
                foreach (TowerDefinition tower in level.AvailableTowers)
                {
                    if (tower != null && Has(tower, role) && Owns(owned, tower.Id))
                    {
                        guns.Add(tower.Id);
                    }
                }

                if (guns.Count > 0)
                {
                    roleGuns.Add(guns.ToArray());
                }
            }

            return roleGuns;
        }

        private static bool Has(TowerDefinition tower, TowerRole role)
        {
            foreach (TowerRole own in tower.Roles)
            {
                if (own == role)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Owns(IReadOnlyList<TowerStats> owned, string id)
        {
            foreach (TowerStats tower in owned)
            {
                if (tower.IsGun && tower.Id == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

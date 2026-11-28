using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// The plan search's cap on tower types (S5 Pre-A): a searched plan builds at most
    /// <see cref="BalanceRules.PlanTowerTypeCap"/> kinds of gun. While the player owns no more than that, nothing is
    /// capped and nothing is drawn. Beyond it a plan gets one gun for every role the level's creatures ask for (a gun
    /// with two roles serves both), and the places left are filled from the other guns it owns. Pure: the roles and
    /// their guns come in as lists (the editor reads them from the tower data and the combat rules).
    /// </summary>
    public static class TowerTypeCap
    {
        /// <summary>True when the player owns more kinds of gun than a plan may build.</summary>
        public static bool Applies(int ownedGuns, int max) => max > 0 && ownedGuns > max;

        /// <summary>
        /// The kinds of gun one plan may build, or an empty list for "all of them" (the cap does not apply).
        /// </summary>
        /// <param name="ownedGuns">Ids of the guns the player owns on the level.</param>
        /// <param name="roleGuns">Per role the level asks for, the owned guns made for it.</param>
        public static string[] Pick(IReadOnlyList<string> ownedGuns, IReadOnlyList<string[]> roleGuns, int max, Random random)
        {
            if (!Applies(ownedGuns.Count, max))
            {
                return new string[0];
            }

            var chosen = new List<string>();
            foreach (string[] candidates in roleGuns)
            {
                if (chosen.Count >= max || candidates.Length == 0 || Array.Exists(candidates, chosen.Contains))
                {
                    continue;
                }

                chosen.Add(candidates[random.Next(candidates.Length)]);
            }

            var rest = new List<string>();
            foreach (string gun in ownedGuns)
            {
                if (!chosen.Contains(gun))
                {
                    rest.Add(gun);
                }
            }

            while (chosen.Count < max && rest.Count > 0)
            {
                int at = random.Next(rest.Count);
                chosen.Add(rest[at]);
                rest.RemoveAt(at);
            }

            return chosen.ToArray();
        }

        /// <summary>
        /// The same guns without one of them, or null when that leaves a role the level asks for without a gun (or
        /// nothing at all): the gun set of a plan that must do without its favourite (S5 round C).
        /// </summary>
        public static string[] Without(IReadOnlyList<string> guns, string gun, IReadOnlyList<string[]> roleGuns, int max)
        {
            var rest = new List<string>();
            foreach (string owned in guns)
            {
                if (owned != gun)
                {
                    rest.Add(owned);
                }
            }

            bool fits = rest.Count > 0 && rest.Count < guns.Count && Check(rest, roleGuns, Math.Max(max, rest.Count)) == null;
            return fits ? rest.ToArray() : null;
        }

        /// <summary>Why a plan's types break the cap, or null when they hold: at most <paramref name="max"/>, and a gun for every role asked.</summary>
        public static string Check(IReadOnlyList<string> types, IReadOnlyList<string[]> roleGuns, int max)
        {
            if (types.Count > max)
            {
                return $"{types.Count} tower types, more than {max}";
            }

            for (int r = 0; r < roleGuns.Count; r++)
            {
                string[] candidates = roleGuns[r];
                bool served = candidates.Length == 0;
                foreach (string type in types)
                {
                    served |= Array.IndexOf(candidates, type) >= 0;
                }

                if (!served)
                {
                    return $"no gun for role {r} ({string.Join(", ", candidates)})";
                }
            }

            return null;
        }
    }
}

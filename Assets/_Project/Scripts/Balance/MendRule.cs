using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// What a weaver's threads (C3, the Hoarweaver; the game's side is <c>Game.Combat.MendSpec</c>) add to a wave on paper:
    /// body the defence deals twice. Bounded by the game's own budgets: no creature gets more than its life share back, so
    /// the factor never passes one plus that share. One for every wave without a weaver.
    /// </summary>
    public static class MendRule
    {
        /// <summary>
        /// The factor on one creature's body (never its armour) in a group of a wave: its life share, for the part of the
        /// group that walks within a thread's reach of a weaver and as far as the weavers have threads for it, weighed by
        /// what a defence lets them give (<see cref="BalanceRules.MendTakenShare"/>).
        /// </summary>
        public static float BodyFactor(WaveSpec wave, GroupSpec group, DifficultyStats difficulty, BalanceRules rules)
        {
            EnemyStats enemy = group.Enemy;
            if (enemy == null)
            {
                return 1f;
            }

            float own = enemy.MendThreads > 0 ? enemy.MendSelfLifeShare : 0f;
            float given = 0f;
            if (!enemy.IsBoss)
            {
                foreach (GroupSpec other in wave.Groups)
                {
                    EnemyStats weaver = other.Enemy;
                    if (weaver == null || weaver.MendThreads <= 0 || other.Path != group.Path || weaver.Layer != enemy.Layer)
                    {
                        continue;
                    }

                    given = Math.Max(given, weaver.MendLifeShare * Covered(group, other, difficulty));
                }
            }

            return 1f + Math.Max(own, given) * rules.MendTakenShare;
        }

        /// <summary>True when the wave has a creature that mends.</summary>
        public static bool Mends(WaveSpec wave)
        {
            foreach (GroupSpec group in wave.Groups)
            {
                if (group.Enemy != null && group.Enemy.MendThreads > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // Share of a group that a group of weavers can hold: the part that sets off within a thread's reach of them, and no
        // more bodies than they have threads for, two sets of them over a fight (a thread is free again once its body falls).
        private const float SetsPerFight = 2f;

        private static float Covered(GroupSpec group, GroupSpec weavers, DifficultyStats difficulty)
        {
            (float from, float to) = Window(group, difficulty);
            (float first, float last) = Window(weavers, difficulty);
            float slack = weavers.Enemy.MendRadius / Math.Max(0.01f, weavers.Enemy.Speed);
            float shared = Math.Min(to, last + slack) - Math.Max(from, first - slack);
            if (shared < 0f)
            {
                return 0f;
            }

            float inReach = to > from ? Math.Min(1f, shared / (to - from)) : 1f;
            return Math.Min(inReach, SetsPerFight * Count(weavers, difficulty) * weavers.Enemy.MendThreads / Math.Max(1f, Count(group, difficulty)));
        }

        private static (float From, float To) Window(GroupSpec group, DifficultyStats difficulty)
        {
            float start = group.Delay + group.Stagger * difficulty.Interval;
            return (start, start + Math.Max(0f, Count(group, difficulty) - 1f) * group.Interval * difficulty.Interval);
        }

        private static float Count(GroupSpec group, DifficultyStats difficulty) =>
            group.Enemy.IsBoss ? group.Count : (float)Math.Ceiling(group.Count * difficulty.Count);
    }
}

using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// What someone who knows the level arms against (ruling 256): a boss counts in the waves before it, with a share of
    /// its bar that grows to the whole on its own wave, so its guns are bought and upgraded in time. Without it a plan
    /// judges its guns on the wave at hand and the next one, and meets a raid with a defence made for swarms.
    /// Only decisions read this; what a wave does to the defence is always judged on the wave itself.
    /// </summary>
    public static class BossForesight
    {
        /// <summary>The waves with each boss foreseen over the <paramref name="lead"/> waves before it; the same list for no lead.</summary>
        public static IReadOnlyList<WaveSpec> Of(IReadOnlyList<WaveSpec> waves, int lead)
        {
            if (lead <= 0)
            {
                return waves;
            }

            var foreseen = new List<WaveSpec>(waves);
            for (int b = 0; b < waves.Count; b++)
            {
                if (!HasBoss(waves[b]))
                {
                    continue;
                }

                for (int i = System.Math.Max(0, b - lead); i < b; i++)
                {
                    if (!HasBoss(waves[i]))
                    {
                        foreseen[i] = With(waves[i], waves[b], 1f - (b - i) / (lead + 1f));
                    }
                }
            }

            return foreseen;
        }

        /// <summary>Whether the wave really brings a boss: a foreseen one triggers no mine and no ability.</summary>
        public static bool HasBoss(WaveSpec wave) => wave.Groups.Exists(g => g.Enemy != null && g.Enemy.IsBoss);

        // The later of two bosses wins where their leads overlap: its wave is handled last.
        private static WaveSpec With(WaveSpec wave, WaveSpec boss, float share)
        {
            WaveSpec seen = wave.Copy();
            // A boss's toughness is its own wave's: what this wave's multiplier would change of it is taken out of its bar.
            float over = wave.HealthMultiplier > 0f ? boss.HealthMultiplier / wave.HealthMultiplier : 1f;
            seen.BossHealthScale = boss.BossHealthScale;
            seen.ContinentBossHealth = boss.ContinentBossHealth;
            foreach (GroupSpec group in boss.Groups)
            {
                if (group.Enemy == null || !group.Enemy.IsBoss)
                {
                    continue;
                }

                EnemyStats scout = group.Enemy.Copy();
                float part = scout.IsContinentBoss && boss.ContinentBossHealth > 0f ? share : share * over;
                scout.Health *= part;
                scout.Armor *= part;
                scout.Reward = 0;
                GroupSpec own = group;
                own.Enemy = scout;
                seen.Groups.Add(own);
            }

            return seen;
        }
    }
}

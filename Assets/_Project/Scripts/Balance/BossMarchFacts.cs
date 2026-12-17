using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// The finale march of a continent boss as the plan search needs it (ruling 261): below a share of its bar it stops
    /// hunting, walks faster, hits the gates harder and takes more from every hit. A plan on paper meets the boss as one
    /// body, so the march is folded into that body by the share of the bar it lasts.
    /// </summary>
    [Serializable]
    public sealed class BossMarchFacts
    {
        /// <summary>The share of its whole bar it marches below; 0 for a boss that does not march.</summary>
        public float Below;
        public float Pace = 1f;
        public float GateFactor = 1f;
        public float DamageTaken = 1f;

        /// <summary>
        /// Round F9 (the Frost Warden's freeze ring): the share of the fire of the guns near it that its ring takes over its
        /// whole fight (ring share x freeze seconds / ring seconds), folded in as that much more health; 0 for a boss without one.
        /// </summary>
        public float FireTax;

        /// <summary>The waves with the last one's continent boss marching; the same list for a boss that does not.</summary>
        public IReadOnlyList<WaveSpec> Fought(IReadOnlyList<WaveSpec> waves, float wholeBar)
        {
            int at = waves.Count - 1;
            if ((Below <= 0f && FireTax <= 0f) || wholeBar <= 0f || at < 0)
            {
                return waves;
            }

            var fought = new List<WaveSpec>(waves);
            WaveSpec finale = waves[at].Copy();
            for (int g = 0; g < finale.Groups.Count; g++)
            {
                GroupSpec group = finale.Groups[g];
                if (group.Enemy != null && group.Enemy.IsContinentBoss)
                {
                    group.Enemy = On(group.Enemy, wholeBar);
                    finale.Groups[g] = group;
                }
            }

            fought[at] = finale;
            return fought;
        }

        private EnemyStats On(EnemyStats boss, float wholeBar)
        {
            float marched = Math.Min(boss.Health, Math.Max(0f, Below) * wholeBar);
            float share = boss.EffectiveHealth > 0f ? marched / boss.EffectiveHealth : 0f;
            EnemyStats marching = boss.Copy();
            marching.Health = (boss.Health - marched + marched / Math.Max(1f, DamageTaken)) / (1f - Math.Min(MaxFireTax, Math.Max(0f, FireTax)));
            marching.Speed = boss.Speed * Mean(share, Pace);
            marching.FightSpeed = boss.FightSpeed * Mean(share, Pace);
            marching.BlockadeDamage = boss.BlockadeDamage * Mean(share, GateFactor);
            return marching;
        }

        // A tax this high would mean the guns never fire; the rules keep a ring to a quarter of the guns.
        private const float MaxFireTax = 0.5f;

        private static float Mean(float share, float factor) => 1f + share * (factor - 1f);
    }
}

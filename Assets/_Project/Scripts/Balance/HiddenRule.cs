using System;

namespace Game.Balance
{
    /// <summary>
    /// The price of a creature that hides (C2: a digger; later camouflage and swimmers): lost fire time. While it is
    /// hidden no gun aims at it, so that share of the defence's time on it is fire lost; only the blasts that land on
    /// it anyway come through, at the creature's blast share. The ledger counts the creature as that much more health
    /// (<see cref="HealthFactor"/>), the same way it prices a body that knits back.
    /// </summary>
    public static class HiddenRule
    {
        /// <summary>The factor is capped here: a creature hidden nearly all the time would price as endless health and break a solve.</summary>
        public const float MostLostShare = 0.8f;

        /// <summary>
        /// Share of the defence's fire on a creature that never lands: its hidden share of the walk, less what blasts
        /// still deliver (<paramref name="splashCredit"/> of the fire is a blast that lands on the spot, at <paramref name="blastShare"/>).
        /// </summary>
        public static float LostFireShare(float hiddenShare, float blastShare, float splashCredit)
        {
            float hidden = Clamp01(hiddenShare);
            float through = Clamp01(blastShare) * Clamp01(splashCredit);
            return Math.Min(MostLostShare, hidden * (1f - through));
        }

        /// <summary>What a hidden creature's health counts for in the ledger: one over the share of the fire that lands.</summary>
        public static float HealthFactor(float hiddenShare, float blastShare, float splashCredit) =>
            hiddenShare <= 0f ? 1f : 1f / (1f - LostFireShare(hiddenShare, blastShare, splashCredit));

        /// <summary>The same for a creature of the model, with the rules' splash credit.</summary>
        public static float HealthFactor(EnemyStats enemy, BalanceRules rules) =>
            HealthFactor(enemy.HiddenShare, enemy.HiddenBlastShare, rules.HiddenSplashCredit);

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}

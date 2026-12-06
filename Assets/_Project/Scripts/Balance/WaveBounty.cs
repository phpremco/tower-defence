using System;

namespace Game.Balance
{
    /// <summary>
    /// What a wave pays of its creatures' bounties (S5 M8g): a wave can carry more creatures without carrying more coins.
    /// One sum for the game, the ledger and the affordability table, before the difficulty's income.
    /// </summary>
    public static class WaveBounty
    {
        /// <summary>The share of a wave that pays its bounties in full; also what a wave without a share of its own reads as.</summary>
        public const float Full = 1f;

        private const double HalfCoin = 0.5;

        /// <summary>Whether a wave may have this share.</summary>
        public static bool IsValid(float share) => share >= 0f && share <= Full;

        /// <summary>
        /// The coins paid in all once bounties of this sum have fallen: whole coins, rounded to the nearest. Counted over
        /// the wave and not per creature, because half of a one-coin bounty is no coin at all.
        /// </summary>
        public static long Paid(long bounty, float share) =>
            share == Full ? bounty : (long)Math.Floor(bounty * (double)share + HalfCoin);
    }
}

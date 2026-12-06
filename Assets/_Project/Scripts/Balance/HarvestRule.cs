using System;

namespace Game.Balance
{
    /// <summary>
    /// What a level's ore brings in (S5 M7b, Remco 2026-11-29): rich ore first, then smaller loads for good. The one place
    /// this is worked out: the game (<c>Game.Drones.OreSeam</c>), so the bots that play it, and the plan model. The wave
    /// ledger still has its own ore term, because its money feeds the wave solve (<see cref="BalanceRules.MineYield"/>).
    /// <para>
    /// Book coins are what loads are worth before the output upgrade and before the difficulty's income share. They count
    /// for the whole level, whichever drone dug them, from the moment a load is dug. A load dug while less than
    /// <see cref="BalanceRules.RichOre"/> book coins have come out is a full load, so a load that crosses that line is still
    /// full. Every load after it is <see cref="BalanceRules.DeepLoad"/>. The ore never ends.
    /// </para>
    /// </summary>
    public static class HarvestRule
    {
        /// <summary>How near the base or a node (flat distance) a drone has arrived.</summary>
        public const float WorkDistance = 0.5f;

        // Keeps a sum that is whole on paper from being floored a coin short.
        private const float WholeEpsilon = 1e-3f;

        /// <summary>The book coins of a level's first so many loads.</summary>
        public static int BookCoins(int loads, int fullLoad, BalanceRules rules)
        {
            if (loads <= 0 || fullLoad <= 0)
            {
                return 0;
            }

            int rich = Math.Min(loads, (rules.RichOre + fullLoad - 1) / fullLoad);
            return rich * fullLoad + (loads - rich) * Math.Min(fullLoad, rules.DeepLoad);
        }

        /// <summary>The whole coins in a sum that carries its remainder on, so no share of a coin is ever lost.</summary>
        public static int Whole(float coins) => (int)Math.Floor(coins + WholeEpsilon);

        /// <summary>Seconds from one load handed in to the next: there, the digging and back, from arrival to arrival.</summary>
        public static float TripSeconds(float distance, float speed, float digSeconds) =>
            speed <= 0f ? 0f : 2f * Math.Max(0f, distance - 2f * WorkDistance) / speed + digSeconds;

        /// <summary>The coins one harvester without upgrades has handed in so many seconds after its launch; nothing without ore (no trip).</summary>
        public static int Coins(float seconds, float tripSeconds, float income, BalanceRules rules) =>
            seconds <= 0f || tripSeconds <= 0f ? 0 : Whole(BookCoins((int)(seconds / tripSeconds), rules.HarvestLoad, rules) * income);
    }
}

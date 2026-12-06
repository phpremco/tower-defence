using Game.Balance;

namespace Game.Drones
{
    /// <summary>
    /// A level's ore as its harvest drones dig it together (<see cref="HarvestRule"/>). One seam per level, so a second
    /// drone starts no new stretch of rich ore.
    /// </summary>
    public sealed class OreSeam
    {
        private readonly BalanceRules _rules;
        private int _loads;

        // What the output upgrade adds is seldom a whole coin. The rest goes with the next load, so every level of the
        // upgrade pays its full share, however small the load.
        private float _remainder;

        public OreSeam(BalanceRules rules)
        {
            _rules = rules;
        }

        /// <summary>Digs the level's next load and returns its coins, before the difficulty's income share.</summary>
        /// <param name="fullLoad">The drone's full load in book coins.</param>
        /// <param name="output">The drone's output upgrade, as a factor.</param>
        public int Dig(int fullLoad, float output)
        {
            int book = HarvestRule.BookCoins(_loads + 1, fullLoad, _rules) - HarvestRule.BookCoins(_loads, fullLoad, _rules);
            _loads++;
            float coins = book * output + _remainder;
            int whole = HarvestRule.Whole(coins);
            _remainder = coins - whole;
            return whole;
        }
    }
}

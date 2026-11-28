using System;
using Game.Economy;

namespace Game.Levels
{
    /// <summary>
    /// What a supply pod brings when it lands (S5, level 15): its coins into the wallet as they are (a gift, not
    /// income: the difficulty's income share does not touch it) and its drone energy into the store, up to the
    /// store's cap. Pure.
    /// </summary>
    public static class SupplyDrop
    {
        /// <summary>Pays the pod out; returns the coins added.</summary>
        public static int Apply(Wallet wallet, DroneEnergy energy, LevelEvent drop) => Apply(wallet, energy, drop, null);

        /// <summary>Pays the pod out as the difficulty sizes it (a pod may hold other coins per difficulty); returns the coins added.</summary>
        public static int Apply(Wallet wallet, DroneEnergy energy, LevelEvent drop, DifficultyProfile difficulty)
        {
            int coins = Math.Max(0, drop.CoinsFor(difficulty));
            if (coins > 0)
            {
                wallet?.Add(coins);
            }

            if (drop.Energy > 0)
            {
                energy?.Add(drop.Energy);
            }

            return coins;
        }
    }
}

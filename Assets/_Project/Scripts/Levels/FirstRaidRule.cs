using System.Collections.Generic;
using Game.Core;
using Game.Towers;

namespace Game.Levels
{
    /// <summary>
    /// The first air raid of a level and the sky gun it asks for. A level's first raid may come late, after a whole
    /// level of ground waves and a purse spent on ground guns: the coins for the air defence are part of the level's
    /// start money (round 88d, <see cref="StartMoneyRule"/>), which reads the raid and the sky gun's price here, and
    /// the next-wave preview shows the flyers a wave ahead. Round 88c also announced the raid two waves ahead with a
    /// note on the screen; Remco had it taken out in round 88m. Pure arithmetic on the level's data.
    /// </summary>
    public static class FirstRaidRule
    {
        public const int None = -1;

        /// <summary>The index of the first wave that is an air raid; <see cref="None"/> for a level without one.</summary>
        public static int FirstRaid(IReadOnlyList<WaveDefinition> waves)
        {
            for (int i = 0; i < waves.Count; i++)
            {
                if (waves[i] != null && waves[i].AirRaid)
                {
                    return i;
                }
            }

            return None;
        }

        /// <summary>
        /// The price of the sky gun the level sells: the cheapest gun made for the sky (one that aims up only, as the
        /// balance model's sky gun, BalanceRules.SkyGunForFlyers), or, on a level that sells none, the cheapest gun that
        /// can aim up at all; zero when none can. An all-round gun that also reaches flyers at a fifth of its fire is not
        /// what a raid asks for when a real sky gun is on sale.
        /// </summary>
        public static int SkyGunPrice(IReadOnlyList<TowerDefinition> towers)
        {
            int skyOnly = 0;
            int any = 0;
            for (int i = 0; i < towers.Count; i++)
            {
                TowerDefinition tower = towers[i];
                if (tower == null || tower.IsSupport || tower.BlocksGroundEnemies || (tower.Targets & TargetLayers.Air) == 0)
                {
                    continue;
                }

                int cost = tower.BuildCost;
                if (any == 0 || cost < any)
                {
                    any = cost;
                }

                if ((tower.Targets & TargetLayers.Ground) == 0 && (skyOnly == 0 || cost < skyOnly))
                {
                    skyOnly = cost;
                }
            }

            return skyOnly > 0 ? skyOnly : any;
        }
    }
}

using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// The raid of a level's continent boss as the plan search needs it (ruling 256): the boss breaks out once before its
    /// fight, stays until it has lost a share of its bar, and starts the fight without the health it lost. The wave data
    /// does not say so (the raid is the level's own, Game.Levels.BossRaidSpot), so without this a plan is blind to the
    /// hardest moment of a finale level.
    /// </summary>
    [Serializable]
    public sealed class BossRaidFacts
    {
        /// <summary>The wave (from 1) that brings the raid; 0 for a level without one.</summary>
        public int Wave;

        /// <summary>The ground path it walks.</summary>
        public int Path;

        /// <summary>The share of its bar that, once lost, makes it leave (the difficulty's own).</summary>
        public float Share;

        /// <summary>Seconds from the start of the wave until it walks: the alarm.</summary>
        public float Delay;

        public bool Exists => Wave > 0 && Share > 0f;

        /// <summary>
        /// The level's waves as they are fought: on the raid's wave one more boss whose whole bar is the share that drives
        /// it off, armour first, and in the last wave the boss with what is left of its own. It pays nothing in the raid.
        /// The waves themselves are not touched; a level without a raid or a continent boss gets its own list back.
        /// </summary>
        public IReadOnlyList<WaveSpec> Fought(IReadOnlyList<WaveSpec> waves)
        {
            if (!Exists || Wave >= waves.Count)
            {
                return waves;
            }

            WaveSpec finale = waves[waves.Count - 1];
            EnemyStats boss = finale.Groups.Find(g => g.Enemy != null && g.Enemy.IsContinentBoss).Enemy;
            if (boss == null)
            {
                return waves;
            }

            float lost = Math.Min(1f, Share) * boss.EffectiveHealth;
            float plate = Math.Min(boss.Armor, lost);
            EnemyStats raider = boss.Copy();
            raider.Armor = plate;
            raider.Health = lost - plate;
            raider.Reward = 0;
            EnemyStats worn = boss.Copy();
            worn.Armor = boss.Armor - plate;
            worn.Health = boss.Health - (lost - plate);

            var fought = new List<WaveSpec>(waves);
            WaveSpec raid = waves[Wave - 1].Copy();
            raid.ContinentBossHealth = finale.ContinentBossHealth > 0f ? finale.ContinentBossHealth : finale.HealthMultiplier;
            raid.Groups.Add(new GroupSpec { Enemy = raider, Count = 1, Path = Path, Delay = Delay });
            fought[Wave - 1] = raid;

            WaveSpec last = finale.Copy();
            for (int g = 0; g < last.Groups.Count; g++)
            {
                if (last.Groups[g].Enemy == boss)
                {
                    GroupSpec own = last.Groups[g];
                    own.Enemy = worn;
                    last.Groups[g] = own;
                }
            }

            fought[waves.Count - 1] = last;
            return fought;
        }
    }
}

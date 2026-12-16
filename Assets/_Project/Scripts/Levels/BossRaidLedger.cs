using Game.Balance;
using Game.Enemies;

namespace Game.Levels
{
    /// <summary>Reads a level's boss raid and its boss's last march for the balance model (ruling 256): the wave data alone does not say so.</summary>
    public static class BossRaidLedger
    {
        /// <summary>The raid as it is fought on a difficulty; one that does not exist for a level without it.</summary>
        public static BossRaidFacts Of(LevelDefinition level, DifficultyProfile difficulty)
        {
            EnemyDefinition boss = level.BossRaid.Exists ? BossRaidSpot.FinaleBoss(level.GetWaves(difficulty)) : null;
            return boss == null
                ? new BossRaidFacts()
                : new BossRaidFacts
                {
                    Wave = level.BossRaid.Wave,
                    Path = level.BossRaid.PathIndex,
                    Share = boss.Boss.Raid.BarShareOn(difficulty.name),
                    Delay = boss.Boss.Raid.AlarmSeconds,
                };
        }

        /// <summary>How the continent boss of the last wave marches below part of its bar; one that does not for every other boss.</summary>
        public static BossMarchFacts MarchOf(LevelDefinition level, DifficultyProfile difficulty)
        {
            EnemyDefinition boss = BossRaidSpot.FinaleBoss(level.GetWaves(difficulty));
            if (boss == null || boss.Boss.Signature != BossSignature.HuntTheCold)
            {
                return new BossMarchFacts();
            }

            HuntPower hunt = boss.Boss.Hunt;
            return new BossMarchFacts { Below = hunt.MarchBelow, Pace = hunt.MarchPace, GateFactor = hunt.MarchGateFactor, DamageTaken = hunt.MarchDamageTaken };
        }
    }
}

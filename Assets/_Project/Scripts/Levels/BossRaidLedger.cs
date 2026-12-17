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
            if (boss != null && boss.Boss.Signature == BossSignature.GateBreaker)
            {
                return WardenMarch(boss.Boss.GateBreaker);
            }

            if (boss == null || boss.Boss.Signature != BossSignature.HuntTheCold)
            {
                return new BossMarchFacts();
            }

            HuntPower hunt = boss.Boss.Hunt;
            return new BossMarchFacts { Below = hunt.MarchBelow, Pace = hunt.MarchPace, GateFactor = hunt.MarchGateFactor, DamageTaken = hunt.MarchDamageTaken };
        }

        // Round F9: the Frost Warden's finale as one body. Its march walks at its low pace times the march pace (the pace by
        // health is at least x1.27 there, so this errs towards the boss); its ring taxes the nearest guns' fire. All zero
        // without its finale numbers.
        private static BossMarchFacts WardenMarch(GateBreakerPower power)
        {
            float tax = power.HasRing ? power.RingShare * power.RingFreezeSeconds / power.RingSeconds : 0f;
            float pace = (power.PaceLow > 0f ? power.PaceLow : 1f) * (power.MarchPace > 0f ? power.MarchPace : 1f);
            return new BossMarchFacts { Below = power.MarchBelow, Pace = power.MarchBelow > 0f ? pace : 1f, FireTax = tax };
        }
    }
}

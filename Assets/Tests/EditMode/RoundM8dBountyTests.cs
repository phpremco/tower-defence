using Game.Balance;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>S5 round M8d: the boss of a level's last wave pays no bounty, on paper as in the game.</summary>
    public sealed class RoundM8dBountyTests
    {
        private const int Waves = 60;

        [Test]
        public void OnlyTheBossOfTheLastWave_PaysNothing()
        {
            BalanceRules rules = BalanceRules.Default;
            Assert.AreEqual(0, BossBounty.Of(6965, true, Waves, Waves, rules));
            Assert.AreEqual(6965, BossBounty.Of(6965, true, Waves - 1, Waves, rules), "the same boss a wave earlier");
            Assert.AreEqual(43, BossBounty.Of(43, false, Waves, Waves, rules), "another creature of the last wave");
            Assert.AreEqual(6965, BossBounty.Of(6965, true, 0, 0, rules), "sent outside a wave");
        }

        [Test]
        public void TheShareIsTheRulesOwn()
        {
            var rules = new BalanceRules { FinalBossBountyShare = 0.5f };
            Assert.AreEqual(50, BossBounty.Of(100, true, Waves, Waves, rules));
        }

        [Test]
        public void ALoadDropsTheBossBounty_OnlyInTheLastWave()
        {
            var wave = new WaveSpec();
            wave.Groups.Add(new GroupSpec { Enemy = Creature("Boss", 500, true), Count = 1 });
            wave.Groups.Add(new GroupSpec { Enemy = Creature("Walker", 3, false), Count = 10 });
            var level = new LevelInput();
            level.Shape.Lanes.Add(new LevelShape.Lane { PathIndex = 0, Length = 50f, TrunkShare = 1f });
            BalanceRules rules = BalanceRules.Default;

            WaveLoad Load() => WaveLoad.Of(level, wave, new DifficultyStats(), rules);

            int whole = Load().KillMoney;
            int boss = Load().BossKillMoney;
            Assert.Greater(boss, 0);
            Assert.AreEqual(whole, Load().SentBy(Waves - 1, Waves, rules).KillMoney);
            Assert.AreEqual(whole - boss, Load().SentBy(Waves, Waves, rules).KillMoney);
            Assert.AreEqual(whole - boss, Load().SentBy(Waves, Waves, rules).SentBy(Waves, Waves, rules).KillMoney, "taken off once");
        }

        // The table is read for the waves before a counter is due, so the last wave never counts in it; this pins the rule anyway.
        [Test]
        public void TheAffordabilityTable_CountsTheLastWaveAsTheGamePaysIt()
        {
            var boss = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/BroodMother.asset");
            var walker = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Skitter.asset");
            var difficulty = UnityEngine.ScriptableObject.CreateInstance<DifficultyProfile>();
            try
            {
                WaveDefinition Wave() => new WaveDefinition(new System.Collections.Generic.List<SpawnGroup>
                {
                    new SpawnGroup { Enemy = boss, Count = 1, Interval = 1f },
                    new SpawnGroup { Enemy = walker, Count = 1, Interval = 1f },
                });
                WaveDefinition[] waves = { Wave(), Wave() };
                Assert.AreEqual(boss.Reward + walker.Reward, CounterAffordability.KillCoins(waves, difficulty, 1));
                Assert.AreEqual(boss.Reward + 2 * walker.Reward, CounterAffordability.KillCoins(waves, difficulty, 2));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(difficulty);
            }
        }

        private static EnemyStats Creature(string id, int reward, bool boss) => new EnemyStats
        {
            Id = id, Health = 100f, Speed = 1f, Reward = reward, IsBoss = boss, Layer = Layer.Ground, AttackInterval = 1f,
        };
    }
}

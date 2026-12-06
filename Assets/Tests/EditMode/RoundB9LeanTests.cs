using System.Collections.Generic;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// Round B9 (ruling 193): a wave that carries a boss tells no "main push". The road such a wave leans on is read
    /// through <see cref="FrontSplit.LeanOf"/> by the field marker, the preview's heavy row and the swing call alike.
    /// </summary>
    public sealed class RoundB9LeanTests
    {
        private const string DataRoot = "Assets/_Project/Data";

        private static EnemyDefinition Enemy(string id) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/{id}.asset");

        private static LevelDefinition Drillhead => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_C1_20.asset");

        private static SpawnGroup Group(EnemyDefinition enemy, int path, int count) =>
            new SpawnGroup { Enemy = enemy, Count = count, PathIndex = path, Source = SpawnSource.Gate, Interval = 1f };

        private static List<int> Roads()
        {
            var roads = new List<int>();
            FrontSplit.Roads(Drillhead, roads);
            Assert.AreEqual(2, roads.Count, "Drillhead Prime has two roads");
            return roads;
        }

        [Test]
        public void AWaveWithoutABoss_LeansAsItSays()
        {
            List<int> roads = Roads();
            EnemyDefinition skitter = Enemy("Skitter");
            var leaning = new WaveDefinition(new[] { Group(skitter, roads[0], 3), Group(skitter, roads[1], 8) }, leanPath: roads[1]);
            var even = new WaveDefinition(new[] { Group(skitter, roads[0], 3) });
            Assert.AreEqual(roads[1], FrontSplit.LeanOf(leaning));
            Assert.AreEqual(WaveDefinition.NoLean, FrontSplit.LeanOf(even));
            Assert.AreEqual(WaveDefinition.NoLean, FrontSplit.LeanOf(null));
        }

        [Test]
        public void AWaveWithABoss_TellsNoMainPush_WhateverItsDataSays()
        {
            List<int> roads = Roads();
            EnemyDefinition skitter = Enemy("Skitter");
            EnemyDefinition gravemaw = Enemy("Gravemaw");
            Assert.IsTrue(gravemaw.IsBoss);
            var boss = new WaveDefinition(new[] { Group(skitter, roads[0], 3), Group(skitter, roads[1], 8), Group(gravemaw, roads[0], 1) }, leanPath: roads[1]);
            Assert.AreEqual(roads[1], boss.LeanPath, "the wave's own data still leans");
            Assert.AreEqual(WaveDefinition.NoLean, FrontSplit.LeanOf(boss));
        }

        [Test]
        public void ThePreviewOfABossWave_HasNoHeavyRow_AndABossWaveIsNoSwing()
        {
            List<int> roads = Roads();
            EnemyDefinition skitter = Enemy("Skitter");
            EnemyDefinition gravemaw = Enemy("Gravemaw");
            DifficultyProfile medium = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/Medium.asset");
            Assert.IsNotNull(medium);
            var north = new WaveDefinition(new[] { Group(skitter, roads[0], 8), Group(skitter, roads[1], 3) }, leanPath: roads[0]);
            var boss = new WaveDefinition(new[] { Group(skitter, roads[1], 8), Group(gravemaw, roads[0], 1) }, leanPath: roads[1]);
            var south = new WaveDefinition(new[] { Group(skitter, roads[0], 2), Group(skitter, roads[1], 8) }, leanPath: roads[1]);

            var shares = new List<RoadShare>();
            FrontSplit.Collect(north, roads, medium, shares);
            Assert.IsTrue(shares[0].Heavy && !shares[1].Heavy, "a wave without a boss keeps its heavy row");
            FrontSplit.Collect(boss, roads, medium, shares);
            Assert.AreEqual(2, shares.Count);
            Assert.IsFalse(shares.Exists(share => share.Heavy), "no heavy row beside a boss");
            Assert.AreEqual(1, shares[0].Count, "the boss still counts on its road");

            var waves = new[] { north, boss, south };
            Assert.IsFalse(FrontSplit.IsSwing(waves, 1), "no swing is called into a boss wave");
            Assert.IsTrue(FrontSplit.IsSwing(waves, 2), "the wave after it swings against the last wave that told a push");
            Assert.IsFalse(FrontSplit.IsSwing(new[] { boss, south }, 1), "a boss wave is nothing to swing from");
        }

        [Test]
        public void NoStoredWaveOfDrillheadPrime_ThatCarriesItsBoss_TellsAPush()
        {
            LevelWaves stored = AssetDatabase.LoadAssetAtPath<LevelWaves>($"{DataRoot}/Waves/Waves_C1_20.asset");
            int bossWaves = 0;
            foreach (DifficultyWaves set in stored.Sets)
            {
                foreach (WaveDefinition wave in set.Waves)
                {
                    bool boss = false;
                    foreach (SpawnGroup group in wave.Groups)
                    {
                        boss |= group.Enemy != null && group.Enemy.IsBoss;
                    }

                    if (boss)
                    {
                        bossWaves++;
                        Assert.AreEqual(WaveDefinition.NoLean, FrontSplit.LeanOf(wave), set.Difficulty.name);
                    }
                }
            }

            Assert.GreaterOrEqual(bossWaves, 4, "the finale of every difficulty");
        }
    }
}

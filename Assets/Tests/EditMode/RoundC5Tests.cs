using System.Collections.Generic;
using Game.Balance;
using Game.Core;
using Game.Economy;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round C5: the roster of a first-time player (no cell owns the weapon its own level hands out, on paper, in the
    /// counter table and in the game), and the HUD's boss line (BOSS only on a wave that brings one; an earlier boss
    /// still alive is named).
    /// </summary>
    public sealed class RoundC5Tests
    {
        private const string CatalogPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";
        private const string UnlocksPath = "Assets/_Project/Data/Unlocks/UnlockTable.asset";

        [Test]
        public void NoCell_OwnsTheWeaponItsOwnLevelRewards_OrALaterOne()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath);
            IReadOnlyList<string> starting = AssetDatabase.LoadAssetAtPath<UnlockTable>(UnlocksPath).StartingTowerIds;
            int rewards = 0;
            for (int node = 0; node < catalog.Nodes.Count; node++)
            {
                LevelDefinition level = catalog.Nodes[node].Level;
                if (level == null || level.Reward.NewTower == null || Contains(starting, level.Reward.NewTower.Id))
                {
                    continue;
                }

                rewards++;
                string reward = level.Reward.NewTower.Id;
                for (int d = 0; d < catalog.Difficulties.Count; d++)
                {
                    for (int at = 0; at <= node; at++)
                    {
                        CollectionAssert.DoesNotContain(CounterAffordability.OwnedTowers(catalog, starting, at, d), reward, $"{reward} (the reward of node {node}) at node {at}, difficulty {d}");
                    }

                    if (node + 1 < catalog.Nodes.Count)
                    {
                        CollectionAssert.Contains(CounterAffordability.OwnedTowers(catalog, starting, node + 1, d), reward, $"{reward} one level on, difficulty {d}");
                    }
                }
            }

            Assert.Greater(rewards, 0, "the campaign hands out weapons");
        }

        [Test]
        public void ThePaperPlayer_BringsNoOwnReward_OnAnyDifficulty()
        {
            var campaign = new List<CampaignLevel>
            {
                new CampaignLevel { Key = "One", RewardTowerId = "Laser", RewardHeroPerkId = "Perk", Research = 10 },
                new CampaignLevel { Key = "Two", RewardTowerId = "Tesla", Research = 10 },
            };
            for (int d = 0; d < 4; d++)
            {
                PlayerState second = Progression.StateAt(campaign, 1, d, new[] { "Rifle" }, new List<UpgradeStats>(), BalanceRules.Default);
                CollectionAssert.AreEquivalent(new[] { "Rifle", "Laser" }, second.OwnedTowers, "difficulty " + d);
            }
        }

        [Test]
        public void OnlyAWaveWithABoss_IsABossWave_AndAnEarlierBossStillAlive_IsNamed()
        {
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            var boss = ScriptableObject.CreateInstance<EnemyDefinition>();
            var context = new LevelContext(level, null, null, null, null, null, null, null, null, null, 3, true);

            // The boss's own wave.
            context.BossWave = true;
            context.ComingBoss = boss;
            context.BossesAlive = 1;
            Assert.IsNull(context.LingeringBoss, "its own wave reads BOSS, not a name");

            // The next wave brings none while the boss still walks.
            context.BossWave = false;
            Assert.AreSame(boss, context.LingeringBoss, "the boss outlived its wave: it is named");

            context.BossesAlive = 0;
            Assert.IsNull(context.LingeringBoss, "dead: the line is the plain wave count again");

            Object.DestroyImmediate(boss);
            Object.DestroyImmediate(level);
        }

        [Test]
        public void TheHudLine_ForALivingBoss_TakesTheWaveTheColourAndTheName()
        {
            string line = Loc.Format("hud.wave_boss_alive", 21, 26, "FF7366", "Core Wisp");
            StringAssert.Contains("21/26", line);
            StringAssert.Contains("Core Wisp", line);
            StringAssert.Contains("#FF7366", line);
            StringAssert.DoesNotContain("BOSS", line);
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

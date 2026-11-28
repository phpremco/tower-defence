using System.Collections.Generic;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M1: a level opened ahead of the save (the developer switch "open all levels") is played with the reward
    /// weapons of the levels before it and never with its own (<see cref="CampaignRules.EarlierRewardTowers"/>).
    /// </summary>
    public sealed class RoundM1Tests
    {
        private const string CatalogPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";

        [Test]
        public void ALevelOpenedAhead_BringsTheRewardWeaponsOfEveryLevelBeforeIt_AndNotItsOwn()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath);
            var before = new List<string>();
            int rewards = 0;
            for (int node = 0; node < catalog.Nodes.Count; node++)
            {
                LevelDefinition level = catalog.Nodes[node].Level;
                if (level == null)
                {
                    continue;
                }

                var owned = new HashSet<string>();
                CampaignRules.EarlierRewardTowers(catalog, level, owned);
                CollectionAssert.AreEquivalent(new HashSet<string>(before), owned, $"{level.name}: the rewards of the levels before it");
                TowerDefinition reward = level.Reward.NewTower;
                if (reward != null)
                {
                    if (!before.Contains(reward.Id))
                    {
                        CollectionAssert.DoesNotContain(owned, reward.Id, $"{level.name}: its own reward is not brought");
                    }

                    before.Add(reward.Id);
                    rewards++;
                }
            }

            Assert.Greater(rewards, 0, "the campaign hands out weapons");
        }

        [Test]
        public void ALevelOutsideTheCampaign_BringsNoRewardWeapons()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath);
            var stray = ScriptableObject.CreateInstance<LevelDefinition>();
            var owned = new HashSet<string>();
            CampaignRules.EarlierRewardTowers(catalog, stray, owned);
            CampaignRules.EarlierRewardTowers(null, stray, owned);
            Assert.IsEmpty(owned);
            Assert.AreEqual(-1, CampaignRules.NodeOf(catalog, stray));
            Object.DestroyImmediate(stray);
        }
    }
}

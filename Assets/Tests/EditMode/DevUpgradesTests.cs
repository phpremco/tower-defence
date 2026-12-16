using System.Collections.Generic;
using Game.Balance;
using Game.Core;
using Game.Economy;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Developer mode plays every level with the player the bots play: same guns, same perks, same upgrades.</summary>
    public sealed class DevUpgradesTests
    {
        [Test]
        public void TheKit_IsTheBotsPlayer_OnEveryLevelAndDifficulty()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(false);
            Assert.IsNotNull(loaded.Catalog, "Run Tools/Generate/Scenes and Starter Data first.");
            int index = 0;
            for (int node = 0; node < loaded.Catalog.Nodes.Count; node++)
            {
                LevelDefinition level = loaded.Catalog.Nodes[node].Level;
                if (level == null)
                {
                    continue;
                }

                for (int d = 0; d < loaded.Catalog.Difficulties.Count; d++)
                {
                    string cell = level.name + " " + d;
                    PlayerState bot = loaded.Model.PlayerAt(index, d);
                    ProgressService kit = ExpectedPlayerKit.Create(loaded.Catalog, loaded.Upgrades, loaded.Unlocks.StartingTowerIds, level, loaded.Catalog.Difficulties[d]);
                    Assert.IsNotNull(kit, cell);
                    var bought = new Dictionary<string, int>();
                    foreach (UpgradeLevel upgrade in kit.Data.Upgrades)
                    {
                        bought.Add(upgrade.Id, upgrade.Level);
                    }

                    CollectionAssert.AreEquivalent(bot.UpgradeLevels, bought, cell + " upgrades");
                    CollectionAssert.AreEquivalent(bot.OwnedTowers, kit.Data.UnlockedTowerIds, cell + " guns");
                    CollectionAssert.AreEquivalent(bot.HeroPerks, kit.Data.UnlockedHeroPerkIds, cell + " perks");
                    Assert.AreEqual(bot.ResearchEarned - bot.ResearchSpent, kit.Data.ResearchPoints, cell + " research left");
                }

                index++;
            }

            Assert.Greater(index, 0);
        }

        [Test]
        public void TheSwitch_IsOffOnANewMachine() => Assert.IsFalse(new SettingsData().DevUpgrades);

        [Test]
        public void ALevelOutsideTheCampaign_HasNoKit()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(false);
            Assert.IsNull(ExpectedPlayerKit.Create(loaded.Catalog, loaded.Upgrades, loaded.Unlocks.StartingTowerIds, null, loaded.Catalog.Difficulties[0]));
        }
    }
}

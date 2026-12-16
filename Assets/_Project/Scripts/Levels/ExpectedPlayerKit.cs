using System.Collections.Generic;
using Game.Balance;
using Game.Core;
using Game.Economy;
using Game.Platform;

namespace Game.Levels
{
    /// <summary>
    /// Developer mode's player: what someone who beat every earlier level on this difficulty brings into a level, worked out
    /// by the same <see cref="Progression.StateAt"/> the balance model and the probe bots play with, so a hand-played test and
    /// a bot run judge the same level. The result is a progress held in memory for one level; the player's save is never read
    /// into it nor written from it.
    /// </summary>
    public static class ExpectedPlayerKit
    {
        /// <summary>Whether levels are played with the expected upgrades: the main menu switch, honoured in developer builds only.</summary>
        public static bool IsOn => IsAvailable && Services.TryGet(out SettingsService settings) && settings.Data.DevUpgrades;

        /// <summary>Whether the switch shows at all (the editor and development builds).</summary>
        public static bool IsAvailable => Services.TryGet(out PlaytestSettings playtest) && playtest.DeveloperModeOn;

        /// <summary>The expected player of the level as a progress, or null for a level or difficulty outside the campaign.</summary>
        public static ProgressService Create(CampaignCatalog catalog, UpgradeCatalog upgrades, IReadOnlyList<string> startingTowers, LevelDefinition level, DifficultyProfile difficulty)
        {
            int node = CampaignRules.NodeOf(catalog, level);
            int difficultyIndex = IndexOf(catalog, difficulty);
            if (node < 0 || difficultyIndex < 0)
            {
                return null;
            }

            PlayerState state = StateAt(catalog, upgrades, startingTowers, node, difficultyIndex);
            var progress = new ProgressService(new NoSave(), startingTowers);
            foreach (string id in state.OwnedTowers)
            {
                progress.UnlockTower(id);
            }

            foreach (string perk in state.HeroPerks)
            {
                progress.UnlockHeroPerk(perk);
            }

            foreach (KeyValuePair<string, int> upgrade in state.UpgradeLevels)
            {
                progress.Data.Upgrades.Add(new UpgradeLevel { Id = upgrade.Key, Level = upgrade.Value });
            }

            // The levels behind the player open the upgrade tiers and teach the weapon combinations.
            for (int i = 0; i < node; i++)
            {
                if (catalog.Nodes[i].Level != null)
                {
                    progress.MarkCompleted(catalog.Nodes[i].Level.Id, difficulty.name);
                }
            }

            progress.Data.ResearchPoints = state.ResearchEarned - state.ResearchSpent;
            return progress;
        }

        /// <summary>The model's player at a map node. Only what the walk reads, so a level load does not build the whole model.</summary>
        public static PlayerState StateAt(CampaignCatalog catalog, UpgradeCatalog upgrades, IReadOnlyList<string> startingTowers, int node, int difficulty)
        {
            var campaign = new List<CampaignLevel>();
            int index = 0;
            for (int i = 0; i < catalog.Nodes.Count; i++)
            {
                LevelDefinition level = catalog.Nodes[i].Level;
                if (level == null)
                {
                    continue;
                }

                if (i == node)
                {
                    index = campaign.Count;
                }

                campaign.Add(new CampaignLevel
                {
                    Key = level.name,
                    Continent = catalog.Nodes[i].Region,
                    RewardTowerId = level.Reward.NewTower != null ? level.Reward.NewTower.Id : string.Empty,
                    RewardHeroPerkId = level.Reward.HeroPerk != null ? level.Reward.HeroPerk.Id : string.Empty,
                    Research = level.Reward.ResearchPoints,
                });
            }

            var stats = new List<UpgradeStats>();
            foreach (UpgradeDefinition upgrade in upgrades.Upgrades)
            {
                stats.Add(BalanceLedger.Stats(upgrade));
            }

            return Progression.StateAt(campaign, index, difficulty, startingTowers, stats, BalanceRules.Default);
        }

        private static int IndexOf(CampaignCatalog catalog, DifficultyProfile difficulty)
        {
            for (int i = 0; i < catalog.Difficulties.Count; i++)
            {
                if (catalog.Difficulties[i] == difficulty)
                {
                    return i;
                }
            }

            return -1;
        }

        // Holds nothing: the kit lives for one level.
        private sealed class NoSave : ISaveService
        {
            public void Save<T>(string key, T data)
            {
            }

            public bool TryLoad<T>(string key, out T data)
            {
                data = default;
                return false;
            }
        }
    }
}

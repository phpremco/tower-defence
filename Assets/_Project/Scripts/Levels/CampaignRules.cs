using System.Collections.Generic;
using Game.Balance;
using Game.Economy;

namespace Game.Levels
{
    /// <summary>Which map nodes and regions can be played. Pure rules, driven by the catalog and the saved progress.</summary>
    public static class CampaignRules
    {
        public static bool IsOpen(CampaignCatalog catalog, int nodeIndex, ProgressService progress)
        {
            MapNode node = catalog.Nodes[nodeIndex];
            if (node.Level == null)
            {
                return false;
            }

            if (nodeIndex == 0)
            {
                return true;
            }

            MapNode previous = catalog.Nodes[nodeIndex - 1];
            return previous.Level != null && progress.IsLevelCompleted(previous.Level.Id);
        }

        /// <summary>
        /// The reward weapons a player who reached this level by playing owns: those of the levels before it in campaign
        /// order, never the level's own (<see cref="Progression.OwnsRewardOf"/>, the rule the paper player and the bots
        /// share). For a level opened ahead of the save (the developer switch "open all levels"), so it is played with
        /// the guns its balance assumes; in the level only, the save is not written. A level outside the campaign owns none.
        /// </summary>
        public static void EarlierRewardTowers(CampaignCatalog catalog, LevelDefinition level, ICollection<string> into)
        {
            int index = NodeOf(catalog, level);
            for (int i = 0; index >= 0 && i < catalog.Nodes.Count; i++)
            {
                LevelDefinition earlier = catalog.Nodes[i].Level;
                if (earlier != null && earlier.Reward.NewTower != null && Progression.OwnsRewardOf(i, index))
                {
                    into.Add(earlier.Reward.NewTower.Id);
                }
            }
        }

        /// <summary>The place of a level in the campaign, or -1.</summary>
        public static int NodeOf(CampaignCatalog catalog, LevelDefinition level)
        {
            for (int i = 0; catalog != null && level != null && i < catalog.Nodes.Count; i++)
            {
                if (catalog.Nodes[i].Level == level)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Round FIX1 (Remco 2026-12-15: back from Ashen Reach the map opened on the next continent): the node the map
        /// opens on. Back from a level it is that level, so the map shows the continent just played; on a fresh entry, or
        /// when that level is not an open node of the map (a practice arena), it is the furthest open node.
        /// </summary>
        /// <param name="open">Per node of the catalog, whether the map lets it be played.</param>
        /// <param name="lastPlayed">The level played last in this run of the game, or null.</param>
        public static int MapStartNode(CampaignCatalog catalog, IReadOnlyList<bool> open, LevelDefinition lastPlayed)
        {
            int played = NodeOf(catalog, lastPlayed);
            if (played >= 0 && played < open.Count && open[played])
            {
                return played;
            }

            int furthest = 0;
            for (int i = 0; i < open.Count; i++)
            {
                if (open[i])
                {
                    furthest = i;
                }
            }

            return furthest;
        }

        public static bool IsCompleted(CampaignCatalog catalog, int nodeIndex, ProgressService progress)
        {
            LevelDefinition level = catalog.Nodes[nodeIndex].Level;
            return level != null && progress.IsLevelCompleted(level.Id);
        }

        /// <summary>A region can be entered once its first level can be played.</summary>
        public static bool IsRegionOpen(CampaignCatalog catalog, int region, ProgressService progress)
        {
            int first = catalog.FirstNode(region);
            return first >= 0 && IsOpen(catalog, first, progress);
        }

        /// <summary>Index of the furthest region the player can enter; the first one before anything is beaten.</summary>
        public static int ReachedRegion(CampaignCatalog catalog, ProgressService progress)
        {
            int reached = 0;
            for (int region = 0; region < catalog.Regions.Count; region++)
            {
                if (IsRegionOpen(catalog, region, progress))
                {
                    reached = region;
                }
            }

            return reached;
        }

        /// <summary>The highest permanent-upgrade tier the player can buy now: what the furthest continent reached opens.</summary>
        public static int UpgradeTierCap(CampaignCatalog catalog, UpgradeCatalog upgrades, ProgressService progress) =>
            upgrades.TierCap(ReachedRegion(catalog, progress));

        /// <summary>How many levels of the region have been beaten on any difficulty.</summary>
        public static int CompletedInRegion(CampaignCatalog catalog, int region, ProgressService progress)
        {
            int count = 0;
            for (int i = 0; i < catalog.Nodes.Count; i++)
            {
                if (catalog.Nodes[i].Region == region && IsCompleted(catalog, i, progress))
                {
                    count++;
                }
            }

            return count;
        }
    }
}

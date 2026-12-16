using System.Collections.Generic;

namespace Game.Editor
{
    /// <summary>
    /// Every campaign level as a spec, one partial file per continent (<c>LevelSpecs.Crystal.cs</c>, <c>LevelSpecs.Ashen.cs</c>,
    /// <c>LevelSpecs.North.cs</c>, later the other three). A continent's index here is its region index on the globe, and its specs are its levels in
    /// play order; a continent holds twenty levels, and the ones without a spec yet show as "coming soon".
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>The continents in campaign order, each with its level specs in play order.</summary>
        public static CampaignLevelSpec[][] Continents => new[] { Crystal, Ashen, North };

        /// <summary>The towers each continent sells, by id; the build bar hides the ones not unlocked yet.</summary>
        public static string[][] Rosters => new[] { CrystalRoster, AshenRoster, NorthRoster };

        /// <summary>Per continent, the towers whose research upgrades are budgeted before the tower itself exists.</summary>
        public static PlannedUpgradeTower[][] Planned => new[] { CrystalPlanned, AshenPlanned, NorthPlanned };

        /// <summary>
        /// The first continent whose roster has the tower or whose budget plans for it, or -1 for a tower out of the campaign.
        /// Continents are read in order, roster and plan together: a later continent sells every gun of the ones before
        /// it, and a gun one continent planned and the next sells (the Acid Sprayer) stays the first one's, upgrades and all.
        /// </summary>
        public static int ContinentOfTower(string towerId)
        {
            string[][] rosters = Rosters;
            PlannedUpgradeTower[][] planned = Planned;
            for (int c = 0; c < rosters.Length; c++)
            {
                if (System.Array.IndexOf(rosters[c], towerId) >= 0 || (c < planned.Length && System.Array.Exists(planned[c], tower => tower.Id == towerId)))
                {
                    return c;
                }
            }

            return -1;
        }

        public static IEnumerable<CampaignLevelSpec> All
        {
            get
            {
                foreach (CampaignLevelSpec[] continent in Continents)
                {
                    foreach (CampaignLevelSpec spec in continent)
                    {
                        yield return spec;
                    }
                }
            }
        }

        /// <summary>
        /// The recipe ids a level offers (C3-F1): those the levels before it taught, in campaign order (the script's N-1
        /// rule, as for gadgets), and those its own spec names. A level that is not in the campaign offers only its own.
        /// </summary>
        public static List<string> RecipesOffered(IEnumerable<CampaignLevelSpec> campaign, CampaignLevelSpec level)
        {
            var taught = new List<string>();
            bool inCampaign = false;
            foreach (CampaignLevelSpec earlier in campaign)
            {
                if (earlier.Key == level.Key)
                {
                    inCampaign = true;
                    break;
                }

                if (!string.IsNullOrEmpty(earlier.RewardRecipe) && !taught.Contains(earlier.RewardRecipe))
                {
                    taught.Add(earlier.RewardRecipe);
                }
            }

            if (!inCampaign)
            {
                taught.Clear();
            }

            foreach (string own in level.Recipes)
            {
                if (!taught.Contains(own))
                {
                    taught.Add(own);
                }
            }

            return taught;
        }

        public static CampaignLevelSpec ByKey(string key)
        {
            foreach (CampaignLevelSpec spec in All)
            {
                if (spec.Key == key)
                {
                    return spec;
                }
            }

            return null;
        }

        /// <summary>The continent and the 0-based index within it of a level, or false for a key no spec has.</summary>
        public static bool TryLocate(string key, out int continent, out int index)
        {
            CampaignLevelSpec[][] continents = Continents;
            for (continent = 0; continent < continents.Length; continent++)
            {
                for (index = 0; index < continents[continent].Length; index++)
                {
                    if (continents[continent][index].Key == key)
                    {
                        return true;
                    }
                }
            }

            continent = -1;
            index = -1;
            return false;
        }
    }
}

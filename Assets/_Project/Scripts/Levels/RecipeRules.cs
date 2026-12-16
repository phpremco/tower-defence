using System.Collections.Generic;
using Game.Balance;
using Game.Economy;
using Game.Towers;

namespace Game.Levels
{
    /// <summary>
    /// Which weapon combinations the player knows and which of them a level offers (C3-F1). Pure rules over the campaign's
    /// rewards and the saved level results: a combination is the reward of a level, so whoever has beaten that level knows
    /// it, and no save field is needed. An older save that has the level beaten knows it too.
    /// </summary>
    public static class RecipeRules
    {
        /// <summary>The combinations of every level that is beaten on any difficulty.</summary>
        public static void Owned(CampaignCatalog catalog, ProgressService progress, ICollection<CombineRecipe> into)
        {
            for (int i = 0; catalog != null && i < catalog.Nodes.Count; i++)
            {
                LevelDefinition level = catalog.Nodes[i].Level;
                if (level != null && level.Reward.NewRecipe != null && !into.Contains(level.Reward.NewRecipe) && CampaignRules.IsCompleted(catalog, i, progress))
                {
                    into.Add(level.Reward.NewRecipe);
                }
            }
        }

        /// <summary>
        /// The combinations a player who reached this level by playing knows: the rewards of the levels before it, never its
        /// own (<see cref="Progression.OwnsRewardOf"/>, the rule the reward weapons follow). For a level opened ahead of the
        /// save by the developer switch; nothing of it is saved.
        /// </summary>
        public static void TaughtBefore(CampaignCatalog catalog, LevelDefinition level, ICollection<CombineRecipe> into)
        {
            int index = CampaignRules.NodeOf(catalog, level);
            for (int i = 0; index >= 0 && i < catalog.Nodes.Count; i++)
            {
                LevelDefinition earlier = catalog.Nodes[i].Level;
                if (earlier != null && earlier.Reward.NewRecipe != null && !into.Contains(earlier.Reward.NewRecipe) && Progression.OwnsRewardOf(i, index))
                {
                    into.Add(earlier.Reward.NewRecipe);
                }
            }
        }

        /// <summary>
        /// The combinations a level offers this player: those on its list that the player knows and whose two guns are both
        /// among the towers the player can build there. A combination that misses a parent is never shown.
        /// </summary>
        /// <param name="known">What the player knows; null where everything counts as known (the developer unlock, a level outside the campaign).</param>
        public static List<CombineRecipe> Offered(LevelDefinition level, ICollection<CombineRecipe> known, IReadOnlyList<TowerDefinition> towers)
        {
            var offered = new List<CombineRecipe>();
            foreach (CombineRecipe recipe in level.Recipes)
            {
                if (recipe != null && (known == null || known.Contains(recipe)) && Has(towers, recipe.First) && Has(towers, recipe.Second))
                {
                    offered.Add(recipe);
                }
            }

            return offered;
        }

        private static bool Has(IReadOnlyList<TowerDefinition> towers, TowerDefinition wanted)
        {
            for (int i = 0; i < towers.Count; i++)
            {
                if (towers[i] == wanted)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

namespace Game.Editor
{
    /// <summary>
    /// A weapon combination a continent hands out (C3-F1): the two guns, the merged gun, its price, the level whose first
    /// clear teaches it, the level it debuts on (the next one, by the unlock rule), and the reward texts that level's spec
    /// copies. The recipe asset is made from it; a level names it by id (<see cref="CampaignLevelSpec.RewardRecipe"/>).
    /// Pure C#, like the specs, so the lab tools compile it.
    /// </summary>
    public sealed class RecipeSpec
    {
        /// <summary>The recipe's id: the name of its asset in Data/Recipes, never changed once shipped.</summary>
        public string Id = string.Empty;

        /// <summary>The two guns that stand side by side, by tower id.</summary>
        public string First = string.Empty;
        public string Second = string.Empty;

        /// <summary>The gun they become, by tower id.</summary>
        public string Result = string.Empty;

        /// <summary>What merging costs on top of the two guns.</summary>
        public int Cost;

        /// <summary>The level whose first clear teaches it.</summary>
        public string RewardLevel = string.Empty;

        /// <summary>The level that offers it first (the level after <see cref="RewardLevel"/>).</summary>
        public string DebutLevel = string.Empty;

        /// <summary>Where it comes from in the story: a <c>Game.Levels.UnlockSource</c> name.</summary>
        public string Source = "None";

        /// <summary>Who found it, as the result screen shows it.</summary>
        public string Credit = string.Empty;

        /// <summary>The result screen's line on how it was found.</summary>
        public string RewardStory = string.Empty;
    }
}

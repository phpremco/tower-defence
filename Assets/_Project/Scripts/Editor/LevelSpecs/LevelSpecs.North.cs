namespace Game.Editor
{
    /// <summary>
    /// Continent 3, Northern Crown (Docs/STORY.md, continent 3): what its levels share. The continent opens after the first
    /// win of Ashen Reach's last level on any difficulty, read from the level results as Ashen Reach itself is
    /// (<c>Game.Levels.CampaignRules</c>), so no save field is needed. Its levels C3_01 to C3_20 come in batches and join
    /// <see cref="North"/> when they are imported; <see cref="PlanetLayout"/> keeps all twenty sites ready.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>
        /// Every gun the player owns when Ashen Reach is done: its roster and the Cryo Turret it grants. No gun is taken away
        /// at the border. The merged guns are not on it: they come from recipes (<see cref="NorthRecipes"/>), never from the
        /// build bar.
        /// </summary>
        public static readonly string[] NorthRoster = { "PulseRifle", "Cannon", "Laser", "Rocket", "Tesla", "Railgun", "AcidSprayer", "Cryo" };

        /// <summary>
        /// Nothing is planned ahead for research: a merged gun has no upgrades of its own, it wears those of its two parents
        /// (ruling 267), which Crystal Plains and Ashen Reach already pay for.
        /// </summary>
        public static readonly PlannedUpgradeTower[] NorthPlanned = new PlannedUpgradeTower[0];

        /// <summary>
        /// The continent's weapon combinations in the order they are taught (Docs/STORY.md, "Combo's van wapens"). Each level
        /// that teaches one copies its texts and names it in <see cref="CampaignLevelSpec.RewardRecipe"/>; every level after it
        /// offers it.
        /// </summary>
        public static readonly RecipeSpec[] NorthRecipes =
        {
            new RecipeSpec
            {
                Id = "Shatter", First = "Cryo", Second = "Railgun", Result = "Shatter", Cost = 160,
                RewardLevel = "C3_02", DebutLevel = "C3_03",
                Source = "HomePlanetIntel",
                Credit = "Discovered by Dr. Voss",
                RewardStory = "A chilled carcass rang like glass when the rail slug went through it. Dr. Voss has joined the two guns: what the cold has gripped now breaks.",
            },
            new RecipeSpec
            {
                Id = "ArcLaser", First = "Laser", Second = "Tesla", Result = "ArcLaser", Cost = 150,
                RewardLevel = "C3_04", DebutLevel = "C3_05",
                Source = "HomePlanetIntel",
                Credit = "Joined together in Dr. Voss's lab",
                RewardStory = "A Tesla Coil left running beside a Laser Emitter bent the beam, and it did not stop at the first Skitter. Dr. Voss made sure it keeps doing that.",
            },
            new RecipeSpec
            {
                Id = "CorrosiveBlast", First = "Cannon", Second = "AcidSprayer", Result = "CorrosiveBlast", Cost = 150,
                RewardLevel = "C3_07", DebutLevel = "C3_08",
                Source = "HomePlanetIntel",
                Credit = "Mixed and cased by Dr. Voss",
                RewardStory = "One weaver dies and two others put it back. Dr. Voss has filled a cannon shell with reagent: it bursts over the whole group, and whatever it wets stops healing.",
            },
            new RecipeSpec
            {
                Id = "StormFlak", First = "Rocket", Second = "Tesla", Result = "StormFlak", Cost = 160,
                RewardLevel = "C3_11", DebutLevel = "C3_12",
                Source = "HomePlanetIntel",
                Credit = "Wired together by Dr. Voss",
                RewardStory = "A flak burst beside a running Tesla Coil lit the whole sky. Dr. Voss has put the coil in the shell: it strikes one flyer, and the charge runs on through the flock.",
            },
        };

        // The start money goes on where Ashen Reach stopped (its last level: forty steps into the campaign).
        private const int NorthMoney = 200 + CrystalMoneyStep * 40;

        /// <summary>The continent's level specs in play order: levels 1 to 5 (batch C3-L1) and 6 to 10 (batch C3-L2).</summary>
        public static CampaignLevelSpec[] North
        {
            get
            {
                var all = new System.Collections.Generic.List<CampaignLevelSpec>(North01To05);
                all.AddRange(North06To10);
                all.AddRange(North11To15);
                all.AddRange(North16To19);
                all.AddRange(North20);
                return all.ToArray();
            }
        }

        // The combination a level teaches, for its spec to copy the texts of.
        private static RecipeSpec NorthRecipeOf(string levelKey) => System.Array.Find(NorthRecipes, recipe => recipe.RewardLevel == levelKey);
    }
}

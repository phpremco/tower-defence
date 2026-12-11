namespace Game.Editor
{
    /// <summary>
    /// A gun a continent hands out before the level that grants it is written (C2-F3: the Cryo Turret's way back): which
    /// level's first clear grants it, which level it debuts on (the next one, by the unlock rule), and the reward texts that
    /// level's spec copies into its <see cref="CampaignLevelSpec"/> (<see cref="CampaignLevelSpec.RewardTower"/>,
    /// <see cref="CampaignLevelSpec.Source"/>, <see cref="CampaignLevelSpec.Credit"/>,
    /// <see cref="CampaignLevelSpec.RewardStory"/>). Pure C#, like the specs, so the lab tools compile it.
    /// </summary>
    public sealed class TowerRewardSpec
    {
        /// <summary>The tower id the reward grants.</summary>
        public string Tower = string.Empty;

        /// <summary>The level whose first clear grants it.</summary>
        public string RewardLevel = string.Empty;

        /// <summary>The level it debuts on, with its line (the level after <see cref="RewardLevel"/>).</summary>
        public string DebutLevel = string.Empty;

        /// <summary>Where it comes from in the story: a <c>Game.Levels.UnlockSource</c> name.</summary>
        public string Source = "None";

        /// <summary>Who made it, as the result screen shows it.</summary>
        public string Credit = string.Empty;

        /// <summary>The result screen's line on where the new weapon came from.</summary>
        public string RewardStory = string.Empty;
    }
}

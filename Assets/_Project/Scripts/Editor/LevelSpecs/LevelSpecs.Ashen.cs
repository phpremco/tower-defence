namespace Game.Editor
{
    /// <summary>
    /// Continent 2, Ashen Reach (Docs/STORY.md, continent 2): what its levels share. The continent opens after the first
    /// win of Crystal Plains' last level on any difficulty, read from the level results (<c>Game.Levels.CampaignRules</c>:
    /// a site opens once the site before it is beaten), so no save field is needed. Its levels C2_01 to C2_20 are written
    /// per block of the continent, as Crystal Plains' are, and join <see cref="Ashen"/> when they are imported; the
    /// globe sites wait for them in <see cref="PlanetLayout"/>.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>
        /// Every gun the player owns when Crystal Plains is done: its roster and the Acid Sprayer it grants. No gun is taken
        /// away at the border, and the Flak is in hand from the first level, so Ashen Reach has no newcomer rule that keeps
        /// flyers out of its first levels. The Cryo Turret is not on it: it is level 6's reward and sold from level 7 on
        /// (<see cref="AshenCryo"/>), the way Crystal Plains hands out the Acid Sprayer.
        /// </summary>
        public static readonly string[] AshenRoster = { "PulseRifle", "Cannon", "Laser", "Rocket", "Tesla", "Railgun", "AcidSprayer" };

        /// <summary>
        /// Towers Ashen Reach's research budget pays for before they are built (C2-F3): the Cryo Turret, whose upgrades open
        /// with the continent so the budget does not jump when it lands. An entry leaves this list when its tower joins
        /// <see cref="AshenRoster"/>.
        /// </summary>
        public static readonly PlannedUpgradeTower[] AshenPlanned = { new PlannedUpgradeTower(AshenCryoId, "Cryo Turret") };

        /// <summary>
        /// The Cryo Turret's way back (plan C2, Story column): Kiln Run (level 6) grants it after its Slagstrider teaser,
        /// Hearthbreak (level 7) sends the Slagstrider troops and opens with Voss's "Fight fire with cold". Stolen alien tech
        /// (Docs/GAME_DESIGN.md). Level 6's spec copies these fields (batch C2-L2).
        /// </summary>
        public static readonly TowerRewardSpec AshenCryo = new TowerRewardSpec
        {
            Tower = AshenCryoId,
            RewardLevel = "C2_06",
            DebutLevel = "C2_07",
            Source = "StolenAlienTech",
            Credit = "Grown from an alien frost gland in Dr. Voss's lab",
            RewardStory = "Something under the ash keeps itself cold enough to cross the lava fields. Dr. Voss cut out the gland that does it and built a turret around it.",
        };

        private const string AshenCryoId = "Cryo";

        /// <summary>
        /// The Decoy Beacon's way in (plan C2, round C2-F4): Furnace Wells (level 12) grants it with
        /// <c>RewardGadgets = new[] { AshenDecoyId }</c>, which sells it from Dune Sea (level 13) on by the N-1 rule
        /// (<c>GadgetsForSale</c>). Level 13's story rows are written already (<see cref="AshenStory"/>: its opening with
        /// Voss's line and <see cref="AshenDecoyFirstUse"/>), so its spec takes them as every level's does. Batch C2-L3
        /// writes the two specs; until then no level names the beacon.
        /// </summary>
        public const string AshenDecoyId = "DecoyBeacon";
        public const string AshenDecoyRewardLevel = "C2_12";
        public const string AshenDecoyDebutLevel = "C2_13";
        public const string AshenDecoyFirstUseDialogue = "Dlg_C2_13_Decoy";

        /// <summary>The opening of the beacon's debut level, with Voss's "This beacon lures them up" (plan C2, level 13).</summary>
        public const string AshenDecoyDebutDialogue = "Dlg_C2_13_Start";

        /// <summary>The story row of the first beacon set down in a run (a fresh row each call), for the debut level's spec.</summary>
        public static StorySpec AshenDecoyFirstUse => new StorySpec { Kind = "FirstUse", PathObject = AshenDecoyId, Dialogue = AshenDecoyFirstUseDialogue };

        /// <summary>
        /// Spencer's Dash's way in (plan C2, round C2-F5c): Twin Calderas (level 14) grants its perk with
        /// <c>RewardHeroPerk = AshenDashPerkId</c>, and it debuts on Obsidian Steps (level 15) by the N-1 rule. Level 15's
        /// opening is written already (<see cref="AshenStory"/>, Voss's line about the rebuilt jetpack), so its spec takes it
        /// as every level's does. Batch C2-L3 writes the two specs; until then no level grants the Dash.
        /// </summary>
        public const string AshenDashPerkId = "Perk_Dash";
        public const string AshenDashRewardLevel = "C2_14";
        public const string AshenDashDebutLevel = "C2_15";

        /// <summary>The opening of the Dash's debut level (plan C2, level 15).</summary>
        public const string AshenDashDebutDialogue = "Dlg_C2_15_Start";

        /// <summary>The continent's level specs in play order: levels 1 to 20 (batches C2-L1 to C2-L5).</summary>
        public static CampaignLevelSpec[] Ashen
        {
            get
            {
                CampaignLevelSpec[] first = Ashen01To05;
                CampaignLevelSpec[] second = Ashen06To10;
                CampaignLevelSpec[] third = Ashen11To15;
                CampaignLevelSpec[] fourth = Ashen16To19;
                CampaignLevelSpec[] fifth = Ashen20;
                var all = new CampaignLevelSpec[first.Length + second.Length + third.Length + fourth.Length + fifth.Length];
                first.CopyTo(all, 0);
                second.CopyTo(all, first.Length);
                third.CopyTo(all, first.Length + second.Length);
                fourth.CopyTo(all, first.Length + second.Length + third.Length);
                fifth.CopyTo(all, first.Length + second.Length + third.Length + fourth.Length);
                return all;
            }
        }
    }
}

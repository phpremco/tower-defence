using Game.Balance;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Continent 1, Crystal Plains (Docs/STORY.md, S4 spec; S5 from level 7): what the levels share. The levels themselves
    /// are written per block of the continent (S5, D16): <c>LevelSpecs.Crystal.01_06.cs</c>, <c>.07_10.cs</c> and on.
    /// Levels 1 to 6: the script's unlock rule puts each
    /// weapon in the reward of the level before its debut: the Laser debuts in level 2, the Flak (the Rocket) in level 3,
    /// Quick Reload in level 5, the Land Mine and Chrono Field in level 6. No flyers before late in level 3; the fast
    /// Roller is level 5's teaser. Stone (rifts, the Cragback, the Shalebat) is heavy and slow but has no armour yet:
    /// the armour story starts in level 11. Levels 1 and 2 are short (10 to 12 waves) for newcomers; 3 to 6 run 14 to 18.
    /// </summary>
    public static partial class LevelSpecs
    {
        private const int CrystalMoneyStep = 20;

        // Air raids of levels 3 and 4 come packed, so the Flak's splash is clearly the answer (curator decision 8).
        private const float PackedFlyers = 0.45f;
        private const float LooseFlyers = 0.8f;

        // Seconds between loose ants, one at a time: 1.6 cells apart at their pace, more than a shell's reach (Cannon splash 1.2),
        // so rate of fire is the answer (round 21a, Docs/BALANCE.md "Roles by enemy").
        private const float LooseRunners = 1f;

        // The nest behind the first gate of the levels that have one, counted from 1 in the level's nests (RearNestTests pins
        // each to a rear one). The level's rift walkers come out of it as a surprise: the wave grammar's default where a
        // wave's share fills a group (Quartz Flats), the level's own schedule on Landing Site (round 81).
        private const int LandingSiteRearRift = 1;
        private const int GlassMeadowsRearRift = 1;

        /// <summary>S5 round B: the share of its formula bar Glass Meadows' Core Wisp of wave 9 walks in with on Hard (WaveScriptSpec.EarlyBossShare); RoundBTests holds the waves to it.</summary>
        public const float GlassMeadowsHardEarlyBoss = 0.8f;
        private const int QuartzFlatsRearRift = 2;
        private const int QuartzFlatsFrontRift = 1;


        // From Medium on level 3's raids are bigger, so a gun-only defence feels the missing Flak; Easy stays forgiving
        // (curator decision after balance, 2026-11-04). 1.3, the low end of the curator's range: at 1.6 the gun-only probe
        // bot lost every Medium run, at 1.3 it lost two of four (one Skyray through is enough) while the Flak bot held
        // all four untouched. Level 4 keeps its raids: its road joins late, the guns stand where the flight routes meet,
        // and a gun-only bot downed every flyer even at 1.6 and 1.8 times the raid.
        // Round 21a: Hard adds 1.5, and level 4 gets rising raids too (the Gun Turret does little damage up there: GunAirShare).
        private static readonly float[] RisingRaids = { 1f, 1.3f, 1.5f };

        /// <summary>Gun (PulseRifle), Cannon, Laser, Flak (Rocket), Tesla and Railgun; the Acid Sprayer joins in S5.</summary>
        public static readonly string[] CrystalRoster = { "PulseRifle", "Cannon", "Laser", "Rocket", "Tesla", "Railgun" };

        /// <summary>
        /// Towers the continent's research budget already pays for, though they are not built yet (S5 Pre-A, D13): their
        /// research upgrades exist ahead of them so the budget does not jump when the tower lands. An entry leaves this
        /// list when its tower joins <see cref="CrystalRoster"/>.
        /// </summary>
        public static readonly PlannedUpgradeTower[] CrystalPlanned = { new PlannedUpgradeTower("AcidSprayer", "Acid Sprayer") };

        public static CampaignLevelSpec[] Crystal
        {
            get
            {
                var levels = new System.Collections.Generic.List<CampaignLevelSpec>(Crystal01To06);
                levels.AddRange(Crystal07To10);
                levels.AddRange(Crystal11To14);
                levels.AddRange(Crystal15To17);
                return levels.ToArray();
            }
        }

        /// <summary>
        /// Levels 18 to 20 as written, not in the campaign yet (S5 M4 imported 11 to 14, S5 M5 15 to 17). Nothing generates, lists or balances them from here; the pure tests read them so the specs stay
        /// sound. They move into <see cref="Crystal"/> in the round that imports them.
        /// </summary>
        public static CampaignLevelSpec[] CrystalDrafted
        {
            get
            {
                return Crystal18To20;
            }
        }
    }
}

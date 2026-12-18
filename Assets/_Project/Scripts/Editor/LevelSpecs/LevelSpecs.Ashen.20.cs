using Game.Balance;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Ashen Reach's finale, Matriarch's Caldera (plan C2, level 20; batch C2-L5): one great lava pool in the west half,
    /// the Cinder Matriarch's, a road round each side of it, and the base on the east edge so her hunt across the field
    /// reads clearly. She raids on <see cref="AshenFinaleRaidWave"/> (rising out of her pool, the largest early pool, which
    /// <c>ContinentBossBrain.TryEntrancePool</c> picks) and leaves after her raid share, diving back into the lava; what she
    /// left with is her bar on the last wave. Round C2-F9 fixed the length, the raid wave and her bar before the level was
    /// written; batch C2-L5 adds the map, the waves, the look and the story.
    /// </summary>
    public static partial class LevelSpecs
    {
        public const int AshenFinaleWaves = 56;
        /// <summary>Ruling 299: her level's Medium crowd (see LevelSpecs.AshfallMediumCrowd).</summary>
        public const float MatriarchMediumCrowd = 1.35f;

        /// <summary>The crowd grows after her first raid (wave 8), so the opening and the first sky guns stay as measured.</summary>
        public const int MatriarchCrowdFrom = 9;

        /// <summary>Medium's rush on this wave keeps the whole-budget crowd: at x1.35 its cheapest troop runs into the largest group
        /// size, and the capped share would toughen the wave unevenly with the level's scalar (WaveFormulaTests.ALevelsScalar).</summary>
        public const int MatriarchCappedRush = 51;

        /// <summary>Half-way, as the Gravemaw's raid on wave 30 of 60 (ruling 196): she breaks out once and dives away when driven off.</summary>
        public const int AshenFinaleRaidWave = 28;

        /// <summary>The Cinder Matriarch's book bar (body 10900 + armour 5450, her data since round 29), the unit of her multipliers.</summary>
        public const float MatriarchBookBar = 16350f;

        /// <summary>The Gravemaw's book bar (body 23895 + armour 15930), the unit of <see cref="DrillFinaleBoss"/>.</summary>
        public const float GravemawBookBar = 39825f;

        /// <summary>The Sandreaver of Hard and Psycho climbs out of the caldera's sand halfway between her raid and her fight.</summary>
        public const int MatriarchEarlyBossWave = 42;

        // The climbs of the finale: each brings its guests beside the Skitter packs, so fifty-six waves are not one climb.
        private const int MatriarchClimb = 9;

        // The nest of Matriarch's Caldera, counted from 1: the vent pool by the start of the roads.
        private const int MatriarchVent = 1;

        /// <summary>
        /// The walkers per difficulty (Easy to Psycho), measured for a player who arrives with the expected upgrades (round
        /// rUPG: Remco won Medium and Hard with the money unspent). Medium: his own build order loses unless the pile is
        /// spent, a thought-out plan wins at x1.25 and loses at x1.4. Psycho stops at x3: its Sandreaver is never weaker than
        /// the toughest walker it follows (<c>WaveSolver.BossMultiple</c>), and at x4.1 it took the base with her raid.
        /// </summary>
        public static readonly float[] MatriarchWalkers = { 1.3f, 1.64f, 2.5f, 3f };

        /// <summary>
        /// The raids' crowd against the walkers' health: a flyer is as tough as the walkers, and only the sky guns meet it, so
        /// fewer fly. About as many on every difficulty from Medium up, so a raid is never thinner on a harder one.
        /// </summary>
        public static readonly float[] MatriarchRaids = { 0.7f, 0.6f, 0.6f, 0.6f };

        /// <summary>
        /// Her bar over the Gravemaw's per difficulty: both bars were set for a player without upgrades, and hers is the one
        /// Remco has fought with them. Psycho's player has the money for every gun on the field, so hers grows most there.
        /// </summary>
        public static readonly float[] MatriarchBarShare = { 1f, 1.1f, 1.2f, 1.4f };

        // Build-up, a calm stretch round her raid (27 to 29 plain, so the player can turn every gun on her), then climbs of
        // rushes and heavy waves to her fight on a plain last wave.
        private const string MatriarchRhythm = "PPRPHP" + "PRPRHP" + "RPRPHP" + "PRPRHP" + "RPPPPR" + "PRPHPP" + "RPRPHP" + "PRPRHP" + "RPRPHP" + "PP";

        /// <summary>
        /// The bar rule (Docs/COMBAT_RULES.md, "The Cinder Matriarch's bar", written in round C2-F9 before any fight): her bar on
        /// each difficulty is the Gravemaw's current bar on it (ruling 236: Medium x2 of its old human bar 15930) times
        /// <see cref="MatriarchBarShare"/>, because both finales stand at the same place on the boss formula
        /// (<c>WaveFormula.BossBar</c> reads a level's place in its continent, and Ashen Reach runs on Crystal Plains' curve). In
        /// the Gravemaw's form, body plus armour times the profile's health and boss share times her own multiplier, which is
        /// therefore the Gravemaw's multiplier times the ratio of the two book bars and her share: Easy 16249, Medium 35046, Hard
        /// 68698, Psycho 172491. Her raid takes the same bar. If Ashen Reach gets a scale of its own, her multipliers follow it.
        /// A fresh array each read: a static field here could be set before the Gravemaw's, which another part of this class
        /// holds.
        /// </summary>
        public static float[] AshenFinaleBoss
        {
            get
            {
                var bar = new float[DrillFinaleBoss.Length];
                for (int i = 0; i < bar.Length; i++)
                {
                    bar[i] = DrillFinaleBoss[i] * GravemawBookBar / MatriarchBookBar * MatriarchBarShare[i];
                }

                return bar;
            }
        }

        private static CampaignLevelSpec[] Ashen20 => new[]
        {
            // One great lava pool, hers; a road round each side of it; the base on the east edge.
            new CampaignLevelSpec
            {
                Key = "C2_20",
                Name = "Matriarch's Caldera",
                Area = "Matriarch's caldera",
                Briefing = "The caldera at last: one lake of lava, and whatever has been laying eggs in it. A road runs round each side of it to our base on the east rim. Keep guns on both roads, and think before you build cold: whatever lives in there hates the cold.",
                Tint = AshenTint("C2_20"),
                Layout = new LayoutSpec
                {
                    // Two fronts: the north road leaves the west edge, climbs to the north rim and runs east above the caldera,
                    // dips round a pocket and comes down the east side to the last leg; the south road runs below the caldera
                    // along the south rim and joins on the last leg. Her pool fills the west half between them; a small vent
                    // pool by the roads' start is the brood's nest (larvae come out in front of every gate).
                    Key = "C2_20", Template = RoadTemplate.LateJoin, Seed = 220, Width = 44, Height = 26, Legs = 5, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 20), new Cell(6, 20), new Cell(6, 24), new Cell(25, 24), new Cell(25, 14), new Cell(31, 14),
                            new Cell(31, 23), new Cell(37, 23), new Cell(37, 13), new Cell(43, 13),
                        },
                        SecondRoad = new[]
                        {
                            new Cell(0, 5), new Cell(6, 5), new Cell(6, 1), new Cell(28, 1), new Cell(28, 8), new Cell(34, 8),
                            new Cell(34, 4), new Cell(40, 4), new Cell(40, 13),
                        },
                        MainGateShares = new[] { 0.45, 0.66 },
                        SecondGateShares = new[] { 0.38, 0.62 },
                        Liquids = new[]
                        {
                            new LiquidRect("Fire", new Cell(9, 8), new Cell(21, 20)),
                            new LiquidRect("Fire", new Cell(1, 11), new Cell(3, 14)),
                        },
                        SecondLine = new[] { new Cell(35, 21), new Cell(36, 20), new Cell(34, 15), new Cell(35, 11), new Cell(37, 6), new Cell(38, 8) },
                        Nests = new[] { new Cell(2, 12) },
                        ApproachFlats = string.Empty,
                        NorthAirVia = new[] { new Cell(16, 22), new Cell(42, 21) },
                        SouthAirVia = new[] { new Cell(16, 3), new Cell(42, 3) },
                        MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Fire", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_20",
                    Waves = AshenFinaleWaves,
                    SplitFronts = true,
                    FrontGround = new[] { 41f, 42f },
                    AirRouteFronts = new[] { 0, 1 },
                    Budget = 17f, FinalBudget = 340f,
                    // Everything the continent has, climb by climb (nine waves each) beside the Skitter packs and the
                    // Slagstriders, so no wave names more kinds than the preview shows: Prowler packs, then Rollers, Siftjaws and
                    // Cragbacks, Bulwarks, files of Fire Larvae with Emberbats out of the vent, and Prowlers and Rollers again for
                    // the last climb to her. Skyrays for the sky.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2f, 0.34f, pack: 8), Join("Skitter", 4, 0.6f, LooseRunners, loose: true), Join("Slagstrider", 3, 1.8f, 0.95f),
                        Join("Prowler", 2, 1.5f, 0.85f, pack: 5, lastWave: 2 * MatriarchClimb),
                        Join("Roller", MatriarchClimb + 1, 1.2f, 1.4f, lastWave: 3 * MatriarchClimb),
                        Join("Siftjaw", 2 * MatriarchClimb + 1, 1.8f, 1f, lastWave: 4 * MatriarchClimb),
                        Join("Cragback", 2 * MatriarchClimb + 1, 1.2f, 1.9f, lastWave: 5 * MatriarchClimb),
                        Join("Bulwark", 3 * MatriarchClimb + 4, 0.7f, LooseBulwarks, loose: true, lastWave: 5 * MatriarchClimb),
                        Join("FireLarva", 4 * MatriarchClimb + 1, 1.4f, 0.22f, pack: 10),
                        Join("Emberbat", 4 * MatriarchClimb + 1, 1.1f, 1.1f, Nest, 3f, pack: 3, nest: MatriarchVent),
                        Join("Prowler", 5 * MatriarchClimb + 1, 1.4f, 0.85f, pack: 5), Join("Roller", 5 * MatriarchClimb + 1, 1f, 1.4f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    // Raids keep three waves clear of her raid (28) and the Sandreaver (42). Medium flies its fourth at 50, not 31: wave
                    // 31's ground gains nothing from a lean on Medium (Round88nTests, the thin stream).
                    AirWaves = new[] { 8, 16, 22, 50, 31, 46, 12, 38 },
                    AirWavesPerDifficulty = new[] { 3, 4, 6, 7 },
                    AirRaidScale = MatriarchRaids,
                    AirSprinkleFrom = 1,
                    Rhythm = MatriarchRhythm,
                    Bosses = new[] { Boss(AshenFinaleWaves, "CinderMatriarch"), Boss(MatriarchEarlyBossWave, "Sandreaver", Hard, new[] { BossRoute.SecondRoad }) },
                    WalkerShare = MatriarchWalkers,
                    Crowd = new[] { Crowd(MatriarchCappedRush, MatriarchCappedRush, Medium, Medium, 1f), Crowd(MatriarchCrowdFrom, AshenFinaleWaves, Medium, Medium, MatriarchMediumCrowd) },
                    FinaleBossHealth = AshenFinaleBoss,
                    EarlyBossShare = DraftEarlyBoss,
                    // Larva swarms out of the vent by the roads' start (in front of every gate), wave by wave so they come on
                    // every difficulty: the brood she keeps in the lava.
                    Surprises = new[]
                    {
                        Surprise(11, FromNest(MatriarchVent, "FireLarva", 12, interval: 0.25f, delay: 4f)),
                        Surprise(20, FromNest(MatriarchVent, "FireLarva", 14, interval: 0.25f, delay: 4f)),
                        Surprise(33, FromNest(MatriarchVent, "FireLarva", 16, interval: 0.25f, delay: 4f)),
                        Surprise(47, FromNest(MatriarchVent, "FireLarva", 16, interval: 0.22f, delay: 4f)),
                    },
                },
                // Ruling 196 (the Gravemaw's raid) for her: she breaks out of her pool half-way and rejoins the road nearest it.
                BossRaid = new Game.Levels.BossRaidSpot(AshenFinaleRaidWave, 0),
                Look = Dressed("C2_20", AshenLook("C2_20", new Cell(5, 9))),
                Story = AshenStory("C2_20"),
                Money = AshenMoney + CrystalMoneyStep * 19,
                StartEnergy = FirstDroneByWaveThree,
            },
        };
    }
}

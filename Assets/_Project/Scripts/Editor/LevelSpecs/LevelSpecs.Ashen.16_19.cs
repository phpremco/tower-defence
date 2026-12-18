using Game.Balance;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Ashen Reach, levels 16 to 19 (batch C2-L4; PLAN_C2 section 2): the run-up to the Cinder Matriarch, where the waves
    /// grow longer and faster (Docs/STORY.md, continent 2, levels 16-19). Ash Ring puts the base in the middle of a ring of
    /// pale ash with a road reaching it from each side; Ember Delta is three roads over a lava delta, one of which the
    /// lava takes at wave 30 while a cooled arm opens; Smelter's Hollow two roads down into a slag crater with sinkholes
    /// behind the long road's gates; Black Glass Mesa a split base on a black-glass table with sinkholes behind the west
    /// road's gates and two flight lanes, the one level of four fronts. Lava lies on levels 17 and 18 only. Every troop
    /// walks a little closer behind the one before it than on levels 11 to 15 (the "faster" of the script).
    /// </summary>
    public static partial class LevelSpecs
    {
        public const int RingWaves = 44;
        public const int RingEarlyBossWave = 23;

        /// <summary>The wave of Ash Ring on which ORA reads out that the waves come faster (a plain wave on every difficulty).</summary>
        public const int RingFasterWave = 10;

        public const int DeltaWaves = 46;
        public const int DeltaEarlyBossWave = 24;
        public const int DeltaFlood = 30;
        public const int DeltaWarnWaves = 4;
        public const int DeltaCountdownWaves = 2;

        // The nests of Ember Delta, counted from 1: the lava fan inside the first bend, then the lava between the roads.
        private const int DeltaFan = 1;
        private const int DeltaPool = 2;

        public const int HollowWaves = 48;
        public const int HollowEarlyBossWave = 24;
        public const int HollowFirstSinkhole = 12;
        public const int HollowSecondSinkhole = 26;

        // The nests of Smelter's Hollow, counted from 1: the slag pool, the sand pit, then the two sinkholes.
        private const int HollowSlag = 1;
        private const int HollowSand = 2;
        private const int HollowWestHole = 3;
        private const int HollowEastHole = 4;

        public const int MesaGlassWaves = 50;
        public const int MesaGlassEarlyBossWave = 25;
        public const int MesaGlassFirstSinkhole = 14;
        public const int MesaGlassSecondSinkhole = 28;

        /// <summary>Medium's rush on this wave keeps the whole-budget crowd (as LevelSpecs.MatriarchCappedRush).</summary>
        public const int MesaGlassCappedRush = 46;

        // The nests of Black Glass Mesa, counted from 1: the glass fissure, then the two sinkholes.
        private const int MesaGlassFissure = 1;
        private const int MesaGlassOuterHole = 2;
        private const int MesaGlassInnerHole = 3;

        /// <summary>The walkers per difficulty (Easy to Psycho), measured for the expected player (rUPG3, as
        /// LevelSpecs.QuotaWalkers); the last boss's share moved by the same factor.</summary>
        public static readonly float[] RingWalkers = { 2.9f, 2.9f, 4.19f, 6.47f };
        public static readonly float[] DeltaWalkers = { 1.75f, 2.45f, 5.2f, 5.03f };
        public static readonly float[] HollowWalkers = { 1.88f, 1.88f, 2.68f, 4.71f };
        public static readonly float[] MesaGlassWalkers = { 1.42f, 1.42f, 3.55f, 4.15f };

        /// <summary>The last boss's share of its formula bar per difficulty: the boss ladder's lever (WaveFormulaTests).</summary>
        public static readonly float[] RingLastBoss = { 2.9f, 3.34f, 2.82f, 2.85f };
        public static readonly float[] DeltaLastBoss = { 1.75f, 1.94f, 2.88f, 3.04f };
        public static readonly float[] HollowLastBoss = { 1.88f, 2.01f, 1.7f, 2.38f };
        public static readonly float[] MesaGlassLastBoss = { 1.42f, 1.48f, 2.63f, 2.87f };

        // "Longer and faster": one more rush in most six-wave runs than levels 11 to 15 wrote.
        private const string RingRhythm = "PPRPHP" + "PRPRHP" + "RPPRHP" + "PRPRHP" + "RPPHPR" + "PRPRHP" + "RPPPHP" + "PP";
        private const string DeltaRhythm = "PPRPHP" + "PRPRHP" + "RPRPHP" + "PRPRHP" + "RPRHPP" + "PPRPHP" + "RPRPHP" + "PRPP";
        private const string HollowRhythm = "PPRPHP" + "PRPRHP" + "RPRPHP" + "PRPRHP" + "PRPRHP" + "RPRPHP" + "PRPRHP" + "RPPHPP";
        private const string MesaGlassRhythm = "PPRPHP" + "PRPRHP" + "RPRPHP" + "PRPRHP" + "PPRHPR" + "PRPRHP" + "RPRPHP" + "PRPRHP" + "PP";

        // Ember Delta: until the flood every wave walks the main road and the south arm; from it the main road and the
        // north arm, which the cooled lava opens on the same wave.
        private static RoadSpec[] DeltaRoads()
        {
            var plan = new RoadSpec[DeltaWaves];
            for (int wave = 1; wave <= DeltaWaves; wave++)
            {
                plan[wave - 1] = OnRoads(wave, wave < DeltaFlood ? MainRoads.First | MainRoads.Second : MainRoads.First | MainRoads.Third);
            }

            return plan;
        }

        // Ash Ring: the west road winds through the west half and runs east into the base; the east road winds through the
        // east half and runs west into it from the other side. Nothing is shared but the base.
        private static readonly Cell[] RingWest =
        {
            new Cell(0, 22), new Cell(15, 22), new Cell(15, 17), new Cell(4, 17), new Cell(4, 3), new Cell(16, 3), new Cell(16, 8),
            new Cell(9, 8), new Cell(9, 13), new Cell(19, 13),
        };

        // Black Glass Mesa: the west road climbs the west half in an S and runs east into the base.
        private static readonly Cell[] MesaGlassWest =
        {
            new Cell(0, 3), new Cell(17, 3), new Cell(17, 8), new Cell(3, 8), new Cell(3, 23), new Cell(17, 23), new Cell(17, 18),
            new Cell(8, 18), new Cell(8, 13), new Cell(19, 13),
        };

        private static CampaignLevelSpec[] Ashen16To19 => new[]
        {
            // A ring of pale ash round the base in the middle; a road from the west and one from the east, each to its own side.
            new CampaignLevelSpec
            {
                Key = "C2_16",
                Name = "Ash Ring",
                Area = "Ash ring",
                Briefing = "The base stands in the middle this time, inside a ring of ash stones older than the colony. One road comes in from the west, one from the east, and each reaches its own side of the base. Two doors, two fronts, and they come faster now.",
                Tint = AshenTint("C2_16"),
                Layout = new LayoutSpec
                {
                    // Two fronts: each road carries a pair of gates in the middle of its walk and a second line inside its
                    // approach. The east road is the west road's walk turned half round the base, a few cells longer.
                    Key = "C2_16", Template = RoadTemplate.LateJoin, Seed = 216, Width = 44, Height = 26, Legs = 5, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = RingWest,
                        SecondRoad = SplitBaseRoad(RingWest, 2, new Cell(43, 3), new Cell(28, 3), new Cell(28, 8), new Cell(39, 8), new Cell(39, 22),
                            new Cell(27, 22), new Cell(27, 17), new Cell(34, 17), new Cell(34, 12)),
                        SplitBase = true,
                        MainGateShares = new[] { 0.45, 0.62 },
                        SecondGateShares = new[] { 0.45, 0.62 },
                        SecondLine = new[]
                        {
                            new Cell(11, 15), new Cell(14, 16), new Cell(11, 10), new Cell(14, 10),
                            new Cell(29, 10), new Cell(32, 11), new Cell(29, 15), new Cell(32, 16),
                        },
                        NorthAirVia = new[] { new Cell(1, 11) },
                        SouthAirVia = new[] { new Cell(42, 15) },
                        ApproachFlats = string.Empty,
                    },
                    Terrain = new[] { new TerrainShare("Stone", 0.03f) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_16",
                    Waves = RingWaves,
                    SplitFronts = true,
                    FrontGround = new[] { 32f, 49f },
                    AirRouteFronts = new[] { 0, 1 },
                    Budget = 16f, FinalBudget = 300f,
                    // Mixed, and closer together than before: Skitter packs and loose runners, Prowler packs, Slagstriders
                    // and Siftjaws, Rollers, Cragbacks. Seven kinds with the Skyray.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.2f, 0.34f, pack: 8), Join("Prowler", 2, 1.6f, 0.85f, pack: 5), Join("Slagstrider", 3, 1.8f, 0.95f),
                        Join("Skitter", 4, 0.6f, LooseRunners, loose: true), Join("Siftjaw", 5, 1.8f, 1f), Join("Roller", 7, 1.1f, 1.4f),
                        Join("Cragback", 9, 1.2f, 1.9f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 8, 20, 26, 38, 14, 32 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up on both doors, the Sandreaver down the east road at 23 (Hard and Psycho), and the Hive Queen
                    // from the west on a plain last wave.
                    Rhythm = RingRhythm,
                    Bosses = new[] { Boss(RingWaves, "HiveQueen"), Boss(RingEarlyBossWave, "Sandreaver", Hard, new[] { BossRoute.SecondRoad }) },
                    WalkerShare = RingWalkers,
                    Crowd = new[] { Crowd(1, RingWaves, Medium, Medium, BatchThreeMediumCrowd) },
                    LastBossShare = RingLastBoss,
                    EarlyBossShare = DraftEarlyBoss,
                },
                Look = Dressed("C2_16", AshenLook("C2_16", new Cell(22, 24))),
                Story = AshenStory("C2_16"),
                Money = AshenMoney + CrystalMoneyStep * 15,
                StartEnergy = FirstDroneByWaveThree,
            },

            // A lava delta: three roads over its arms; at wave 30 the lava takes the south arm and the north arm cools open.
            new CampaignLevelSpec
            {
                Key = "C2_17",
                Name = "Ember Delta",
                Area = "Ember delta",
                Briefing = "A river of lava fans out into a delta here, and the ground between its arms keeps moving. Two roads are open; the survey says the lava will take the south one before long, and the north arm is cooling. Fire walkers and larvae by the hundred.",
                Tint = AshenTint("C2_17"),
                Layout = new LayoutSpec
                {
                    // Three fronts, two at a time: the main road winds through the middle of the delta (east, down, east,
                    // up, east, down to the last leg) with a pair of gates; the south arm runs along the south edge with a
                    // gate until the flood, the north arm along the north edge with two, sealed until then (rC2L4 m3: one
                    // gate was too thin for the late waves). Lava fills the fan inside the first bend and the pool between
                    // the main road's middle legs.
                    Key = "C2_17", Template = RoadTemplate.LateJoin, Seed = 217, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 18), new Cell(7, 18), new Cell(7, 6), new Cell(18, 6), new Cell(18, 19), new Cell(27, 19),
                            new Cell(27, 12), new Cell(43, 12),
                        },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(40, 2), new Cell(40, 12) },
                        ThirdRoad = new[] { new Cell(0, 23), new Cell(36, 23), new Cell(36, 12) },
                        MainGateShares = new[] { 0.47, 0.63 },
                        SecondGateShares = new[] { 0.55 },
                        ThirdGateShares = new[] { 0.38, 0.6 },
                        Liquids = new[]
                        {
                            new LiquidRect("Fire", new Cell(10, 9), new Cell(15, 15)),
                            new LiquidRect("Fire", new Cell(21, 9), new Cell(24, 17)),
                            new LiquidRect("Fire", new Cell(9, 19), new Cell(15, 20)),
                        },
                        SecondLine = new[] { new Cell(37, 14), new Cell(38, 15), new Cell(38, 8), new Cell(38, 9) },
                        Nests = new[] { new Cell(12, 12), new Cell(22, 13) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Fire", 2) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_17",
                    Waves = DeltaWaves,
                    SplitFronts = true,
                    ExtraRoads = new[] { LayoutChecks.ThirdRoadPath },
                    FrontGround = new[] { 42f, 15f, 43f },
                    Budget = 16f, FinalBudget = 310f,
                    // The fire level: Slagstriders on every road and out of the lava, Fire Larvae ten to a pack, Skitter
                    // packs, Prowler packs, Cragbacks for the slug, Emberbats out of the pool. Seven kinds with the Skyray.
                    // The bats wait 3 s, not 8: the delta's quick waves end their road spawns in 4-6 s, and the surprise shift
                    // (12 s) plus 8 would leave more silence than a breather allows (WaveShape).
                    Troops = new[]
                    {
                        Join("Skitter", 1, 1.8f, 0.34f, pack: 8), Join("Prowler", 2, 1.4f, 0.85f, pack: 5), Join("Slagstrider", 3, 2.4f, 0.95f),
                        Join("FireLarva", 5, 1.6f, 0.22f, pack: 10), Join("Cragback", 8, 1.2f, 1.9f),
                        Join("Slagstrider", 9, 1f, 0.95f, Nest, 6f, nest: DeltaFan),
                        Join("Emberbat", 10, 1.1f, 1.1f, Nest, 3f, pack: 3, nest: DeltaPool),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 8, 20, 38, 14, 34, 26 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 2,
                    // Build-up on the main road and the south arm, the Roller King at 24 (Hard and Psycho), the flood at 30
                    // (the south arm closes, the north arm opens), heavy waves through the middle and the Kilnstrider out
                    // of the delta on a plain last wave.
                    Rhythm = DeltaRhythm,
                    Bosses = new[] { Boss(DeltaWaves, "Kilnstrider"), Boss(DeltaEarlyBossWave, "RollerKing", Hard) },
                    WalkerShare = DeltaWalkers,
                    Crowd = new[] { Crowd(1, DeltaWaves, Medium, Medium, BatchThreeMediumCrowd) },
                    LastBossShare = DeltaLastBoss,
                    EarlyBossShare = DraftEarlyBoss,
                    RoadPlan = DeltaRoads(),
                    // Larva swarms out of the fan, written wave by wave so they come on every difficulty. rC2L4 m2: the fan
                    // swarms at 19 and 35 reached the base on every lost Medium rung; they are a fifth smaller. m4: the pool lies
                    // behind the main road's gates, so its swarms ran straight into the base; all five come out of the fan. m5: Medium
                    // still fell on waves 40 to 45 with the north arm open; the last three swarms are smaller.
                    Surprises = new[]
                    {
                        Surprise(11, FromNest(DeltaFan, "FireLarva", 16, interval: 0.25f, delay: 4f)),
                        Surprise(19, FromNest(DeltaFan, "FireLarva", 16, interval: 0.25f, delay: 4f)),
                        Surprise(27, FromNest(DeltaFan, "FireLarva", 18, interval: 0.25f, delay: 4f)),
                        Surprise(35, FromNest(DeltaFan, "FireLarva", 14, interval: 0.22f, delay: 4f)),
                        Surprise(41, FromNest(DeltaFan, "FireLarva", 16, interval: 0.22f, delay: 4f)),
                    },
                },
                Routes = new[]
                {
                    new RouteScheduleSpec
                    {
                        Road = 1, ClosesAtWave = new[] { DeltaFlood }, WarnWaves = DeltaWarnWaves, CountdownWaves = DeltaCountdownWaves, Colour = "#FF6A20",
                    },
                    new RouteScheduleSpec
                    {
                        Road = 2, OpensAtWave = new[] { DeltaFlood }, WarnWaves = DeltaWarnWaves, CountdownWaves = DeltaCountdownWaves, Colour = "#FFB070",
                    },
                },
                Look = Dressed("C2_17", AshenLook("C2_17", new Cell(31, 4))),
                Story = AshenStory("C2_17"),
                Money = AshenMoney + CrystalMoneyStep * 16,
                StartEnergy = FirstDroneByWaveThree,
            },

            // A smelting crater: two roads down into it, a slag pool and a sand pit, and two sinkholes behind the long road's gates.
            new CampaignLevelSpec
            {
                Key = "C2_18",
                Name = "Smelter's Hollow",
                Area = "Smelter's hollow",
                Briefing = "An old crater the company used as a smelter, slag still glowing at the bottom. The long road winds down into it; a second road follows the north rim. The floor is hollow behind our gates, and the sky is full of them.",
                Tint = AshenTint("C2_18"),
                Layout = new LayoutSpec
                {
                    // Three fronts: the long road winds down into the crater (east, down, east, up, east, down to the last
                    // leg) with a pair of gates on its first climb and one on its last; the rim road runs along the north
                    // edge with a pair of gates and joins on the last leg. The two sinkholes lie behind the first pair and
                    // before the last gate (one front). The slag pool lies inside the first bend, the sand pit by the start.
                    Key = "C2_18", Template = RoadTemplate.LateJoin, Seed = 218, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 10), new Cell(6, 10), new Cell(6, 3), new Cell(15, 3), new Cell(15, 19), new Cell(24, 19),
                            new Cell(24, 5), new Cell(32, 5), new Cell(32, 13), new Cell(43, 13),
                        },
                        SecondRoad = new[] { new Cell(0, 24), new Cell(38, 24), new Cell(38, 13) },
                        MainGateShares = new[] { 0.36, 0.49, 0.66 },
                        SecondGateShares = new[] { 0.45, 0.6 },
                        Liquids = new[]
                        {
                            new LiquidRect("Fire", new Cell(9, 6), new Cell(12, 12)),
                            new LiquidRect("Sand", new Cell(1, 13), new Cell(4, 18)),
                        },
                        SecondLine = new[] { new Cell(35, 15), new Cell(36, 16), new Cell(35, 9), new Cell(38, 10) },
                        Nests = new[] { new Cell(10, 9), new Cell(2, 16) },
                        ApproachFlats = string.Empty,
                        NorthAirVia = new[] { new Cell(20, 22), new Cell(41, 21) },
                        SouthAirVia = new[] { new Cell(28, 8), new Cell(41, 3) },
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Fire", 1), new NestCount("Sand", 1) },
                    Sinkholes = new[]
                    {
                        new LayoutSinkhole(new Cell(21, 14), "Sand", HollowFirstSinkhole),
                        new LayoutSinkhole(new Cell(28, 10), "Sand", HollowSecondSinkhole),
                    },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_18",
                    Waves = HollowWaves,
                    SplitFronts = true,
                    FrontGround = new[] { 88f, 33f },
                    AirRouteFronts = new[] { 1, 0 },
                    Budget = 17f, FinalBudget = 320f,
                    // Diggers and fire walkers with a full sky: Siftjaws and Slagstriders, Skitter packs and loose runners,
                    // Prowler packs, Cragbacks, Emberbats out of the slag, and Dustbats out of the pit as the level's own
                    // surprises. Seven kinds with the Skyray, eight on a surprise.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2f, 0.34f, pack: 8), Join("Prowler", 2, 1.5f, 0.85f, pack: 5), Join("Siftjaw", 3, 2.2f, 1f),
                        Join("Slagstrider", 4, 2f, 0.95f), Join("Skitter", 5, 0.6f, LooseRunners, loose: true), Join("Cragback", 8, 1.2f, 1.9f),
                        Join("Emberbat", 6, 1.2f, 1.1f, Nest, 8f, pack: 3, nest: HollowSlag),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 7, 14, 20, 27, 32, 38, 44 },
                    AirWavesPerDifficulty = new[] { 3, 4, 5, 6 },
                    AirSprinkleFrom = 1,
                    // Build-up, the first sinkhole at 12, the Sky Sovereign at 24 (Hard and Psycho), the second sinkhole at
                    // 26, raids all through and the Sandreaver out of the crater floor on a plain last wave.
                    Rhythm = HollowRhythm,
                    Bosses = new[] { Boss(HollowWaves, "Sandreaver"), Boss(HollowEarlyBossWave, "SkySovereign", Hard) },
                    WalkerShare = HollowWalkers,
                    Crowd = new[] { Crowd(1, HollowWaves, Medium, Medium, BatchThreeMediumCrowd) },
                    LastBossShare = HollowLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = DraftEarlyBoss,
                    Surprises = new[]
                    {
                        Surprise(9, FromNest(HollowSand, "Dustbat", 4, interval: 1.1f, delay: 4f)),
                        Surprise(HollowFirstSinkhole, FromNest(HollowWestHole, "Siftjaw", 4, interval: 0.9f, delay: 5f)),
                        Surprise(15, FromNest(HollowSand, "Dustbat", 5, interval: 1.1f, delay: 4f)),
                        Surprise(17, FromNest(HollowWestHole, "Siftjaw", 5, interval: 0.9f, delay: 5f)),
                        Surprise(22, FromNest(HollowWestHole, "Skitter", 10, interval: 0.34f, delay: 5f)),
                        Surprise(HollowSecondSinkhole, FromNest(HollowEastHole, "Siftjaw", 5, interval: 0.9f, delay: 5f)),
                        Surprise(31, FromNest(HollowEastHole, "Siftjaw", 6, interval: 0.9f, delay: 5f), FromNest(HollowWestHole, "Prowler", 5, interval: 0.85f, delay: 8f)),
                        Surprise(34, FromNest(HollowSand, "Dustbat", 6, interval: 1.1f, delay: 4f)),
                        Surprise(40, FromNest(HollowSand, "Dustbat", 7, interval: 1.1f, delay: 4f)),
                        Surprise(37, FromNest(HollowWestHole, "Siftjaw", 6, interval: 0.9f, delay: 5f), FromNest(HollowEastHole, "Siftjaw", 6, interval: 0.9f, delay: 8f)),
                        Surprise(43, FromNest(HollowEastHole, "Siftjaw", 7, interval: 0.9f, delay: 5f), FromNest(HollowWestHole, "Skitter", 12, interval: 0.34f, delay: 8f)),
                    },
                },
                Look = Dressed("C2_18", AshenLook("C2_18", new Cell(28, 16))),
                Story = AshenStory("C2_18"),
                Money = AshenMoney + CrystalMoneyStep * 17,
                StartEnergy = FirstDroneByWaveThree,
            },

            // A black-glass table: the base in the middle, a road from each side, sinkholes behind the west road's gates, two flight lanes.
            new CampaignLevelSpec
            {
                Key = "C2_19",
                Name = "Black Glass Mesa",
                Area = "Black glass mesa",
                Briefing = "A table of black glass above the caldera country, and the base on top of it, in the middle. A road climbs to each side, the glass under the west road is hollow in two places, and two flight lanes cross the mesa. Everything they have, from every side. Beyond the mesa, the caldera is glowing.",
                Tint = AshenTint("C2_19"),
                Layout = new LayoutSpec
                {
                    // Four fronts: the west road combs the west half in three long columns, three gates on it; the east road
                    // winds through the east half in two long legs and runs west into the base, a pair of gates on it. One
                    // sinkhole lies behind the west road's first gate, one behind its second. The north flight lane crosses
                    // the west road's gates, the south one the east road's.
                    Key = "C2_19", Template = RoadTemplate.LateJoin, Seed = 219, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = MesaGlassWest,
                        SecondRoad = SplitBaseRoad(MesaGlassWest, 2, new Cell(43, 4), new Cell(40, 4), new Cell(40, 23), new Cell(34, 23), new Cell(34, 4),
                            new Cell(28, 4), new Cell(28, 18), new Cell(24, 18), new Cell(24, 12)),
                        SplitBase = true,
                        MainGateShares = new[] { 0.42, 0.51, 0.62 },
                        SecondGateShares = new[] { 0.45, 0.72 },
                        SecondLine = new[]
                        {
                            new Cell(10, 15), new Cell(13, 16), new Cell(10, 10), new Cell(14, 10),
                            new Cell(25, 14), new Cell(27, 16), new Cell(25, 20), new Cell(27, 21),
                        },
                        Nests = new[] { new Cell(12, 1) },
                        NorthAirVia = new[] { new Cell(1, 18) },
                        SouthAirVia = new[] { new Cell(37, 16) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Stone", 1) },
                    Sinkholes = new[]
                    {
                        new LayoutSinkhole(new Cell(0, 14), "Sand", MesaGlassFirstSinkhole),
                        new LayoutSinkhole(new Cell(8, 25), "Sand", MesaGlassSecondSinkhole),
                    },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_19",
                    Waves = MesaGlassWaves,
                    SplitFronts = true,
                    FrontGround = new[] { 45f, 37f },
                    AirRouteFronts = new[] { 0, 1 },
                    Budget = 17f, FinalBudget = 335f,
                    // Everything the continent has: Skitter packs and loose runners, Prowler packs, Slagstriders and Siftjaws,
                    // Fire Larvae ten to a pack, Cragbacks, and Shalebats out of the fissure as the level's own surprises. Seven
                    // kinds with the Skyray, eight on a surprise.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2f, 0.34f, pack: 8), Join("Prowler", 2, 1.4f, 0.85f, pack: 5), Join("Slagstrider", 3, 1.8f, 0.95f),
                        Join("Skitter", 4, 0.6f, LooseRunners, loose: true), Join("Siftjaw", 5, 1.8f, 1f),
                        Join("FireLarva", 10, 1.2f, 0.22f, pack: 10), Join("Cragback", 9, 1.2f, 1.9f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 8, 16, 22, 34, 40, 46, 12 },
                    AirWavesPerDifficulty = new[] { 3, 4, 5, 6 },
                    AirSprinkleFrom = 1,
                    // Build-up on both doors, the first sinkhole at 14, the Kilnstrider up the east road at 25 (Hard and
                    // Psycho), the second sinkhole at 28, and the Crystal Warlord up the glass on a plain last wave
                    // (rC2L4: the Storm Matriarch here lost every Medium and Hard rung above x1 on the boss alone, base whole
                    // before it; a ground boss meets the gates and guns the waves were fought with).
                    Rhythm = MesaGlassRhythm,
                    Bosses = new[] { Boss(MesaGlassWaves, "CrystalWarlord"), Boss(MesaGlassEarlyBossWave, "Kilnstrider", Hard, new[] { BossRoute.SecondRoad }) },
                    WalkerShare = MesaGlassWalkers,
                    Crowd = new[] { Crowd(MesaGlassCappedRush, MesaGlassCappedRush, Medium, Medium, 1f), Crowd(1, MesaGlassWaves, Medium, Medium, BatchThreeMediumCrowd) },
                    LastBossShare = MesaGlassLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = DraftEarlyBoss,
                    Surprises = new[]
                    {
                        Surprise(10, FromNest(MesaGlassFissure, "Shalebat", 4, interval: 1.2f, delay: 4f)),
                        Surprise(MesaGlassFirstSinkhole, FromNest(MesaGlassOuterHole, "Siftjaw", 4, interval: 0.9f, delay: 5f)),
                        Surprise(19, FromNest(MesaGlassOuterHole, "Siftjaw", 5, interval: 0.9f, delay: 5f)),
                        Surprise(24, FromNest(MesaGlassOuterHole, "Skitter", 10, interval: 0.34f, delay: 5f)),
                        Surprise(26, FromNest(MesaGlassFissure, "Shalebat", 5, interval: 1.2f, delay: 4f)),
                        Surprise(MesaGlassSecondSinkhole, FromNest(MesaGlassInnerHole, "Siftjaw", 5, interval: 0.9f, delay: 5f)),
                        Surprise(36, FromNest(MesaGlassFissure, "Shalebat", 6, interval: 1.2f, delay: 4f)),
                        Surprise(33, FromNest(MesaGlassInnerHole, "Siftjaw", 6, interval: 0.9f, delay: 5f), FromNest(MesaGlassOuterHole, "Prowler", 5, interval: 0.85f, delay: 8f)),
                        Surprise(39, FromNest(MesaGlassOuterHole, "Siftjaw", 6, interval: 0.9f, delay: 5f), FromNest(MesaGlassInnerHole, "Siftjaw", 6, interval: 0.9f, delay: 8f)),
                        Surprise(43, FromNest(MesaGlassFissure, "Shalebat", 7, interval: 1.2f, delay: 4f)),
                        Surprise(45, FromNest(MesaGlassInnerHole, "Siftjaw", 7, interval: 0.9f, delay: 5f), FromNest(MesaGlassOuterHole, "Skitter", 12, interval: 0.34f, delay: 8f)),
                    },
                },
                Look = Dressed("C2_19", AshenLook("C2_19", new Cell(22, 3))),
                Story = AshenStory("C2_19"),
                Money = AshenMoney + CrystalMoneyStep * 18,
                StartEnergy = FirstDroneByWaveThree,
            },
        };
    }
}

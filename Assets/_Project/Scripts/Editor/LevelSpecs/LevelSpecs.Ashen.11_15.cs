using Game.Balance;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Ashen Reach, levels 11 to 15 (batch C2-L3; PLAN_C2 section 2): the continent's middle, where the colony is pushed
    /// for more and gets two new tools. Quota Ridge is one road that climbs a mined ridge in columns, black terraces
    /// between them and the quarry's cut beside the first climb; Furnace Wells two roads over a pale ash field pocked with
    /// lava wells, one of which breaks open behind the long road's first gates; Dune Sea one long road over red dunes,
    /// three sinkholes and two flight lanes, where Siftjaw packs come up behind the guns and the Decoy Beacon pulls them
    /// out of the sand; Twin Calderas three roads round and between two lava calderas, the middle one on a span; Obsidian
    /// Steps two roads down black-glass terraces and a third that opens in the middle of the level. Lava lies on levels
    /// 12 and 14 only.
    /// </summary>
    public static partial class LevelSpecs
    {
        public const int QuotaWaves = 34;
        public const int QuotaEarlyBossWave = 18;
        public const int QuotaFirstCut = 17;
        public const int QuotaSecondCut = 25;

        // The nests of Quota Ridge, counted from 1: the quarry's cut west of the first climb.
        private const int QuotaCut = 1;

        public const int FurnaceWaves = 38;
        public const int FurnaceEarlyBossWave = 20;
        public const int FurnaceWellBreaks = 14;
        public const int FurnaceQuotaWave = 10;

        // The nests of Furnace Wells, counted from 1: the well inside the first bend, the well between the roads, then the
        // well that breaks open (the generator writes a map's sinkholes after its nests).
        private const int FurnaceInnerWell = 1;
        private const int FurnaceMidWell = 2;
        private const int FurnaceBrokenWell = 3;

        public const int DuneSeaWaves = 38;
        public const int DuneSeaEarlyBossWave = 20;
        public const int DuneSeaFirstSinkhole = 9;
        public const int DuneSeaSecondSinkhole = 15;
        public const int DuneSeaThirdSinkhole = 23;

        // The nests of Dune Sea, counted from 1: the sand pit west of the first climb, then the three sinkholes in the
        // order they open.
        private const int DuneSeaSandPit = 1;
        private const int DuneSeaWestHole = 2;
        private const int DuneSeaNorthHole = 3;
        private const int DuneSeaEastHole = 4;

        public const int CalderaWaves = 40;
        public const int CalderaEarlyBossWave = 21;
        public const int CalderaThirdFrontFrom = 5;
        private const int CalderaNorthPool = 1;
        private const int CalderaSouthPool = 2;
        private const int CalderaSandPit = 3;

        public const int GlassWaves = 40;
        public const int GlassEarlyBossWave = 21;
        public const int GlassRoadOpens = 15;
        public const int GlassReliefWaves = 3;
        public const float GlassReliefCrowd = 0.75f;
        public const int GlassCountdownWaves = 2;

        /// <summary>rUPG3 (ruling 299, as batch 2): Medium of C2_09 and C2_11 to C2_19 sends more creatures per wave; the walkers
        /// per difficulty were then set against the planner window with the expected upgrades.</summary>
        public const float BatchThreeMediumCrowd = 1.2f;
        private const int GlassFissure = 1;

        /// <summary>The walkers per difficulty (Easy to Psycho), measured for the expected player (rUPG3): each difficulty's
        /// share times the planner's edge over its window middle (Medium x1.32, Hard x1.25, Psycho x1.12); Easy takes
        /// Medium's. The last boss's share moved by the same factor.</summary>
        public static readonly float[] QuotaWalkers = { 3.3f, 3.8f, 4.31f, 4.2f };
        public static readonly float[] FurnaceWalkers = { 1.59f, 1.59f, 2.35f, 4.11f };
        public static readonly float[] DuneSeaWalkers = { 1.42f, 1.42f, 2.01f, 2.83f };
        public static readonly float[] CalderaWalkers = { 1.66f, 1.66f, 3.33f, 5.58f };
        public static readonly float[] GlassWalkers = { 1.45f, 1.45f, 3.04f, 4.19f };

        /// <summary>The last boss's share of its formula bar per difficulty: the boss ladder's lever (WaveFormulaTests).</summary>
        public static readonly float[] QuotaLastBoss = { 3.6f, 4.78f, 4.04f, 2.82f };
        public static readonly float[] FurnaceLastBoss = { 1.66f, 2.19f, 2.23f, 4.17f };
        public static readonly float[] DuneSeaLastBoss = { 1.42f, 1.86f, 1.83f, 2.74f };
        public static readonly float[] CalderaLastBoss = { 2.37f, 2.96f, 2.5f, 3.79f };
        public static readonly float[] GlassLastBoss = { 2.37f, 2.85f, 2.41f, 2.97f };

        // Twin Calderas: until its last third a plain wave walks two of the three roads, the pair changing wave by wave;
        // a heavy wave and every wave from CalderaAllRoadsFrom walk all three (as Ashen Crossroads).
        private const int CalderaAllRoadsFrom = 27;

        private static RoadSpec[] CalderaRotation(string rhythm)
        {
            MainRoads[] pairs = { MainRoads.First | MainRoads.Second, MainRoads.First | MainRoads.Third, MainRoads.Second | MainRoads.Third };
            var plan = new System.Collections.Generic.List<RoadSpec>();
            int turn = 0;
            for (int wave = 1; wave < CalderaAllRoadsFrom; wave++)
            {
                if (wave < CalderaThirdFrontFrom)
                {
                    plan.Add(OnRoads(wave, MainRoads.Both));
                    continue;
                }

                if (rhythm[(wave - 1) % rhythm.Length] == 'H')
                {
                    continue;
                }

                // The Hard boss walks the middle road: its wave's pair holds that road.
                MainRoads pair = pairs[turn++ % pairs.Length];
                plan.Add(OnRoads(wave, wave == CalderaEarlyBossWave ? MainRoads.First | MainRoads.Third : pair));
            }

            return plan.ToArray();
        }

        // Obsidian Steps: until the second road opens every wave walks the main road and the north one.
        private static RoadSpec[] GlassBeforeTheOpening()
        {
            var plan = new RoadSpec[GlassRoadOpens - 1];
            for (int wave = 1; wave < GlassRoadOpens; wave++)
            {
                plan[wave - 1] = OnRoads(wave, MainRoads.First | MainRoads.Third);
            }

            return plan;
        }

        private const string QuotaRhythm = "PPRPHP" + "PPRPHP" + "RPPHPP" + "PRPPHP" + "RPPPHP" + "PRPP";
        private const string FurnaceRhythm = "PPRPHP" + "PRPPHP" + "RPPPHP" + "PPRPHP" + "RPPHPP" + "PRPPHP" + "PP";
        private const string DuneSeaRhythm = "PPRPHP" + "PRPPHP" + "PRPPHP" + "RPPHPP" + "PRPPHP" + "RPPPHP" + "PP";
        private const string CalderaRhythm = "PPRPPH" + "PRPPHP" + "PRPPHP" + "RPPHPP" + "PRPPHP" + "RPPPHP" + "PRPP";
        private const string GlassRhythm = "PPRPHP" + "PRPPHP" + "RPPPHP" + "PRPPHP" + "RPPHPP" + "PRPPHP" + "PRPP";

        private static CampaignLevelSpec[] Ashen11To15 => new[]
        {
            // The mined ridge: one road up and down its columns, black terraces between them, the quarry's cut beside the first climb.
            new CampaignLevelSpec
            {
                Key = "C2_11",
                Name = "Quota Ridge",
                Area = "Quota ridge",
                Briefing = "A ridge the company wants mined. One road climbs it in three columns, with terraces of black rock between them that see two legs at once. The quarry cut west of the first climb is deep, and something lives in it.",
                Tint = AshenTint("C2_11"),
                Layout = new LayoutSpec
                {
                    // One road: in at the south-west, up the first column, east along the crest, down the second column,
                    // east along the foot, up the third and east to the base. A terrace in each bend between the
                    // columns overlooks a pair of gates: the first pair on the first climb, the second round the foot of
                    // the second column. The quarry cut lies west of the first climb, its nest in the middle.
                    Key = "C2_11", Template = RoadTemplate.Hook, Seed = 211, Width = 44, Height = 24, Legs = 3, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 3), new Cell(9, 3), new Cell(9, 20), new Cell(19, 20), new Cell(19, 6), new Cell(31, 6),
                            new Cell(31, 15), new Cell(43, 15),
                        },
                        MainGateShares = new[] { 0.38, 0.48, 0.64, 0.71 },
                        Terraces = new[]
                        {
                            new Cell(12, 9), new Cell(16, 16),
                            new Cell(22, 10), new Cell(27, 17),
                        },
                        Liquids = new[] { new LiquidRect("Stone", new Cell(2, 7), new Cell(6, 17)) },
                        SecondLine = new[] { new Cell(35, 11), new Cell(38, 12), new Cell(35, 18), new Cell(38, 19) },
                        Nests = new[] { new Cell(4, 12) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Stone", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_11",
                    Waves = QuotaWaves,
                    Budget = 14f, FinalBudget = 250f,
                    // Everything the continent has shown so far on one road: Skitter packs and loose runners, Prowler
                    // packs, Slagstriders and Siftjaws as singles, Cragbacks for the slug, Shalebats out of the cut. Seven
                    // kinds with the Skyray.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 8), Join("Prowler", 2, 1.8f, 1f, pack: 5), Join("Skitter", 3, 1.2f, LooseRunners, loose: true),
                        Join("Slagstrider", 4, 1.6f, 1.1f), Join("Cragback", 5, 1.3f, 2.2f), Join("Siftjaw", 7, 1.6f, 1.2f),
                        Join("Shalebat", 8, 1.2f, 1.3f, Nest, 8f, nest: QuotaCut),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 9, 21, 27, 7, 30, 14 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up, heavy waves at 5 and 11, the cut's first pack at 17, the Brood Mother at 18 (Hard and
                    // Psycho), heavy waves at 23 and 29, the second pack at 25 and the Pack Alpha on a plain last wave.
                    Rhythm = QuotaRhythm,
                    Bosses = new[] { Boss(QuotaWaves, "PackAlpha"), Boss(QuotaEarlyBossWave, "BroodMother", Hard) },
                    WalkerShare = QuotaWalkers,
                    Crowd = new[] { Crowd(1, QuotaWaves, Medium, Medium, BatchThreeMediumCrowd) },
                    LastBossShare = QuotaLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = DraftEarlyBoss,
                    // The level's surprise: the quarry cut is a den. Prowlers leap out of it beside the first climb, past
                    // its first gate, and later Cragbacks behind them (fewer as written on Hard and Psycho, where the
                    // count multiplier makes up the rest).
                    Surprises = new[]
                    {
                        Surprise(QuotaFirstCut, 0, Medium, FromNest(QuotaCut, "Prowler", 6, interval: 0.6f, delay: 5f)),
                        Surprise(QuotaFirstCut, Hard, Psycho, FromNest(QuotaCut, "Prowler", 5, interval: 0.6f, delay: 5f)),
                        Surprise(QuotaSecondCut, 0, Medium, FromNest(QuotaCut, "Prowler", 6, interval: 0.6f, delay: 4f), FromNest(QuotaCut, "Cragback", 3, interval: 2f, delay: 10f)),
                        Surprise(QuotaSecondCut, Hard, Psycho, FromNest(QuotaCut, "Prowler", 5, interval: 0.6f, delay: 4f), FromNest(QuotaCut, "Cragback", 2, interval: 2f, delay: 10f)),
                    },
                },
                Look = Dressed("C2_11", AshenLook("C2_11", new Cell(14, 22))),
                Story = AshenStory("C2_11"),
                Money = AshenMoney + CrystalMoneyStep * 10,
                StartEnergy = FirstDroneByWaveThree,
            },

            // A pale ash field pocked with lava wells: two roads, and a well that breaks open behind the long road's first gates.
            new CampaignLevelSpec
            {
                Key = "C2_12",
                Name = "Furnace Wells",
                Area = "Furnace wells",
                Briefing = "An ash field over a furnace: lava wells everywhere, and the fire walkers climb out of them. Two roads cross it. The survey marks one more well under the long road's second bend, sealed for now. It is getting hotter.",
                Tint = AshenTint("C2_12"),
                Layout = new LayoutSpec
                {
                    // Three fronts: the long road winds through the south half in two bends (up, east, down, east, up and
                    // east to the base), a pair of gates round the first bend and one on the last climb; the track runs
                    // straight along the north edge with a pair of gates and joins five cells before the base. Wells of
                    // lava lie inside the first bend, between the roads and west of the start; the sealed well lies inside
                    // the second bend, behind the first pair of gates and before the last one: a front of its own.
                    Key = "C2_12", Template = RoadTemplate.LateJoin, Seed = 212, Width = 44, Height = 24, Legs = 3, Gates = 5, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 9), new Cell(5, 9), new Cell(5, 3), new Cell(11, 3), new Cell(11, 12), new Cell(20, 12),
                            new Cell(20, 3), new Cell(31, 3), new Cell(31, 12), new Cell(43, 12),
                        },
                        SecondRoad = new[] { new Cell(0, 20), new Cell(38, 20), new Cell(38, 12) },
                        MainGateShares = new[] { 0.38, 0.5, 0.66 },
                        SecondGateShares = new[] { 0.45, 0.6 },
                        Liquids = new[]
                        {
                            new LiquidRect("Fire", new Cell(14, 5), new Cell(17, 9)),
                            new LiquidRect("Fire", new Cell(14, 15), new Cell(18, 17)),
                            new LiquidRect("Fire", new Cell(1, 13), new Cell(4, 16)),
                            new LiquidRect("Fire", new Cell(25, 15), new Cell(28, 17)),
                        },
                        SecondLine = new[] { new Cell(35, 13), new Cell(36, 15), new Cell(35, 9), new Cell(38, 10) },
                        Nests = new[] { new Cell(15, 7), new Cell(16, 16) },
                        ApproachFlats = string.Empty,
                        NorthAirVia = new[] { new Cell(22, 22), new Cell(41, 21) },
                        SouthAirVia = new[] { new Cell(25, 1), new Cell(41, 3) },
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Fire", 2) },
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(25, 8), "Fire", FurnaceWellBreaks) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_12",
                    Waves = FurnaceWaves,
                    SplitFronts = true,
                    FrontGround = new[] { 77f, 53f },
                    AirRouteFronts = new[] { 1, 0 },
                    Budget = 15f, FinalBudget = 265f,
                    // The fire walkers' field: Slagstriders on both roads and out of the wells, Skitter packs and loose
                    // runners, Prowler packs, Cragbacks for the slug, Emberbats out of the wells. Six kinds with the Skyray.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.2f, 0.4f, pack: 8), Join("Prowler", 2, 1.6f, 1f, pack: 5), Join("Slagstrider", 3, 2.6f, 1.1f),
                        Join("Skitter", 5, 0.6f, LooseRunners, loose: true), Join("Cragback", 6, 1.3f, 2.2f),
                        Join("Slagstrider", 8, 1f, 1.1f, Nest, 6f, nest: FurnaceInnerWell),
                        Join("Emberbat", 9, 1.2f, 1.3f, Nest, 8f, nest: FurnaceMidWell),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 9, 22, 27, 7, 33, 16 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up, heavy waves at 5 and 11, the well breaks at 14, the Roller King at 20 (Hard and Psycho),
                    // heavy waves at 17, 23, 28 and 35, and the Kilnstrider out of the furnace on a plain last wave.
                    Rhythm = FurnaceRhythm,
                    Bosses = new[] { Boss(FurnaceWaves, "Kilnstrider"), Boss(FurnaceEarlyBossWave, "RollerKing", Hard) },
                    WalkerShare = FurnaceWalkers,
                    Crowd = new[] { Crowd(1, FurnaceWaves, Medium, Medium, BatchThreeMediumCrowd) },
                    LastBossShare = FurnaceLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = DraftEarlyBoss,
                    // What the broken well sends is written wave by wave (a troop's share of a small budget left a
                    // sinkhole silent for waves on end on Sinkhole Basin): Slagstriders from the wave it breaks, a
                    // Skitter swarm, and Slagstriders with Prowlers late. Off the raids, the heavy waves and the bosses.
                    Surprises = new[]
                    {
                        Surprise(FurnaceWellBreaks, FromNest(FurnaceBrokenWell, "Slagstrider", 4, interval: 1.1f, delay: 5f)),
                        Surprise(17, FromNest(FurnaceBrokenWell, "Skitter", 8, interval: 0.4f, delay: 5f)),
                        Surprise(21, FromNest(FurnaceBrokenWell, "Slagstrider", 5, interval: 1.1f, delay: 5f)),
                        Surprise(25, FromNest(FurnaceBrokenWell, "Slagstrider", 5, interval: 1.1f, delay: 5f), FromNest(FurnaceBrokenWell, "Prowler", 5, interval: 1f, delay: 9f)),
                        Surprise(30, FromNest(FurnaceBrokenWell, "Skitter", 10, interval: 0.4f, delay: 5f)),
                        Surprise(32, FromNest(FurnaceBrokenWell, "Slagstrider", 6, interval: 1.1f, delay: 5f), FromNest(FurnaceBrokenWell, "Prowler", 6, interval: 1f, delay: 9f)),
                        Surprise(37, FromNest(FurnaceBrokenWell, "Slagstrider", 6, interval: 1.1f, delay: 5f)),
                    },
                },
                Look = Dressed("C2_12", AshenLook("C2_12", new Cell(6, 15))),
                RewardGadgets = new[] { AshenDecoyId },
                Source = "HomePlanetIntel",
                Credit = "A seismic thumper from the company's mining kit, retuned by Dr. Voss",
                RewardStory = "The company's quota came with a crate of mining kit. Dr. Voss found a seismic thumper in it and retuned it: the diggers take its beat for prey and come up to bite it.",
                Story = AshenStory("C2_12"),
                Money = AshenMoney + CrystalMoneyStep * 11,
                StartEnergy = FirstDroneByWaveThree,
            },

            // Red dunes and one long road; three sinkholes behind its gates, two flight lanes, Siftjaw packs.
            new CampaignLevelSpec
            {
                Key = "C2_13",
                Name = "Dune Sea",
                Area = "Dune sea",
                Briefing = "Red dunes to the edge of the map and one long road through them. The survey reads three voids under it, behind our gates. The diggers come in packs here. Dr. Voss has a beacon for that.",
                Tint = AshenTint("C2_13"),
                Layout = new LayoutSpec
                {
                    // One road in four columns: in at the west, down, east, up the first long column, east along the
                    // north, down the second, east along the floor and up to the base's leg. A pair of gates on the first
                    // long column and a pair round the foot of the second: two kill zones. The west sinkhole lies between
                    // the first pair (its own front, held by the second gate); the north and the east one lie past the
                    // first pair and before the second (one front, held by the third gate). Quicksand fills both bays.
                    Key = "C2_13", Template = RoadTemplate.Hook, Seed = 213, Width = 44, Height = 24, Legs = 5, Gates = 4, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 12), new Cell(5, 12), new Cell(5, 4), new Cell(12, 4), new Cell(12, 21), new Cell(24, 21),
                            new Cell(24, 6), new Cell(35, 6), new Cell(35, 17), new Cell(43, 17),
                        },
                        MainGateShares = new[] { 0.426, 0.49, 0.64, 0.73 },
                        Liquids = new[]
                        {
                            new LiquidRect("Sand", new Cell(15, 5), new Cell(20, 9)),
                            new LiquidRect("Sand", new Cell(27, 11), new Cell(32, 18)),
                            new LiquidRect("Sand", new Cell(0, 16), new Cell(3, 23)),
                        },
                        SecondLine = new[] { new Cell(36, 11), new Cell(39, 12), new Cell(36, 21), new Cell(38, 22) },
                        Nests = new[] { new Cell(1, 20) },
                        ApproachFlats = "Sand",
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Sand", 1) },
                    Sinkholes = new[]
                    {
                        new LayoutSinkhole(new Cell(17, 17), "Sand", DuneSeaFirstSinkhole),
                        new LayoutSinkhole(new Cell(20, 16), "Sand", DuneSeaSecondSinkhole),
                        new LayoutSinkhole(new Cell(21, 12), "Sand", DuneSeaThirdSinkhole),
                    },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_13",
                    Waves = DuneSeaWaves,
                    Budget = 15f, FinalBudget = 265f,
                    // The diggers' sea: Siftjaws on the road from wave 3 as singles, Skitter packs and loose runners,
                    // Prowler packs and Rollers, Cragbacks, Dustbats out of the sand pit. Seven kinds with the Skyray.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.2f, 0.4f, pack: 8), Join("Prowler", 2, 1.6f, 1f, pack: 5),
                        // rTUN: as on Sinkhole Basin, Easy and Medium meet fewer diggers (Siftjaws did most of the lost runs' base damage).
                        Join("Siftjaw", 3, 1.6f, 1.2f, maxDifficulty: Medium), Join("Siftjaw", 3, 2.6f, 1.2f, minDifficulty: Hard),
                        Join("Roller", 4, 1.2f, 1.6f), Join("Skitter", 5, 1f, LooseRunners, loose: true), Join("Cragback", 7, 1.2f, 2.2f),
                        Join("Dustbat", 8, 1.2f, 1.4f, Nest, 8f, nest: DuneSeaSandPit),
                    },
                    // Siftjaw packs come up out of the sinkholes behind the guns, where a beacon set down at the gun line
                    // pulls them out of the sand: the level the Decoy Beacon is sold for. Written wave by wave, off the
                    // raids, the heavy waves and both bosses.
                    Surprises = new[]
                    {
                        // rTUN: Easy and Medium, about 0.6 of the diggers (first entry that applies wins).
                        Surprise(DuneSeaFirstSinkhole, 0, Medium, FromNest(DuneSeaWestHole, "Siftjaw", 2, interval: 1f, delay: 5f)),
                        Surprise(12, 0, Medium, FromNest(DuneSeaWestHole, "Siftjaw", 3, interval: 1f, delay: 5f)),
                        Surprise(DuneSeaSecondSinkhole, 0, Medium, FromNest(DuneSeaNorthHole, "Siftjaw", 3, interval: 1f, delay: 5f)),
                        Surprise(19, 0, Medium, FromNest(DuneSeaWestHole, "Siftjaw", 3, interval: 1f, delay: 5f), FromNest(DuneSeaNorthHole, "Skitter", 8, interval: 0.4f, delay: 8f)),
                        Surprise(DuneSeaThirdSinkhole, 0, Medium, FromNest(DuneSeaEastHole, "Siftjaw", 4, interval: 1f, delay: 5f)),
                        Surprise(26, 0, Medium, FromNest(DuneSeaNorthHole, "Siftjaw", 4, interval: 1f, delay: 5f), FromNest(DuneSeaWestHole, "Prowler", 5, interval: 1f, delay: 8f)),
                        Surprise(31, 0, Medium, FromNest(DuneSeaEastHole, "Siftjaw", 4, interval: 1f, delay: 5f), FromNest(DuneSeaWestHole, "Siftjaw", 3, interval: 1f, delay: 8f)),
                        Surprise(34, 0, Medium, FromNest(DuneSeaNorthHole, "Siftjaw", 4, interval: 1f, delay: 5f), FromNest(DuneSeaEastHole, "Siftjaw", 4, interval: 1f, delay: 8f)),
                        Surprise(37, 0, Medium, FromNest(DuneSeaWestHole, "Siftjaw", 4, interval: 1f, delay: 5f), FromNest(DuneSeaEastHole, "Siftjaw", 4, interval: 1f, delay: 8f)),
                        Surprise(DuneSeaFirstSinkhole, FromNest(DuneSeaWestHole, "Siftjaw", 4, interval: 1f, delay: 5f)),
                        Surprise(12, FromNest(DuneSeaWestHole, "Siftjaw", 5, interval: 1f, delay: 5f)),
                        Surprise(DuneSeaSecondSinkhole, FromNest(DuneSeaNorthHole, "Siftjaw", 5, interval: 1f, delay: 5f)),
                        Surprise(19, FromNest(DuneSeaWestHole, "Siftjaw", 5, interval: 1f, delay: 5f), FromNest(DuneSeaNorthHole, "Skitter", 8, interval: 0.4f, delay: 8f)),
                        Surprise(DuneSeaThirdSinkhole, FromNest(DuneSeaEastHole, "Siftjaw", 6, interval: 1f, delay: 5f)),
                        Surprise(26, FromNest(DuneSeaNorthHole, "Siftjaw", 6, interval: 1f, delay: 5f), FromNest(DuneSeaWestHole, "Prowler", 5, interval: 1f, delay: 8f)),
                        Surprise(31, FromNest(DuneSeaEastHole, "Siftjaw", 6, interval: 1f, delay: 5f), FromNest(DuneSeaWestHole, "Siftjaw", 5, interval: 1f, delay: 8f)),
                        Surprise(34, FromNest(DuneSeaNorthHole, "Siftjaw", 7, interval: 1f, delay: 5f), FromNest(DuneSeaEastHole, "Siftjaw", 6, interval: 1f, delay: 8f)),
                        Surprise(37, FromNest(DuneSeaWestHole, "Siftjaw", 7, interval: 1f, delay: 5f), FromNest(DuneSeaEastHole, "Siftjaw", 7, interval: 1f, delay: 8f)),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 10, 21, 28, 7, 33, 16 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up, heavy waves at 5, 11 and 17, the first sinkhole at 9, the Pack Alpha at 20 (Hard and
                    // Psycho), heavy waves at 22, 29 and 35, and the Sandreaver on a plain last wave.
                    Rhythm = DuneSeaRhythm,
                    Bosses = new[] { Boss(DuneSeaWaves, "Sandreaver"), Boss(DuneSeaEarlyBossWave, "PackAlpha", Hard) },
                    WalkerShare = DuneSeaWalkers,
                    Crowd = new[] { Crowd(1, DuneSeaWaves, Medium, Medium, BatchThreeMediumCrowd) },
                    LastBossShare = DuneSeaLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = DraftEarlyBoss,
                },
                Look = Dressed("C2_13", AshenLook("C2_13", new Cell(30, 3))),
                Story = AshenStory("C2_13"),
                Money = AshenMoney + CrystalMoneyStep * 12,
                StartEnergy = FirstDroneByWaveThree,
            },

            // Two lava calderas: a road round each and the middle road between them on a span.
            new CampaignLevelSpec
            {
                Key = "C2_14",
                Name = "Twin Calderas",
                Area = "Twin calderas",
                Briefing = "Two calderas full of lava, side by side, and a channel of fire between them. One road skirts the north crater, one the south, and the middle road crosses the channel on a span. Fire walkers from the craters, diggers from the sand east of them.",
                Tint = AshenTint("C2_14"),
                Layout = new LayoutSpec
                {
                    // Three fronts: the middle road crosses the channel between the calderas on a span, climbs past the
                    // north crater's east rim and comes down to the last leg, a pair of gates on its climb; the south road
                    // runs along the south edge under the south crater with a pair of gates, the north road along the north
                    // edge over the north crater with one. They meet only on the last leg. A sand pit east of the south
                    // crater; each crater has its nest.
                    Key = "C2_14", Template = RoadTemplate.LateJoin, Seed = 214, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 8), new Cell(4, 8), new Cell(4, 13), new Cell(20, 13), new Cell(20, 20), new Cell(26, 20),
                            new Cell(26, 6), new Cell(31, 6), new Cell(31, 13), new Cell(43, 13),
                        },
                        SecondRoad = new[] { new Cell(0, 1), new Cell(36, 1), new Cell(36, 13) },
                        ThirdRoad = new[] { new Cell(0, 24), new Cell(41, 24), new Cell(41, 13) },
                        MainGateShares = new[] { 0.37, 0.56 },
                        SecondGateShares = new[] { 0.45, 0.57 },
                        ThirdGateShares = new[] { 0.52 },
                        Liquids = new[]
                        {
                            new LiquidRect("Fire", new Cell(9, 15), new Cell(16, 20)),
                            new LiquidRect("Fire", new Cell(9, 5), new Cell(16, 10)),
                            new LiquidRect("Fire", new Cell(11, 10), new Cell(14, 15)),
                            new LiquidRect("Sand", new Cell(1, 3), new Cell(6, 5)),
                        },
                        // The span's shoulders inside the channel are bare ground (a liquid keeps off a road); the field
                        // draws them as lava (ApplySpanShoulders).
                        BareGround = new[] { new Cell(11, 11), new Cell(14, 11), new Cell(11, 14), new Cell(14, 14) },
                        SecondLine = new[] { new Cell(37, 14), new Cell(38, 16) },
                        Nests = new[] { new Cell(12, 18), new Cell(12, 7), new Cell(3, 4) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Fire", 2), new NestCount("Sand", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_14",
                    Waves = CalderaWaves,
                    SplitFronts = true,
                    ExtraRoads = new[] { LayoutChecks.ThirdRoadPath },
                    FrontGround = new[] { 43f, 32f, 20f },
                    Budget = 16f, FinalBudget = 275f,
                    // Fire and sand mixed: Slagstriders and Siftjaws from the first act, Skitter packs and Prowler packs
                    // round them, Cragbacks for the slug. The bats of both elements come out of their nests as the level's
                    // own surprises; Slagstriders wade out of the craters.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 8), Join("Prowler", 2, 1.6f, 1f, pack: 5), Join("Slagstrider", 3, 2.2f, 1.1f),
                        Join("Siftjaw", 5, 2.2f, 1.2f), Join("Cragback", 8, 1.3f, 2.2f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 16, 26, 34, 9, 31, 13 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 4,
                    // Build-up on two fronts, the third joins at 5 in rotation, heavy waves at 6, 11, 17, 22 and 29, the
                    // Kilnstrider at 21 (Hard and Psycho), all three fronts from 27 and the Crystal Warlord on a plain last wave.
                    Rhythm = CalderaRhythm,
                    Bosses = new[] { Boss(CalderaWaves, "CrystalWarlord"), Boss(CalderaEarlyBossWave, "Kilnstrider", Hard) },
                    WalkerShare = CalderaWalkers,
                    Crowd = new[] { Crowd(1, CalderaWaves, Medium, Medium, BatchThreeMediumCrowd) },
                    LastBossShare = CalderaLastBoss,
                    EarlyBossShare = DraftEarlyBoss,
                    RoadPlan = CalderaRotation(CalderaRhythm),
                    Surprises = new[]
                    {
                        Surprise(7, FromNest(CalderaNorthPool, "Emberbat", 3, interval: 1.3f, delay: 4f)),
                        Surprise(12, FromNest(CalderaSandPit, "Dustbat", 4, interval: 1.2f, delay: 4f)),
                        Surprise(15, FromNest(CalderaSouthPool, "Slagstrider", 3, interval: 1.1f, delay: 4f)),
                        Surprise(19, FromNest(CalderaSouthPool, "Emberbat", 4, interval: 1.3f, delay: 4f), FromNest(CalderaSandPit, "Dustbat", 4, interval: 1.2f, delay: 7f)),
                        Surprise(24, FromNest(CalderaNorthPool, "Slagstrider", 4, interval: 1.1f, delay: 4f)),
                        Surprise(28, FromNest(CalderaNorthPool, "Emberbat", 5, interval: 1.3f, delay: 4f)),
                        Surprise(32, FromNest(CalderaSandPit, "Dustbat", 6, interval: 1.2f, delay: 4f), FromNest(CalderaSouthPool, "Slagstrider", 4, interval: 1.1f, delay: 7f)),
                        Surprise(36, FromNest(CalderaNorthPool, "Slagstrider", 5, interval: 1.1f, delay: 4f), FromNest(CalderaSouthPool, "Emberbat", 5, interval: 1.3f, delay: 7f)),
                    },
                },
                Spans = new[] { new SpanSpec { Road = 0, From = new Cell(11, 13), To = new Cell(14, 13) } },
                Look = Dressed("C2_14", AshenLook("C2_14", new Cell(3, 13))),
                RewardHeroPerk = AshenDashPerkId,
                Credit = "A second stage for Spencer's jetpack, from engineering",
                RewardStory = "Engineering bolted a second stage onto Spencer's jetpack. When it is charged, his next flight to another gate is a dash: three times as fast, and no wait to lift off.",
                Story = AshenStory("C2_14"),
                Money = AshenMoney + CrystalMoneyStep * 13,
                StartEnergy = FirstDroneByWaveThree,
            },

            // Black-glass terraces: a road down the steps, one along the north, and a south road that opens at wave 15.
            new CampaignLevelSpec
            {
                Key = "C2_15",
                Name = "Obsidian Steps",
                Area = "Obsidian steps",
                Briefing = "Black glass in steps, and the road comes down them. A second road runs along the north. The south road is sealed under a sheet of glass, and the sheet is cracking: it will break. More of them fly here than anywhere so far.",
                Tint = AshenTint("C2_15"),
                Layout = new LayoutSpec
                {
                    // Three fronts from wave 15: the main road comes down the steps through the middle (east, down, east,
                    // up, east, down to the last leg), a pair of gates round its first step, with a glass terrace inside
                    // each bend; the north road runs along the north edge with one gate; the south road along the south
                    // edge with a pair, sealed until wave 15. The fissure the bats come out of lies west of the first step.
                    Key = "C2_15", Template = RoadTemplate.LateJoin, Seed = 215, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 20), new Cell(8, 20), new Cell(8, 9), new Cell(16, 9), new Cell(16, 20), new Cell(24, 20),
                            new Cell(24, 9), new Cell(43, 9),
                        },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(36, 2), new Cell(36, 9) },
                        ThirdRoad = new[] { new Cell(0, 24), new Cell(41, 24), new Cell(41, 9) },
                        MainGateShares = new[] { 0.434, 0.54 },
                        SecondGateShares = new[] { 0.5, 0.62 },
                        ThirdGateShares = new[] { 0.55 },
                        Terraces = new[]
                        {
                            new Cell(10, 11), new Cell(13, 17),
                            new Cell(18, 11), new Cell(21, 17),
                            new Cell(22, 4), new Cell(32, 6),
                            new Cell(28, 18), new Cell(31, 21),
                        },
                        Liquids = new[] { new LiquidRect("Stone", new Cell(1, 6), new Cell(5, 14)) },
                        SecondLine = new[] { new Cell(37, 10), new Cell(38, 12) },
                        Nests = new[] { new Cell(3, 10) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Stone", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_15",
                    Waves = GlassWaves,
                    SplitFronts = true,
                    ExtraRoads = new[] { LayoutChecks.ThirdRoadPath },
                    FrontGround = new[] { 23f, 17f, 14f },
                    Budget = 16f, FinalBudget = 280f,
                    // Mixed and airy: Skitter packs and loose runners, Prowler packs, Slagstriders and Siftjaws, Cragbacks,
                    // Shalebats out of the fissure, and more raids than any level before it. Seven kinds with the Skyray.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.2f, 0.4f, pack: 8), Join("Prowler", 2, 1.6f, 1f, pack: 5), Join("Slagstrider", 3, 1.8f, 1.1f),
                        Join("Skitter", 4, 0.6f, LooseRunners, loose: true), Join("Siftjaw", 6, 1.8f, 1.2f), Join("Cragback", 8, 1.2f, 2.2f),
                        Join("Shalebat", 5, 1.4f, 1.3f, Nest, 8f, pack: 3, nest: GlassFissure),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 8, 18, 26, 32, 12, 36, 24 },
                    AirWavesPerDifficulty = new[] { 3, 4, 5, 6 },
                    AirSprinkleFrom = 1,
                    // Build-up on two fronts, the south road opens at 15 (its first three waves thinned while it is manned),
                    // the Sandreaver at 21 (Hard and Psycho), heavy waves through the middle and the Storm Matriarch over a
                    // plain last wave.
                    Rhythm = GlassRhythm,
                    Bosses = new[] { Boss(GlassWaves, "StormMatriarch"), Boss(GlassEarlyBossWave, "Sandreaver", Hard) },
                    WalkerShare = GlassWalkers,
                    LastBossShare = GlassLastBoss,
                    EarlyBossShare = DraftEarlyBoss,
                    Crowd = new[] { Crowd(GlassRoadOpens, GlassRoadOpens + GlassReliefWaves - 1, 0, Psycho, GlassReliefCrowd), Crowd(1, GlassWaves, Medium, Medium, BatchThreeMediumCrowd) },
                    RoadPlan = GlassBeforeTheOpening(),
                },
                Routes = new[]
                {
                    new RouteScheduleSpec
                    {
                        Road = 1, OpensAtWave = new[] { GlassRoadOpens }, WarnWaves = GlassRoadOpens, CountdownWaves = GlassCountdownWaves, Colour = "#B890FF",
                    },
                },
                Look = Dressed("C2_15", AshenLook("C2_15", new Cell(5, 18))),
                Story = AshenStory("C2_15"),
                Money = AshenMoney + CrystalMoneyStep * 14,
                StartEnergy = FirstDroneByWaveThree,
            },
        };
    }
}

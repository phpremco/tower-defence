using Game.Balance;
using Game.Levels;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Northern Crown, levels 6 to 10 (batch C3-L2; drafted in round C3-P2). Level 6 is three roads between standing stones,
    /// level 7 one road over a crevasse three times, level 8 the weavers' hollow with the base in the middle and two roads
    /// on one door, level 9 three roads round a pit, level 10 a relay mast whose roads pass the base and turn back on it.
    /// </summary>
    public static partial class LevelSpecs
    {
        public const int CairnfieldWaves = 34;
        public const int CrevasseWaves = 38;
        public const int WeaverHollowWaves = 36;
        public const int VeinwayWaves = 40;
        public const int RelayWaves = 42;
        public const int CairnfieldWeaverWave = 25;
        public const int CrevasseWeaverWave = 25;
        public const int RelayWhiteoutFrom = 24;
        public const int RelayWhiteoutTo = 26;

        /// <summary>How much of a squall's fog the whiteout leaves out: the snow carries it, and a dark creature on the road stays readable (ruling 283).</summary>
        public const float RelayFogThinned = 0.8f;
        public const int VeinwayDialogueWave = 20;
        public const int RelayMessageWave = 14;
        public const int VeinwaySingleRoadWaves = 10;
        public const int VeinwaySurgeFrom = 29;
        public const int VeinwaySurgeTo = 31;
        private const int VeinwayLongWave = 33;
        private const float VeinwayLongWaveCrowd = 0.95f;

        /// <summary>The first raids of levels 6 to 10 on Medium, Hard and Psycho; the crew warns two waves before.</summary>
        public const int CairnfieldFirstRaid = 8;
        public const int CrevasseFirstRaid = 8;
        public const int HollowFirstRaid = 8;
        public const int VeinwayFirstRaid = 7;
        public const int RelayFirstRaid = 7;

        // The burrows the surprises come out of, by nest number on the level; each opens beside a road's entrance on the wave of its first surprise.
        private const int CairnfieldIceNest = 1;
        private const int CairnfieldSouthBurrow = 2;
        private const int CairnfieldNorthBurrow = 3;
        private const int CairnfieldFirstSurprise = 13;
        private const int CairnfieldNorthSurprise = 26;
        private const int CrevasseIceNest = 1;
        private const int HollowBurrow = 1;
        private const int HollowFirstSurprise = 14;
        private const int VeinwayBurrow = 1;
        private const int VeinwayFirstSurprise = 13;
        private const int RelayWestBurrow = 1;
        private const int RelayMiddleBurrow = 2;
        private const int RelayFirstSurprise = 13;
        private const int RelaySecondSurprise = 19;

        // The roads already share the guns out; larger raids ask for guns that a row of Cannons does not have.
        private static readonly float[] OpenRoadRaids = { 1f, 1.6f, 1.3f, 1.2f };
        // C3-H3 (rulings 284, 285 and 287): each level's own walker shares, set so that the expected player wins the difficulty's
        // bound and loses one or two rungs above it. Easy stays at or under Medium; Psycho pays every gun, so its walkers go highest.
        private static readonly float[] CairnfieldWalkers = { 1f, 1f, 1.6f, 3.3f };
        private static readonly float[] CrevasseWalkers = { 1.95f, 2.55f, 3.3f, 4.8f };
        private static readonly float[] WeaverHollowWalkers = { 1.43f, 1.43f, 2.0f, 3.85f };
        private static readonly float[] VeinwayWalkers = { 0.8f, 1.4f, 1.25f, 3.3f };
        private static readonly float[] RelayWalkers = { 1.8f, 2.24f, 2.28f, 3.0f };
        // The last boss of a level is never smaller than the one before it, per difficulty (C3_07's Sky Sovereign stands apart, see
        // its reason): C3-H3 holds levels 6, 8, 9 and 10 a few percent over C3_05's Roller King and over each other, and Hard over Medium.
        private static readonly float[] CairnfieldLastBoss = { 1.33f, 2.55f, 2.13f, 4.58f };
        private static readonly float[] CrevasseLastBoss = { 1.23f, 1.98f, 4.1f, 1.02f };
        private static readonly float[] WeaverHollowLastBoss = { 1.2f, 2.25f, 1.89f, 4.06f };
        private static readonly float[] VeinwayLastBoss = { 1.2f, 2.25f, 1.88f, 4.01f };
        private static readonly float[] RelayLastBoss = { 1.15f, 2.2f, 2.7f, 1.9f };

        // Level 8: the west road comes round the north-west and runs east into the base; the weavers' track joins it there.
        private static readonly Cell[] WeaverHollowWest =
        {
            new Cell(0, 24), new Cell(18, 24), new Cell(18, 19), new Cell(4, 19), new Cell(4, 13), new Cell(22, 13),
        };

        // Level 10: the west road passes north of the base and turns back on its east door.
        private static readonly Cell[] RelayNorth =
        {
            new Cell(0, 24), new Cell(12, 24), new Cell(12, 20), new Cell(24, 20), new Cell(24, 24), new Cell(40, 24), new Cell(40, 12), new Cell(23, 12),
        };

        private static CampaignLevelSpec[] North06To10 => new[]
        {
            new CampaignLevelSpec
            {
                Key = "C3_06", Name = "Cairnfield", Area = "Cairnfield",
                Briefing = "Three roads between standing stones. The stones are the only high ground, and no stone sees two roads. They come down one road at a time, and they change their minds.",
                Tint = "Snow",
                Layout = new LayoutSpec
                {
                    Key = "C3_06", Template = RoadTemplate.LateJoin, Seed = 306, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 19), new Cell(8, 19), new Cell(8, 6), new Cell(18, 6), new Cell(18, 18), new Cell(29, 18), new Cell(29, 12), new Cell(43, 12),
                        },
                        SecondRoad = new[] { new Cell(0, 1), new Cell(22, 1), new Cell(22, 7), new Cell(33, 7), new Cell(33, 1), new Cell(40, 1), new Cell(40, 12) },
                        ThirdRoad = new[] { new Cell(0, 24), new Cell(35, 24), new Cell(35, 12) },
                        MainGateShares = new[] { 0.365, 0.53 },
                        SecondGateShares = new[] { 0.475 },
                        ThirdGateShares = new[] { 0.36, 0.5 },
                        Plateaus = new[] { new Cell(11, 9), new Cell(15, 11), new Cell(21, 13), new Cell(25, 15), new Cell(26, 3), new Cell(29, 4) },
                        SecondLine = new[] { new Cell(33, 9), new Cell(34, 9), new Cell(37, 16), new Cell(38, 17) },
                        Nests = new[] { new Cell(4, 12) },
                        ApproachFlats = string.Empty, MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Ice", 1) },
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(6, 3), "Ice", CairnfieldFirstSurprise), new LayoutSinkhole(new Cell(5, 22), "Ice", CairnfieldNorthSurprise) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_06", Waves = CairnfieldWaves, SplitFronts = true, ExtraRoads = new[] { LayoutChecks.ThirdRoadPath }, FrontGround = new[] { 39f, 16f, 37f },
                    Budget = 16f, FinalBudget = 285f,
                    Troops = new[]
                    {
                        Join("Skitter", 1, 1.2f, 0.34f, pack: 8, lastWave: 21), Join("Prowler", 2, 1f, 0.9f, pack: 4), Join("Cragback", 3, 1f, 2f, lastWave: 8),
                        Join("Skitter", 4, 0.5f, LooseRunners, loose: true),
                        // rTUN: Slagstriders did 75 % of the lost Medium run's base damage and lighter walkers did not move it: fewer on Easy and Medium.
                        Join("Slagstrider", 6, 0.5f, 1f, maxDifficulty: Medium), Join("Slagstrider", 6, 1.2f, 1f, minDifficulty: Hard), Join(ProjectGenerator.ShardbackId, 6, 8f, 2.4f, pack: 2),
                        Join("Frostbat", 9, 1.1f, 1.5f, Nest, 8f, nest: 1), Join(ProjectGenerator.HoarweaverId, CairnfieldWeaverWave + 1, 3f, 1.6f, pack: 2),
                        // Huddles in place of the runners: a blast takes little of a huddle, and from wave 26 the weavers mend what it left.
                        Join(ProjectGenerator.ShiverlingId, 22, 2.8f, 0.22f, pack: 7, maxDifficulty: Medium), Join(ProjectGenerator.ShiverlingId, 22, 4f, 0.22f, pack: 10, minDifficulty: Hard),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { CairnfieldFirstRaid, 20, 27, 14, 32 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = 1, AirRaidScale = OpenRoadRaids,
                    Rhythm = "PPRPHP" + "PRPPHP" + "PRPPHP" + "RPPPHP" + "PPPRHP" + "RPPP",
                    RoadPlan = CairnfieldRoads(),
                    Bosses = new[] { Boss(CairnfieldWaves, ProjectGenerator.FloebreakerId), Boss(17, "RollerKing", Hard, new[] { BossRoute.ThirdRoad }) },
                    Teasers = new[] { Teaser(ProjectGenerator.HoarweaverId, CairnfieldWeaverWave, 3) },
                    // The road nobody is looking at: rollers out of a burrow beside it while the wave walks another.
                    Surprises = new[]
                    {
                        Surprise(CairnfieldFirstSurprise, FromNest(CairnfieldSouthBurrow, "Roller", 4, interval: 1.2f, delay: 4f)),
                        Surprise(22, FromNest(CairnfieldSouthBurrow, "Roller", 10, interval: 0.8f, delay: 4f)),
                        Surprise(CairnfieldNorthSurprise, FromNest(CairnfieldNorthBurrow, "Roller", 10, interval: 0.8f, delay: 4f)),
                        Surprise(30, FromNest(CairnfieldSouthBurrow, "Roller", 8, interval: 0.8f, delay: 4f), FromNest(CairnfieldIceNest, "Roller", 8, interval: 0.8f, delay: 9f)),
                    },
                    WalkerShare = CairnfieldWalkers, LastBossShare = CairnfieldLastBoss, EarlyBossShare = DraftEarlyBoss, AuthoredShare = AuthoredEscortShare,
                },
                Look = Dressed("C3_06", NorthLook("C3_06", new Cell(13, 16))),
                Story = NorthStory("C3_06"),
                Money = NorthMoney + CrystalMoneyStep * 5, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_07", Name = "Blue Crevasse", Area = "Blue crevasse",
                Briefing = "One road, and a crevasse with no floor. It crosses three times on the ice. Guns can stand on both sides and not in between. The walls are hollow, and something is digging in them.",
                Tint = "Ice",
                Layout = new LayoutSpec
                {
                    Key = "C3_07", Template = RoadTemplate.Hook, Seed = 307, Width = 44, Height = 26, Legs = 5, Gates = 4, MaxFronts = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 22), new Cell(33, 22), new Cell(33, 14), new Cell(7, 14), new Cell(7, 4), new Cell(38, 4), new Cell(38, 9), new Cell(43, 9),
                        },
                        MainGateShares = new[] { 0.4, 0.52, 0.61, 0.75 },
                        Liquids = new[]
                        {
                            new LiquidRect("Stone", new Cell(22, 18), new Cell(26, 25)), new LiquidRect("Stone", new Cell(17, 7), new Cell(21, 18)),
                            new LiquidRect("Stone", new Cell(12, 0), new Cell(16, 10)),
                        },
                        // Closed ground over the same rectangles, so the crevasse is drawn right up to the road and each crossing is a bridge.
                        BareGround = new[] { new Cell(22, 18), new Cell(26, 25), new Cell(17, 7), new Cell(21, 18), new Cell(12, 0), new Cell(16, 10) },
                        SecondLine = new[] { new Cell(32, 6), new Cell(35, 9) },
                        Nests = new[] { new Cell(12, 18) },
                        ApproachFlats = string.Empty, MinGateGroups = 2, Flip = true,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Ice", 1) },
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(24, 17), "Ice", 10), new LayoutSinkhole(new Cell(14, 11), "Ice", 18) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_07", Waves = CrevasseWaves,
                    Budget = 17f, FinalBudget = 280f,
                    Troops = new[]
                    {
                        // Huddles and diggers, then the plate with its runners, then the huddles back behind weavers.
                        Join(ProjectGenerator.ShiverlingId, 1, 4f, 0.22f, pack: 10, lastWave: 13), Join("Prowler", 2, 1.3f, 0.9f, pack: 4), Join(ProjectGenerator.SiftjawId, 3, 2.4f, 1f),
                        Join("Frostbat", 9, 1.6f, 1.3f, Nest, 8f, nest: 1, lastWave: 34), Join(ProjectGenerator.ShardbackId, 8, 9f, 2.4f, lastWave: 31), Join("Roller", 12, 2f, 1.2f, lastWave: 26),
                        Join(ProjectGenerator.ShiverlingId, 27, 4f, 0.22f, pack: 10, lastWave: 37), Join(ProjectGenerator.HoarweaverId, 27, 2f, 1.6f, pack: 2),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { CrevasseFirstRaid, 20, 29, 13, 35 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = 1,
                    Rhythm = "PPRPHP" + "PPRPHP" + "PRPPHP" + "PPRPHP" + "PPRPPH" + "PPRPPP" + "PP",
                    Bosses = new[] { Boss(CrevasseWaves, "SkySovereign"), Boss(18, "Sandreaver", Hard) },
                    Surprises = new[]
                    {
                        Surprise(12, FromNest(2, ProjectGenerator.SiftjawId, 5, interval: 1f, delay: 5f)),
                        Surprise(19, FromNest(3, ProjectGenerator.SiftjawId, 6, interval: 1f, delay: 5f)),
                        // The second lesson about the weavers: a knot of them that mend each other.
                        Surprise(CrevasseWeaverWave, FromNest(CrevasseIceNest, ProjectGenerator.HoarweaverId, 4, interval: 0.9f, delay: 4f)),
                        Surprise(34, FromNest(2, ProjectGenerator.SiftjawId, 5, interval: 1f, delay: 4f), FromNest(3, ProjectGenerator.SiftjawId, 5, interval: 1f, delay: 9f)),
                    },
                    WalkerShare = CrevasseWalkers, LastBossShare = CrevasseLastBoss, EarlyBossShare = DraftEarlyBoss,
                },
                LastBossRaisedOnPurpose = true,
                LastBossRaisedReason = "One road and the toughest walkers of the batch: the Sky Sovereign stands well over them, or it is just another bird.",
                Look = Dressed("C3_07", BlueCrevasseLook()),
                RewardRecipe = NorthRecipeOf("C3_07").Id, Source = NorthRecipeOf("C3_07").Source, Credit = NorthRecipeOf("C3_07").Credit,
                RewardStory = NorthRecipeOf("C3_07").RewardStory,
                Story = NorthStory("C3_07"),
                Money = NorthMoney + CrystalMoneyStep * 6, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_08", Name = "Weaver's Hollow", Area = "Weaver's hollow",
                Briefing = "The hollow where the weavers spin. The base stands in the middle of it: two roads come in at the west door, one at the east. A weaver alone is nothing. A group of them does not die.",
                Tint = "Snow",
                Layout = new LayoutSpec
                {
                    Key = "C3_08", Template = RoadTemplate.LateJoin, Seed = 308, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = WeaverHollowWest,
                        SecondRoad = SplitBaseRoad(WeaverHollowWest, 2, new Cell(43, 4), new Cell(25, 4), new Cell(25, 9), new Cell(39, 9), new Cell(39, 22), new Cell(30, 22), new Cell(30, 12)),
                        ThirdRoad = new[] { new Cell(0, 9), new Cell(13, 9), new Cell(13, 4), new Cell(3, 4), new Cell(3, 1), new Cell(17, 1), new Cell(17, 13) },
                        SplitBase = true,
                        MainGateShares = new[] { 0.66 },
                        SecondGateShares = new[] { 0.36, 0.58 },
                        ThirdGateShares = new[] { 0.36, 0.62 },
                        SecondLine = new[] { new Cell(15, 7), new Cell(16, 10), new Cell(27, 15), new Cell(28, 18), new Cell(32, 14), new Cell(33, 17) },
                        ApproachFlats = string.Empty,
                    },
                    Terrain = new[] { new TerrainShare(LayoutTerrain.RaisedName, 0.03f) },
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(9, 22), "Ice", HollowFirstSurprise) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_08", Waves = WeaverHollowWaves, SplitFronts = true, ExtraRoads = new[] { LayoutChecks.ThirdRoadPath }, FrontGround = new[] { 26f, 39f, 27f },
                    Budget = 17f, FinalBudget = 285f,
                    Troops = new[]
                    {
                        Join(ProjectGenerator.ShiverlingId, 1, 2.8f, 0.2f, pack: 7, lastWave: 16, maxDifficulty: Medium), Join(ProjectGenerator.ShiverlingId, 1, 4f, 0.2f, pack: 10, lastWave: 16, minDifficulty: Hard),
                        // rTUN: Prowlers (and, with lighter walkers, Shiverlings) did the lost Medium runs' base damage: fewer on Easy and Medium.
                        Join("Prowler", 2, 1.3f, 0.9f, pack: 4, maxDifficulty: Medium), Join("Prowler", 2, 2f, 0.9f, pack: 4, minDifficulty: Hard), Join(ProjectGenerator.HoarweaverId, 4, 1.8f, 1.6f, pack: 2),
                        Join("Slagstrider", 6, 1.4f, 1f, lastWave: 22), Join(ProjectGenerator.ShardbackId, 9, 5f, 2.4f), Join("Skitter", 3, 0.6f, LooseRunners, loose: true),
                        Join("Roller", 18, 0.9f, 1.2f, lastWave: 28, maxDifficulty: Medium), Join("Roller", 18, 1.4f, 1.2f, lastWave: 28, minDifficulty: Hard),
                        Join(ProjectGenerator.ShiverlingId, 26, 1.8f, 0.2f, pack: 5, maxDifficulty: Medium), Join(ProjectGenerator.ShiverlingId, 26, 4f, 0.2f, pack: 10, minDifficulty: Hard),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { HollowFirstRaid, 21, 28, 14, 33 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = 1,
                    Rhythm = "PPRPHP" + "PPRPHP" + "PRPPHP" + "PRPPHP" + "PRPPHP" + "PRPPHP",
                    RoadPlan = HollowRoads(),
                    Bosses = new[] { Boss(WeaverHollowWaves, ProjectGenerator.HoarMatronId, 0, new[] { BossRoute.SecondRoad }), Boss(17, "Kilnstrider", Hard, new[] { BossRoute.ThirdRoad }) },
                    Surprises = new[]
                    {
                        // Knots of weavers in the west, on waves whose walkers all come in at the east door.
                        Surprise(HollowFirstSurprise, FromNest(HollowBurrow, ProjectGenerator.HoarweaverId, 4, interval: 0.9f, delay: 4f)),
                        Surprise(22, FromNest(HollowBurrow, ProjectGenerator.HoarweaverId, 4, interval: 0.9f, delay: 4f)),
                        Surprise(30, FromNest(HollowBurrow, ProjectGenerator.HoarweaverId, 5, interval: 0.8f, delay: 4f), FromNest(HollowBurrow, "Roller", 4, interval: 1f, delay: 8f)),
                    },
                    WalkerShare = WeaverHollowWalkers, LastBossShare = WeaverHollowLastBoss, EarlyBossShare = DraftEarlyBoss,
                },
                Look = Dressed("C3_08", NorthLook("C3_08", new Cell(35, 14))),
                Story = NorthStory("C3_08"),
                Money = NorthMoney + CrystalMoneyStep * 7, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_09", Name = "Veinway", Area = "The veinway",
                Briefing = "Three roads follow three crystal veins round a pit. The best ground on this map would be the middle, and there is no ground in the middle. When the light in the veins jumps, the waves run together.",
                Tint = "Stone",
                Layout = new LayoutSpec
                {
                    Key = "C3_09", Template = RoadTemplate.LateJoin, Seed = 309, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 17), new Cell(6, 17), new Cell(6, 24), new Cell(17, 24), new Cell(17, 17), new Cell(26, 17), new Cell(26, 24), new Cell(33, 24), new Cell(33, 13), new Cell(43, 13),
                        },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(40, 2), new Cell(40, 13) },
                        ThirdRoad = new[] { new Cell(0, 13), new Cell(13, 13), new Cell(13, 8), new Cell(36, 8), new Cell(36, 13) },
                        MainGateShares = new[] { 0.37, 0.585 },
                        SecondGateShares = new[] { 0.45 },
                        ThirdGateShares = new[] { 0.4, 0.6 },
                        // The pit's own ground: no gun, no prop.
                        BareGround = new[] { new Cell(18, 10), new Cell(26, 15) },
                        SecondLine = new[] { new Cell(31, 10), new Cell(32, 11), new Cell(37, 16), new Cell(38, 17) },
                        ApproachFlats = string.Empty, MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(3, 11), "Ice", VeinwayFirstSurprise) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_09", Waves = VeinwayWaves, SplitFronts = true, ExtraRoads = new[] { LayoutChecks.ThirdRoadPath }, FrontGround = new[] { 56f, 26f, 48f },
                    Budget = 16f, FinalBudget = 340f,
                    Troops = new[]
                    {
                        // Chapters: plate and small fry, then diggers, then the weavers behind their wall, then the stampede of the surge.
                        Join("Skitter", 1, 1.6f, 0.34f, pack: 8, lastWave: 16), Join("Cragback", 2, 2f, 2f, lastWave: 12), Join("Prowler", 3, 2f, 0.9f, pack: 4),
                        Join(ProjectGenerator.SiftjawId, 7, 2.4f, 1f, lastWave: 19), Join(ProjectGenerator.ShardbackId, 10, 6f, 2.4f, pack: 2), Join(ProjectGenerator.HoarweaverId, 14, 1.8f, 1.6f, pack: 2),
                        Join("Roller", 24, 2.6f, 0.9f, pack: 4), Join(ProjectGenerator.SiftjawId, 32, 1.6f, 1f), Join("Skitter", 20, 0.8f, LooseRunners, loose: true),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { VeinwayFirstRaid, 16, 27, 13, 35 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = 1, AirRaidScale = OpenRoadRaids,
                    Rhythm = "PPRPHP" + "PPRPHP" + "PPRPHP" + "PPRPHP" + "PRPPPP" + "PPRPPH" + "PRPP",
                    RoadPlan = VeinwayRoads(),
                    Bosses = new[] { Boss(VeinwayWaves, "CoreWisp"), Boss(20, "CrystalWarlord", Hard, new[] { BossRoute.SecondRoad }) },
                    Surprises = new[]
                    {
                        Surprise(VeinwayFirstSurprise, FromNest(VeinwayBurrow, ProjectGenerator.SiftjawId, 5, interval: 0.9f, delay: 4f)),
                        Surprise(22, FromNest(VeinwayBurrow, ProjectGenerator.HoarweaverId, 4, interval: 0.9f, delay: 4f)),
                        Surprise(34, FromNest(VeinwayBurrow, ProjectGenerator.ShardbackId, 4, interval: 2f, delay: 4f), FromNest(VeinwayBurrow, ProjectGenerator.HoarweaverId, 3, interval: 1f, delay: 7f)),
                    },
                    WalkerShare = VeinwayWalkers, LastBossShare = VeinwayLastBoss, EarlyBossShare = DraftEarlyBoss,
                    // rRED: wave 33's ground stream ran 61.5 s on Medium and Hard, past the Chrono Field (60 s, Round88aFeelTests).
                    Crowd = new[] { Crowd(VeinwayLongWave, VeinwayLongWave, Medium, Hard, VeinwayLongWaveCrowd) },
                },
                Events = new[] { new LevelEvent(LevelEventKind.Surge, VeinwaySurgeFrom, VeinwaySurgeTo) },
                Look = Dressed("C3_09", VeinwayLook()),
                Story = NorthStory("C3_09"),
                Money = NorthMoney + CrystalMoneyStep * 8, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_10", Name = "Relay Nine", Area = "Relay nine",
                Briefing = "A company mast that is not on our map, and our base beside it. Each road walks past us, out of reach, and turns back on the far door. The forecast says whiteout. Build before you stop seeing.",
                Tint = "Snow",
                Layout = new LayoutSpec
                {
                    Key = "C3_10", Template = RoadTemplate.LateJoin, Seed = 310, Width = 44, Height = 26, Legs = 5, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = RelayNorth,
                        SecondRoad = SplitBaseRoad(RelayNorth, 2, new Cell(43, 5), new Cell(32, 5), new Cell(32, 1), new Cell(20, 1), new Cell(20, 5), new Cell(4, 5), new Cell(4, 13)),
                        SplitBase = true,
                        MainGateShares = new[] { 0.5, 0.7 },
                        SecondGateShares = new[] { 0.5, 0.7 },
                        SecondLine = new[] { new Cell(28, 15), new Cell(31, 16), new Cell(29, 10), new Cell(32, 11), new Cell(11, 10), new Cell(14, 11), new Cell(12, 14), new Cell(15, 15) },
                        NorthAirVia = new[] { new Cell(30, 21) },
                        SouthAirVia = new[] { new Cell(15, 3) },
                        ApproachFlats = string.Empty,
                    },
                    Terrain = new[] { new TerrainShare(LayoutTerrain.RaisedName, 0.03f) },
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(6, 22), "Ice", RelayFirstSurprise), new LayoutSinkhole(new Cell(18, 22), "Ice", RelaySecondSurprise) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_10", Waves = RelayWaves, SplitFronts = true, FrontGround = new[] { 45f, 46f }, AirRouteFronts = new[] { 0, 1 },
                    Budget = 18f, FinalBudget = 300f,
                    Troops = new[]
                    {
                        // Huddles all the way, behind weavers from wave 11; the runners that hide the whiteout's rollers, then the diggers.
                        // C3-H3 (ruling 302): huddles of 2 and Shardbacks one by one, so a leaning wave or raid can deal its share to the heavy front (Round88mTests).
                        Join(ProjectGenerator.ShiverlingId, 1, 4f, 0.2f, pack: 2, lastWave: 41), Join("Prowler", 2, 1.4f, 0.9f, pack: 4), Join(ProjectGenerator.ShardbackId, 5, 5f, 2.4f, pack: 1),
                        Join("Skitter", 4, 0.6f, LooseRunners, loose: true), Join("Slagstrider", 7, 1.8f, 1f, lastWave: 22), Join(ProjectGenerator.HoarweaverId, 11, 2.4f, 1.6f, pack: 2),
                        Join("Roller", 17, 2f, 1.2f, lastWave: 32), Join(ProjectGenerator.SiftjawId, 24, 1.6f, 1f),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { RelayFirstRaid, 16, 30, 12, 26 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = 1, AirRaidScale = OpenRoadRaids,
                    Rhythm = "PPRPHP" + "PPRPHP" + "PRPPHP" + "PPRPHP" + "PPRPHP" + "PPRPHP" + "PPRPPP",
                    Bosses = new[] { Boss(RelayWaves, "StormMatriarch"), Boss(22, "RollerKing", Hard, new[] { BossRoute.SecondRoad }) },
                    Surprises = new[]
                    {
                        Surprise(RelayFirstSurprise, FromNest(RelayWestBurrow, "Roller", 5, interval: 1f, delay: 4f)),
                        Surprise(RelaySecondSurprise, FromNest(RelayMiddleBurrow, ProjectGenerator.HoarweaverId, 4, interval: 0.9f, delay: 4f)),
                        // Inside the whiteout, out of the ground half way down the north road; on Psycho the raid of the next wave is hidden as well.
                        Surprise(25, FromNest(RelayMiddleBurrow, ProjectGenerator.SiftjawId, 6, interval: 0.9f, delay: 4f)),
                        Surprise(33, FromNest(RelayWestBurrow, ProjectGenerator.ShardbackId, 4, interval: 2f, delay: 4f), FromNest(RelayMiddleBurrow, "Roller", 6, interval: 0.8f, delay: 9f)),
                    },
                    WalkerShare = RelayWalkers, LastBossShare = RelayLastBoss, EarlyBossShare = DraftEarlyBoss,
                },
                Events = new[] { LevelEvent.Whiteout(RelayWhiteoutFrom, RelayWhiteoutTo, RelaySnowfall, RelayWhiteoutWarning, RelayFogThinned) },
                Look = Dressed("C3_10", NorthLook("C3_10", new Cell(26, 6))),
                RewardHeroPerk = ProjectGenerator.ArcBladeId, Source = "HomePlanetIntel", Credit = "Arc coil fitted by Dr. Voss",
                RewardStory = "One coil in the mast still held a charge. Dr. Voss built it into Spencer's blade: the slash jumps from the first creature to two more.",
                Story = NorthStory("C3_10"),
                Money = NorthMoney + CrystalMoneyStep * 9, StartEnergy = FirstDroneByWaveThree,
            },
        };

        // This map is larger and has more open rock than the proof maps the looks were lit on, so levels 7 and 9 take more light.
        private static LookSpec BlueCrevasseLook()
        {
            LookSpec look = NorthLook("C3_07", new Cell(26, 10));
            look.LightIntensity = 1.6f;
            look.GroundTintLift = 1.2f;
            return look;
        }

        // The veins start under the three roads and all run to the pit.
        private static LookSpec VeinwayLook()
        {
            LookSpec look = NorthLook("C3_09", new Cell(22, 13));
            look.LightIntensity = 1.95f;
            look.GroundTintLift = 2.1f;
            look.Landmark.VeinStarts = new[]
            {
                new Cell(2, 15), new Cell(9, 21), new Cell(14, 21), new Cell(21, 21), new Cell(30, 21), new Cell(31, 12), new Cell(3, 10), new Cell(8, 4), new Cell(20, 4), new Cell(33, 4), new Cell(40, 8),
            };
            return look;
        }

        // Door by door: both west roads, then the east one, and every few waves all three.
        private static RoadSpec[] HollowRoads()
        {
            const MainRoads west = MainRoads.First | MainRoads.Third;
            MainRoads[] turns = { west, MainRoads.Second, MainRoads.All, west, MainRoads.All, MainRoads.Second, MainRoads.First, MainRoads.All };
            var plan = new RoadSpec[WeaverHollowWaves];
            for (int wave = 1; wave <= WeaverHollowWaves; wave++)
            {
                plan[wave - 1] = OnRoads(wave, wave == WeaverHollowWaves ? MainRoads.All : turns[(wave - 1) % turns.Length]);
            }

            return plan;
        }

        // One road a wave while the first guns go up, then two of the three, in turn; from the wave the crew sees where the veins point, all three at once.
        private static RoadSpec[] VeinwayRoads()
        {
            MainRoads[] single = { MainRoads.First, MainRoads.Third, MainRoads.Second };
            MainRoads[] turns = { MainRoads.Both, MainRoads.Second | MainRoads.Third, MainRoads.First | MainRoads.Third };
            var plan = new RoadSpec[VeinwayDialogueWave - 1];
            for (int wave = 1; wave < VeinwayDialogueWave; wave++)
            {
                plan[wave - 1] = OnRoads(wave, wave <= VeinwaySingleRoadWaves ? single[(wave - 1) % single.Length] : turns[(wave - 1) % turns.Length]);
            }

            return plan;
        }

        // One road a wave, then two, never the same road twice running; the last wave keeps to two, or the boss has the guns to itself.
        private static RoadSpec[] CairnfieldRoads()
        {
            MainRoads[] turns =
            {
                MainRoads.First, MainRoads.Third, MainRoads.Second, MainRoads.First | MainRoads.Third, MainRoads.Second, MainRoads.Third, MainRoads.Both,
            };
            var plan = new RoadSpec[CairnfieldWaves];
            for (int wave = 1; wave <= CairnfieldWaves; wave++)
            {
                plan[wave - 1] = OnRoads(wave, wave == CairnfieldWaves ? MainRoads.First | MainRoads.Third : wave == CairnfieldWeaverWave ? MainRoads.First : turns[(wave - 1) % turns.Length]);
            }

            return plan;
        }
    }
}

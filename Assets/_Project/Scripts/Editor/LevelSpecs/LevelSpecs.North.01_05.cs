using Game.Balance;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Northern Crown, levels 1 to 5 (batch C3-L1; PLAN_C3 section 2). Level 1 is two roads past a frozen lake, level 2 one long road through snow gullies with
    /// diggers under it, level 3 ice floes, level 4 three roads of which the north one opens when the bay freezes over,
    /// level 5 the first base in the middle, reached from the south and from the north.
    /// </summary>
    public static partial class LevelSpecs
    {
        public const int RimefallWaves = 28;
        public const int GulliesWaves = 30;
        public const int GlasswaterWaves = 32;
        public const int FlatsWaves = 34;
        public const int FlatsFreeze = 15;
        public const int SplitfangWaves = 36;

        // Level 1: the burrows its creatures come out of, by nest number, and the waves they break open on. Guns at the two
        // entrances do not see either: the first lies past the long road's first gate, the second between the short road's two.
        private const int RimefallLongBurrow = 2;
        private const int RimefallShortBurrow = 3;
        private const int RimefallLongBurrowOpens = 5;
        private const int RimefallShortBurrowOpens = 11;

        /// <summary>The first flyers come on this wave on every difficulty; the crew says so two waves before (ruling 285).</summary>
        public const int RimefallFirstRaid = 9;

        // C3-H2 (rulings 285 and 287): each level's own walker shares, set so that the expected player wins the difficulty's bound
        // and loses one or two rungs above it. Psycho income outgrew the old shared row most. Steps of 0.1 can move an edge by two
        // rungs on these maps (a road opening late, a boss that rolls through), so each value is measured, not interpolated.
        private static readonly float[] GlasswaterWalkers = { 0.9f, 0.9f, 1.4f, 2.3f };
        private static readonly float[] GulliesWalkers = { 1.2f, 1.2f, 1.9f, 2.3f };
        private static readonly float[] FlatsWalkers = { 1f, 1f, 1.2f, 2.15f };
        private static readonly float[] SplitfangWalkers = { 1f, 1.2f, 1.36f, 2.75f };

        /// <summary>The first raids of levels 2 to 5, the same wave on every difficulty; the crew warns two waves before.</summary>
        public const int GulliesFirstRaid = 9;
        public const int GlasswaterFirstRaid = 9;
        public const int FlatsFirstRaid = 8;
        public const int SplitfangFirstRaid = 9;

        // The last boss of a level is never smaller than the one before it, per difficulty (level 2 stands apart, see its reason).
        // C3-H2 raised the ladder together: Medium 5796 / 5831 / 6537 / 6866 for levels 1, 3, 4 and 5, so level 1's boss lives longer.
        // Level 2's Sandreaver sits on its floor (its toughest walkers), so its Hard share is high only to stay over its Medium one.
        // Level 3's Psycho walkers lift its boss through the floor, and levels 4 and 5 are held above that rung.
        private static readonly float[] RimefallLastBoss = { 1.5f, 3.74f, 3.1f, 1.1f };
        private static readonly float[] RimefallWalkers = { 1.05f, 1.05f, 1.4f, 2f };
        private static readonly float[] GulliesLastBoss = { 1f, 1f, 6.85f, 1f };
        private static readonly float[] GlasswaterLastBoss = { 1f, 2.85f, 2.36f, 1f };
        private static readonly float[] FlatsLastBoss = { 1.57f, 2.85f, 2.35f, 5.35f };
        private static readonly float[] SplitfangLastBoss = { 1.43f, 2.7f, 2.25f, 4.9f };

        // Level 5: the west road ends at the base walking north, so the east road comes down on it from the north.
        private static readonly Cell[] SplitfangWest =
        {
            new Cell(0, 23), new Cell(16, 23), new Cell(16, 16), new Cell(3, 16), new Cell(3, 9), new Cell(14, 9), new Cell(14, 2),
            new Cell(21, 2), new Cell(21, 11),
        };

        private static CampaignLevelSpec[] North01To05 => new[]
        {
            new CampaignLevelSpec
            {
                Key = "C3_01", Name = "Rimefall Landing", Area = "Rimefall shore",
                Briefing = "Cold enough to crack steel. Two roads come round a frozen lake and meet close to the base. The creatures are the ones we know, and ORA says they are angrier here.",
                Tint = "Snow",
                Layout = new LayoutSpec
                {
                    // Written with the base in the east and mirrored: the long road goes over and round the lake, the short
                    // one winds along the south shore; they meet two cells before the base road's end.
                    Key = "C3_01", Template = RoadTemplate.LateJoin, Seed = 301, Width = 44, Height = 24, Legs = 3, Gates = 4, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 13), new Cell(5, 13), new Cell(5, 21), new Cell(22, 21), new Cell(22, 12), new Cell(31, 12),
                            new Cell(31, 19), new Cell(37, 19), new Cell(37, 10), new Cell(43, 10),
                        },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(5, 2), new Cell(5, 7), new Cell(15, 7), new Cell(15, 2), new Cell(40, 2), new Cell(40, 10) },
                        MainGateShares = new[] { 0.447, 0.6 },
                        SecondGateShares = new[] { 0.45, 0.6 },
                        Liquids = new[] { new LiquidRect("Ice", new Cell(9, 11), new Cell(17, 17)) },
                        SecondLine = new[] { new Cell(33, 13), new Cell(34, 15), new Cell(35, 6), new Cell(37, 7) },
                        Nests = new[] { new Cell(13, 14) },
                        NorthAirVia = new[] { new Cell(24, 18), new Cell(41, 20) },
                        SouthAirVia = new[] { new Cell(22, 4), new Cell(41, 1) },
                        ApproachFlats = string.Empty, MinGateGroups = 2, Flip = true,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Ice", 1) },
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(24, 15), "Ice", RimefallLongBurrowOpens), new LayoutSinkhole(new Cell(24, 6), "Ice", RimefallShortBurrowOpens) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_01", Waves = RimefallWaves, SplitFronts = true, FrontGround = new[] { 46f, 35f }, AirRouteFronts = new[] { 0, 1 },
                    Budget = 20f, FinalBudget = 245f,
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.36f, pack: 8), Join("Prowler", 2, 1.9f, 0.9f, pack: 4), Join("Cragback", 3, 1.5f, 2f, pack: 2),
                        Join("Skitter", 4, 0.6f, LooseRunners, loose: true), Join("Slagstrider", 6, 1.2f, 1f), Join("Frostbat", 7, 1.3f, 1.3f, Nest, 8f, nest: 1),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { RimefallFirstRaid, 19, 22, 14, 26 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = 1,
                    Rhythm = "PPRPHP" + "PRPPHP" + "RPPPHP" + "PRPPHP" + "RPPP",
                    Bosses = new[] { Boss(RimefallWaves, "PackAlpha", 0, new[] { BossRoute.SecondRoad }), Boss(15, "BroodMother", Hard) },
                    WalkerShare = RimefallWalkers, LastBossShare = RimefallLastBoss, AuthoredShare = AuthoredEscortShare, EarlyBossShare = DraftEarlyBoss,
                    // The lake lets them out: bats through the ice, twice. The other waves come up past the guns at the entrances.
                    Surprises = new[]
                    {
                        Surprise(RimefallLongBurrowOpens, FromNest(RimefallLongBurrow, "Skitter", 6, interval: 0.5f, delay: 5f)),
                        Surprise(8, FromNest(RimefallLongBurrow, "Prowler", 3, interval: 1f, delay: 6f)),
                        Surprise(RimefallShortBurrowOpens, FromNest(RimefallShortBurrow, "Skitter", 8, interval: 0.5f, delay: 5f)),
                        Surprise(12, FromNest(1, "Frostbat", 5, interval: 0.6f, delay: 5f)),
                        Surprise(14, FromNest(RimefallLongBurrow, "Prowler", 3, interval: 1f, delay: 5f)),
                        Surprise(17, FromNest(RimefallShortBurrow, "Prowler", 3, interval: 1f, delay: 6f)),
                        Surprise(20, FromNest(RimefallLongBurrow, "Skitter", 8, interval: 0.4f, delay: 5f), FromNest(RimefallShortBurrow, "Skitter", 6, interval: 0.4f, delay: 10f)),
                        Surprise(22, FromNest(RimefallLongBurrow, "Roller", 3, interval: 1.5f, delay: 6f)),
                        Surprise(24, FromNest(1, "Frostbat", 10, interval: 0.5f, delay: 5f)),
                        Surprise(26, FromNest(RimefallShortBurrow, "Prowler", 3, interval: 0.9f, delay: 6f), FromNest(RimefallLongBurrow, "Roller", 3, interval: 1.5f, delay: 10f)),
                    },
                },
                Look = Dressed("C3_01", NorthLook("C3_01", new Cell(27, 15))),
                Story = NorthStory("C3_01"),
                Money = NorthMoney, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_02", Name = "Hoarfrost Gullies", Area = "Hoarfrost gullies",
                Briefing = "One road, up and down through gullies of old snow. The ledges between them see two legs at once. The snow behind our first gates is hollow, and something in it is digging.",
                Tint = "Snow",
                Layout = new LayoutSpec
                {
                    // One road in three deep gullies of unequal depth; a ledge between each pair of legs; two burrows
                    // open behind the first gates.
                    Key = "C3_02", Template = RoadTemplate.Hook, Seed = 302, Width = 44, Height = 24, Legs = 5, Gates = 4, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 20), new Cell(6, 20), new Cell(6, 3), new Cell(15, 3), new Cell(15, 20), new Cell(25, 20),
                            new Cell(25, 7), new Cell(35, 7), new Cell(35, 17), new Cell(43, 17),
                        },
                        MainGateShares = new[] { 0.36, 0.46, 0.64, 0.75 },
                        Terraces = new[] { new Cell(10, 8), new Cell(12, 14), new Cell(19, 10), new Cell(22, 15) },
                        SecondLine = new[] { new Cell(39, 11), new Cell(40, 13), new Cell(30, 18), new Cell(31, 19), new Cell(38, 13), new Cell(38, 21) },
                        Nests = new[] { new Cell(2, 9) },
                        ApproachFlats = string.Empty, MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Ice", 1) },
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(20, 3), "Ice", 10), new LayoutSinkhole(new Cell(29, 14), "Ice", 18) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_02", Waves = GulliesWaves,
                    Budget = 15f, FinalBudget = 250f,
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.36f, pack: 8), Join(ProjectGenerator.SiftjawId, 4, 2f, 1f),
                        // rTUN: Prowler packs did most of the base damage of the lost Medium run: smaller and fewer on Easy and Medium.
                        Join("Prowler", 2, 0.9f, 0.9f, pack: 4, maxDifficulty: Medium), Join("Prowler", 2, 1.8f, 0.9f, pack: 5, minDifficulty: Hard),
                        Join("Skitter", 3, 0.8f, LooseRunners, loose: true), Join("Roller", 6, 1.2f, 1.5f), Join("Cragback", 8, 1.3f, 2f), Join("Frostbat", 9, 1.1f, 1.3f, Nest, 8f, nest: 1),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { GulliesFirstRaid, 20, 27, 14, 24 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = 1,
                    Rhythm = "PPRPHP" + "PRPPHP" + "RPPPHP" + "PPRPHP" + "PRPPPP",
                    Bosses = new[] { Boss(GulliesWaves, "Sandreaver"), Boss(16, "PackAlpha", Hard) },
                    // Thick ice armour, for the first time: the same two on every difficulty.
                    Teasers = new[] { Teaser(ProjectGenerator.ShardbackId, 26, 2) },
                    WalkerShare = GulliesWalkers, LastBossShare = GulliesLastBoss, EarlyBossShare = DraftEarlyBoss,
                    Surprises = new[]
                    {
                        Surprise(11, FromNest(2, "Prowler", 3, interval: 1f, delay: 6f)),
                        // rTUN: Easy and Medium, fewer diggers out of the burrows (first entry that applies wins).
                        Surprise(13, 0, Medium, FromNest(2, ProjectGenerator.SiftjawId, 2, interval: 1f, delay: 5f)),
                        Surprise(21, 0, Medium, FromNest(3, ProjectGenerator.SiftjawId, 3, interval: 1f, delay: 5f)),
                        Surprise(28, 0, Medium, FromNest(2, ProjectGenerator.SiftjawId, 2, interval: 1f, delay: 4f), FromNest(3, ProjectGenerator.SiftjawId, 2, interval: 1f, delay: 8f)),
                        Surprise(13, FromNest(2, ProjectGenerator.SiftjawId, 4, interval: 1f, delay: 5f)),
                        Surprise(16, FromNest(2, "Skitter", 8, interval: 0.4f, delay: 5f)),
                        Surprise(19, FromNest(3, "Prowler", 3, interval: 1f, delay: 6f)),
                        Surprise(21, FromNest(3, ProjectGenerator.SiftjawId, 5, interval: 1f, delay: 5f)),
                        Surprise(24, FromNest(2, "Skitter", 8, interval: 0.4f, delay: 5f), FromNest(3, "Prowler", 3, interval: 1f, delay: 9f)),
                        Surprise(28, FromNest(2, ProjectGenerator.SiftjawId, 4, interval: 1f, delay: 4f), FromNest(3, ProjectGenerator.SiftjawId, 4, interval: 1f, delay: 8f)),
                    },
                },
                LastBossRaisedOnPurpose = true,
                LastBossRaisedReason = "One road and the toughest diggers of the batch: the Sandreaver stands well over them, or it is just another digger.",
                Look = Dressed("C3_02", NorthLook("C3_02", new Cell(30, 11))),
                RewardRecipe = NorthRecipeOf("C3_02").Id, Source = NorthRecipeOf("C3_02").Source, Credit = NorthRecipeOf("C3_02").Credit,
                RewardStory = NorthRecipeOf("C3_02").RewardStory,
                Story = NorthStory("C3_02"),
                Money = NorthMoney + CrystalMoneyStep, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_03", Name = "Glasswater", Area = "Glasswater sound",
                Briefing = "A sound frozen clear as glass, with floes thick enough to build on and nothing between them. Two ice roads. The armoured ones walk here. Dr. Voss wants a Cryo Turret next to a Railgun.",
                Tint = "Ice",
                Layout = new LayoutSpec
                {
                    // Floes in clear ice: the long road crosses the sound twice, the other follows the north rim and drops.
                    Key = "C3_03", Template = RoadTemplate.LateJoin, Seed = 303, Width = 44, Height = 26, Legs = 5, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 3), new Cell(13, 3), new Cell(13, 10), new Cell(3, 10), new Cell(3, 15), new Cell(22, 15),
                            new Cell(22, 5), new Cell(32, 5), new Cell(32, 12), new Cell(43, 12),
                        },
                        SecondRoad = new[] { new Cell(0, 23), new Cell(30, 23), new Cell(30, 18), new Cell(40, 18), new Cell(40, 12) },
                        MainGateShares = new[] { 0.46, 0.75 },
                        SecondGateShares = new[] { 0.37, 0.5 },
                        Islands = new[]
                        {
                            new Cell(6, 12), new Cell(11, 13), new Cell(8, 17), new Cell(15, 18), new Cell(16, 9), new Cell(19, 13),
                            new Cell(25, 8), new Cell(29, 13), new Cell(24, 1), new Cell(30, 3), new Cell(16, 3), new Cell(19, 6),
                            new Cell(14, 20), new Cell(20, 21), new Cell(22, 20), new Cell(27, 21), new Cell(14, 25), new Cell(28, 25),
                        },
                        IslandLiquid = "Ice",
                        SecondLine = new[] { new Cell(35, 14), new Cell(37, 15), new Cell(36, 8), new Cell(37, 9) },
                        Nests = new[] { new Cell(7, 7) },
                        NorthAirVia = new[] { new Cell(27, 24), new Cell(41, 22) },
                        SouthAirVia = new[] { new Cell(13, 12), new Cell(27, 6), new Cell(41, 3) },
                        ApproachFlats = string.Empty,
                    },
                    Nests = new[] { new NestCount("Ice", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_03", Waves = GlasswaterWaves, SplitFronts = true, FrontGround = new[] { 39f, 29f }, AirRouteFronts = new[] { 1, 0 },
                    Budget = 15f, FinalBudget = 255f,
                    Troops = new[]
                    {
                        Join("Skitter", 1, 1f, 0.36f, pack: 8), Join(ProjectGenerator.ShardbackId, 3, 6f, 2.4f), Join("Prowler", 2, 1f, 0.9f, pack: 5),
                        Join("Skitter", 4, 0.6f, LooseRunners, loose: true), Join("Frostbat", 8, 1.2f, 1.3f, Nest, 8f, nest: 1),
                        // rTUN: Rollers did 90 % of the lost Medium run's base damage and lighter walkers did not move it: fewer on Easy and Medium.
                        Join("Roller", 7, 0.6f, 1.5f, maxDifficulty: Medium), Join("Roller", 7, 1.1f, 1.5f, minDifficulty: Hard),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { GlasswaterFirstRaid, 20, 27, 14, 25 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = 1,
                    Rhythm = "PPRPHP" + "PRPPHP" + "RPPPHP" + "PRPPHP" + "PPRPHP" + "PP",
                    Bosses = new[] { Boss(GlasswaterWaves, "CrystalWarlord"), Boss(16, "RollerKing", Hard) },
                    WalkerShare = GlasswaterWalkers, LastBossShare = GlasswaterLastBoss, EarlyBossShare = DraftEarlyBoss,
                },
                Look = Dressed("C3_03", NorthLook("C3_03", new Cell(38, 4))),
                Story = NorthStory("C3_03"),
                Money = NorthMoney + CrystalMoneyStep * 2, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_04", Name = "Howling Flats", Area = "Howling flats",
                Briefing = "Two roads over an open snow plain, and a bay to the north that has not frozen yet. It will. When the ice holds, they come over it as well. You will hear the wind drop first.",
                Tint = "Snow",
                Layout = new LayoutSpec
                {
                    // Three roads into one base road: the middle one over a hummock, the south track, and the bay along the
                    // north edge, closed until the ice carries.
                    Key = "C3_04", Template = RoadTemplate.LateJoin, Seed = 304, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 15), new Cell(5, 15), new Cell(5, 9), new Cell(13, 9), new Cell(13, 16), new Cell(21, 16), new Cell(21, 9), new Cell(27, 9), new Cell(27, 16), new Cell(32, 16), new Cell(32, 11), new Cell(43, 11),
                        },
                        SecondRoad = new[] { new Cell(0, 1), new Cell(40, 1), new Cell(40, 11) },
                        ThirdRoad = new[] { new Cell(0, 24), new Cell(36, 24), new Cell(36, 11) },
                        MainGateShares = new[] { 0.4, 0.66 },
                        SecondGateShares = new[] { 0.5 },
                        ThirdGateShares = new[] { 0.38, 0.58 },
                        Liquids = new[] { new LiquidRect("Ice", new Cell(8, 13), new Cell(11, 18)) },
                        SecondLine = new[] { new Cell(36, 14), new Cell(37, 15), new Cell(37, 7), new Cell(37, 8) },
                        Nests = new[] { new Cell(9, 15) },
                        ApproachFlats = string.Empty, MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Ice", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_04", Waves = FlatsWaves, SplitFronts = true, ExtraRoads = new[] { LayoutChecks.ThirdRoadPath }, FrontGround = new[] { 49f, 17f, 32f },
                    Budget = 16f, FinalBudget = 260f,
                    Troops = new[]
                    {
                        Join("Skitter", 1, 1.2f, 0.34f, pack: 8), Join("Prowler", 2, 1f, 0.9f, pack: 5), Join("Cragback", 3, 0.6f, 2f),
                        Join("Skitter", 4, 0.6f, LooseRunners, loose: true), Join(ProjectGenerator.ShardbackId, 6, 5f, 2.4f), Join("Frostbat", 9, 1f, 1.8f, Nest, 8f, nest: 1),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { FlatsFirstRaid, 21, 28, 12, 26 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = 1,
                    Rhythm = "PPRPHP" + "PRPPHP" + "RPPPPH" + "PRPPHP" + "PPRPHP" + "RPPP",
                    RoadPlan = FlatsRoads(),
                    Bosses = new[] { Boss(FlatsWaves, "BroodMother"), Boss(17, "CrystalWarlord", Hard) },
                    Teasers = new[] { Teaser(ProjectGenerator.ShiverlingId, 31, 24) },
                    WalkerShare = FlatsWalkers, LastBossShare = FlatsLastBoss, EarlyBossShare = DraftEarlyBoss,
                },
                Routes = new[] { new RouteScheduleSpec { Road = 2, OpensAtWave = new[] { FlatsFreeze }, WarnWaves = FlatsFreeze, CountdownWaves = 3, Colour = "#9FE4FF" } },
                Look = Dressed("C3_04", NorthLook("C3_04", new Cell(5, 19))),
                RewardRecipe = NorthRecipeOf("C3_04").Id, Source = NorthRecipeOf("C3_04").Source, Credit = NorthRecipeOf("C3_04").Credit,
                RewardStory = NorthRecipeOf("C3_04").RewardStory,
                Story = NorthStory("C3_04"),
                Money = NorthMoney + CrystalMoneyStep * 3, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_05", Name = "Splitfang Col", Area = "Splitfang col",
                Briefing = "A col between two peaks, and the base in the middle of it. One road climbs to us from the south, one drops on us from the north. The small ones come in hundreds now. Build something that jumps.",
                Tint = "Stone",
                Layout = new LayoutSpec
                {
                    // The base in the middle with its doors south and north; the east road is the west road turned half round it.
                    Key = "C3_05", Template = RoadTemplate.LateJoin, Seed = 305, Width = 44, Height = 26, Legs = 5, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = SplitfangWest,
                        SecondRoad = SplitBaseRoad(SplitfangWest, 2, new Cell(43, 3), new Cell(27, 3), new Cell(27, 8), new Cell(40, 8), new Cell(40, 15),
                            new Cell(29, 15), new Cell(29, 22), new Cell(22, 22)),
                        SplitBase = true,
                        MainGateShares = new[] { 0.4, 0.62 },
                        SecondGateShares = new[] { 0.4, 0.62 },
                        SecondLine = new[] { new Cell(16, 5), new Cell(17, 7), new Cell(24, 4), new Cell(25, 6), new Cell(25, 17), new Cell(27, 19), new Cell(18, 18), new Cell(19, 20) },
                        NorthAirVia = new[] { new Cell(1, 13) },
                        SouthAirVia = new[] { new Cell(42, 12) },
                        ApproachFlats = string.Empty,
                    },
                    Terrain = new[] { new TerrainShare(LayoutTerrain.RaisedName, 0.03f) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_05", Waves = SplitfangWaves, SplitFronts = true, FrontGround = new[] { 63f, 59f }, AirRouteFronts = new[] { 0, 1 },
                    Budget = 16f, FinalBudget = 265f,
                    Troops = new[]
                    {
                        Join(ProjectGenerator.ShiverlingId, 1, 6f, 0.2f, pack: 10), Join("Prowler", 2, 1f, 0.9f, pack: 5), Join(ProjectGenerator.ShardbackId, 4, 4f, 2.4f),
                        Join("Skitter", 3, 0.6f, LooseRunners, loose: true), Join(ProjectGenerator.SiftjawId, 7, 1f, 1f), Join("Cragback", 9, 0.6f, 2f),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { SplitfangFirstRaid, 21, 27, 14, 33 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = 1,
                    Rhythm = "PPRPHP" + "PRPPHP" + "RPPPHP" + "PRPPHP" + "RPPPHP" + "RPPPPP",
                    Bosses = new[] { Boss(SplitfangWaves, "RollerKing"), Boss(18, "PackAlpha", Hard, new[] { BossRoute.SecondRoad }) },
                    WalkerShare = SplitfangWalkers, LastBossShare = SplitfangLastBoss, EarlyBossShare = DraftEarlyBoss,
                },
                Look = Dressed("C3_05", NorthLook("C3_05", new Cell(4, 3))),
                RewardHeroPerk = ProjectGenerator.ArmorPiercingId, Source = "StolenAlienTech", Credit = "Penetrator tips by Dr. Voss",
                RewardStory = "Nothing in the lab was hard enough, so Dr. Voss cut the new tips out of a Shardback's own plate. Spencer's pistol goes into armour now.",
                Story = NorthStory("C3_05"),
                Money = NorthMoney + CrystalMoneyStep * 4, StartEnergy = FirstDroneByWaveThree,
            },
        };

        // The bay is closed until the freeze: the waves before it share the two snow roads, one at a time or both; after it
        // the script names the roads of every wave, so all three are walked and never more than two on a plain wave.
        private static RoadSpec[] FlatsRoads()
        {
            MainRoads[] turns = { MainRoads.First | MainRoads.Third, MainRoads.Both, MainRoads.Third, MainRoads.Second | MainRoads.Third, MainRoads.First };
            var plan = new RoadSpec[FlatsWaves];
            for (int wave = 1; wave <= FlatsWaves; wave++)
            {
                MainRoads roads = wave < FlatsFreeze ? (wave % 3 == 1 ? MainRoads.First : wave % 3 == 2 ? MainRoads.Second : MainRoads.Both)
                    : wave == FlatsFreeze ? MainRoads.Third : wave == FlatsWaves ? MainRoads.All : turns[(wave - FlatsFreeze) % turns.Length];
                plan[wave - 1] = OnRoads(wave, roads);
            }

            return plan;
        }
    }
}

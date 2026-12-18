using Game.Balance;
using Game.Levels;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Northern Crown, levels 16 to 19 (draft C3-P4; PLAN_C3 section 2). Level 16 is a stair of frozen locks round a base in
    /// the middle whose third road opens when the middle lock drains, level 17 a long night on three long roads, level 18 a
    /// stair of terraces up to a base with two doors, level 19 the second base with three doors, its road plan turning every
    /// few waves. The finale, level 20, has a file of its own (LevelSpecs.North.20.cs).
    /// </summary>
    public static partial class LevelSpecs
    {
        public const int LocksWaves = 44;
        public const int LocksUpperThaw = 12;
        public const int LocksMiddleDrains = 22;
        public const int LocksLowerThaw = 32;
        public const int LocksGlazeFrom = 6;
        public const int LongNightWaves = 50;
        public const int LongNightDarkFrom = 31;
        public const int LongNightDarkTo = 34;
        public const int LongNightFirstBurrow = 15;
        public const int LongNightSecondBurrow = 27;
        public const int CrownStairWaves = 52;
        public const int CrownStairFirstLanding = 14;
        public const int CrownStairSecondLanding = 30;
        public const int ThreeGatesWaves = 54;
        public const int ThreeGatesAllDoors = 19;
        public const int ThreeGatesLakeWave = 40;
        public const int ThreeGatesFirstBurrow = 12;
        public const int ThreeGatesSecondBurrow = 33;

        // The first flyers of each level: the air warning plays two waves before (C3-H4's rule).
        public const int LocksFirstRaid = 8;
        public const int LongNightFirstRaid = 7;
        public const int CrownStairFirstRaid = 8;
        public const int ThreeGatesFirstRaid = 9;

        // rF9: on the split bases (16, 18, 19) a flyer reaches a door without passing a gate, and one that lives hits the base
        // again and again (the planner's runs lost 60-80 base hits a wave to two or three single Skyrays). There the plain waves
        // carry no stray flyers on Easy and Medium; the raids stay, and Hard and Psycho keep their sprinkle.
        public const int SplitBaseSprinkleFrom = 2;

        // rC3T: the Glazeback's weight in the troops of 16, 17, 19 and 20 (was 1.8 to 2). Ice-family glass takes a blast at a
        // quarter and needs cold and fire together; at weight 2 it was a quarter of the walkers' health on 16 and 19 and did
        // 75-90 % of the base damage in every lost Medium run even at 0.6 of the walkers. The nest surprises keep theirs.
        public const float GlazeWeight = 1f;

        // rC3T: on Easy and Medium the troops carry glass at under half that weight. At weight 1 the Glazeback still did 56-98 %
        // of the base damage in the Medium runs of 16, 19 and 20 (the expected player builds blast guns first); Hard and Psycho keep 1.
        public const float GlazeLightWeight = 0.4f;

        // ---- HEALTH, one line per level (as LevelSpecs.North.11_15.cs) ------------------------------------------------
        // Walkers, last boss, early boss; Easy to Psycho. The scalar is the level's line in Tools/PlayTest/wave_tuning.txt
        // (rC3P4/specs/wave_tuning_16_20.txt). Walkers start from C3-H4's measured shares (Medium 1.0 to 2.8 on 11-15) and
        // are a draft: the import round measures them, as C3-H4 did for 11-15.
        // rC3T: walkers calibrated on the pressure judge (HumanPlans, expected player, x1.0; Average on Easy and Medium,
        // Skilled on Hard and Psycho, first sky gun within reach of where the flyers strike the base). The draft lost every
        // Medium cell there; the shares below brought each cell nearest its band over two seeds (rC3T/REPORT.md), with
        // Easy kept at or under Medium. 19 Medium still falls at its last wave (the Hive Queen's) there.
        private static readonly HealthSlot LocksHealth = new HealthSlot(new[] { 1.05f, 1.3f, 2.0f, 3.1f }, 1.61f, 2.71f, 2.27f, 3.27f);
        private static readonly HealthSlot LongNightHealth = new HealthSlot(new[] { 1.15f, 1.2f, 1.71f, 2.9f }, 1.6f, 2.68f, 2.25f, 3.24f);
        private static readonly HealthSlot CrownStairHealth = new HealthSlot(new[] { 1.5f, 1.7f, 2.1f, 3.6f }, 1.58f, 2.66f, 2.23f, 3.21f);
        private static readonly HealthSlot ThreeGatesHealth = new HealthSlot(new[] { 1.1f, 1.1f, 1.8f, 3.1f }, 1.6f, 2.69f, 2.25f, 3.25f);

        // Level 19 holds three doors, as 14 does: more bodies on Medium and Hard, as C3-H4 found for 14.
        private const float ThreeGatesMediumCrowd = 1.2f;
        private const float ThreeGatesHardCrowd = 1.3f;

        // Long Night's raids: Skyrays out of the dark on three roads, a touch larger than Relay Nine's.
        private static readonly float[] NightRaids = { 1.1f, 1.7f, 1.5f, 1.4f };

        /// <summary>Crown Stair's flocks: lighter than Flockfall's (FlockRaids), the first one comes on wave 8 (draft C3-P4, planner).</summary>
        private static readonly float[] StairRaids = { 1f, 1.4f, 1.3f, 1.2f };

        /// <summary>
        /// Three Gates' rays: lighter than Broken Ring's (RingRaids); the first one on wave 9 felled every plan (draft C3-P4).
        /// rC3T: Medium down to Easy's 1.1 and Hard to 0.9; with three doors a ray that lives strikes a door no sky gun by the others
        /// reaches, and Skyrays did half the base damage of every lost Medium and Hard run.
        /// </summary>
        private static readonly float[] GateRaids = { 1.1f, 1.1f, 0.9f, 1.4f };

        // Level 16: the west road winds through the south-west and comes in at the west door; the lock road joins its last leg.
        private static readonly Cell[] LocksWest =
        {
            new Cell(0, 24), new Cell(18, 24), new Cell(18, 18), new Cell(3, 18), new Cell(3, 13), new Cell(21, 13),
        };

        // Level 18: the west road climbs the south-west stair in two flights and comes in at the west door.
        private static readonly Cell[] StairWest =
        {
            new Cell(0, 1), new Cell(18, 1), new Cell(18, 6), new Cell(3, 6), new Cell(3, 13), new Cell(21, 13),
        };

        // Level 19: the west road climbs the west side, crosses the north-west and comes in at the west door.
        private static readonly Cell[] GatesWest =
        {
            new Cell(0, 1), new Cell(8, 1), new Cell(8, 6), new Cell(4, 6), new Cell(4, 23), new Cell(17, 23), new Cell(17, 18), new Cell(10, 18), new Cell(10, 13), new Cell(21, 13),
        };

        private static CampaignLevelSpec[] North16To19 => new[]
        {
            new CampaignLevelSpec
            {
                Key = "C3_16", Name = "Meltwater Locks", Area = "Meltwater locks",
                Briefing = "Three frozen basins step down to our base, and the ice in them is going soft. Two roads come down to its doors. When the middle basin drains, its bed is a road as well. The glass-skinned ones are here too: bring cold and fire together.",
                Tint = "Ice",
                Layout = new LayoutSpec
                {
                    Key = "C3_16", Template = RoadTemplate.LateJoin, Seed = 316, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = LocksWest,
                        SecondRoad = SplitBaseRoad(LocksWest, 2, new Cell(43, 23), new Cell(26, 23), new Cell(26, 18), new Cell(39, 18), new Cell(39, 3), new Cell(29, 3), new Cell(29, 12)),
                        // The lock road: in from the west along the bed of the lower lock and up to the west door's last leg.
                        ThirdRoad = new[] { new Cell(0, 9), new Cell(7, 9), new Cell(7, 2), new Cell(16, 2), new Cell(16, 13) },
                        SplitBase = true,
                        MainGateShares = new[] { 0.47, 0.56 },
                        SecondGateShares = new[] { 0.4, 0.62 },
                        ThirdGateShares = new[] { 0.46 },
                        // The upper lock inside the west road's loop, the middle lock inside the east road's, the lower lock in the lock road's bend.
                        Liquids = new[] { new LiquidRect("Ice", new Cell(2, 20), new Cell(8, 21)), new LiquidRect("Ice", new Cell(32, 7), new Cell(36, 14)), new LiquidRect("Ice", new Cell(1, 2), new Cell(4, 5)) },
                        SecondLine = new[] { new Cell(13, 10), new Cell(15, 11), new Cell(18, 6), new Cell(19, 8), new Cell(25, 9), new Cell(28, 11) },
                        ApproachFlats = string.Empty, MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(10, 20), "Ice", LocksUpperThaw), new LayoutSinkhole(new Cell(21, 21), "Ice", LocksLowerThaw) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_16", Waves = LocksWaves, SplitFronts = true, ExtraRoads = new[] { LayoutChecks.ThirdRoadPath }, FrontGround = new[] { 30f, 56f, 23f },
                    Budget = 26f, FinalBudget = 380f,
                    Troops = new[]
                    {
                        // Huddles and packs at the doors, the plate from wave 4; Glazebacks from wave 6, one or two at a time, so the
                        // Cryo and the Lava Ball are learnt on a few before they matter. Weavers from the first thaw, rollers after the drain.
                        Join("Prowler", 1, 2f, 0.9f, pack: 5, lastWave: 30), Join(ProjectGenerator.ShiverlingId, 2, 3.5f, 0.2f, pack: 8),
                        Join(ProjectGenerator.ShardbackId, 4, 4f, 2.4f, pack: 2, lastWave: LocksMiddleDrains), Join(ProjectGenerator.GlazebackId, LocksGlazeFrom, GlazeWeight, 2.6f, minDifficulty: Hard, pack: 1), Join(ProjectGenerator.GlazebackId, LocksGlazeFrom, GlazeLightWeight, 2.6f, maxDifficulty: Medium, pack: 1),
                        Join(ProjectGenerator.HoarweaverId, LocksUpperThaw + 2, 2f, 1.6f, pack: 2), Join("Roller", LocksMiddleDrains + 3, 2f, 0.9f, pack: 4),
                        Join(ProjectGenerator.SiftjawId, LocksLowerThaw, 2f, 1f, pack: 2),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { LocksFirstRaid, 18, 28, 14, 36 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = SplitBaseSprinkleFrom, AirRaidScale = HeavyRaids,
                    Rhythm = "PPRPHP" + "PPRPHP" + "PPPPHP" + "PPRPHP" + "PPPPHP" + "PPRPHP" + "PRPPHP" + "PP",
                    RoadPlan = LocksRoads(),
                    Bosses = new[] { Boss(LocksWaves, "RollerKing"), Boss(LocksMiddleDrains + 1, "CrystalWarlord", Hard, new[] { BossRoute.ThirdRoad }) },
                    // The upper lock thaws first and lets diggers out behind the west road's first gate; when the middle lock
                    // drains, Glazebacks walk out of it; the lower lock opens between the two south legs.
                    Surprises = new[]
                    {
                        Surprise(LocksUpperThaw, FromNest(1, ProjectGenerator.SiftjawId, 5, interval: 0.9f, delay: 4f)),
                        Surprise(LocksMiddleDrains + 4, FromNest(1, ProjectGenerator.GlazebackId, 3, interval: 2f, delay: 4f)),
                        Surprise(LocksLowerThaw, FromNest(2, ProjectGenerator.HoarweaverId, 4, interval: 0.9f, delay: 4f)),
                        Surprise(39, FromNest(1, "Roller", 6, interval: 0.8f, delay: 4f), FromNest(2, ProjectGenerator.GlazebackId, 3, interval: 2f, delay: 8f)),
                    },
                    WalkerShare = LocksHealth.Walkers, LastBossShare = LocksHealth.LastBoss, EarlyBossShare = LocksHealth.EarlyBoss,
                },
                // The middle lock drains: its bed becomes the third road (no road closes, so nothing built is lost).
                Routes = new[] { new RouteScheduleSpec { Road = 2, OpensAtWave = new[] { LocksMiddleDrains }, WarnWaves = 3, CountdownWaves = 3, Colour = "#7FE0D2" } },
                Events = new[] { LevelEvent.Quake(LocksUpperThaw, 0.35f), LevelEvent.Quake(LocksMiddleDrains, 0.5f), LevelEvent.Quake(LocksLowerThaw, 0.35f) },
                Look = Dressed("C3_16", NorthLook("C3_16", new Cell(25, 4))),
                Story = NorthStory("C3_16"),
                Money = NorthMoney + CrystalMoneyStep * 15, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_17", Name = "Long Night", Area = "Long night",
                Briefing = "The sun does not come up here for weeks. Three long roads run through the dark to our base on the east rim, and only the road itself is lit. Something on the hill watches all night. In the darkest hours we will not see what comes.",
                Tint = "Ice",
                Layout = new LayoutSpec
                {
                    Key = "C3_17", Template = RoadTemplate.LateJoin, Seed = 317, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 24), new Cell(14, 24), new Cell(14, 19), new Cell(6, 19), new Cell(6, 14), new Cell(20, 14), new Cell(20, 22), new Cell(30, 22), new Cell(30, 16), new Cell(43, 16),
                        },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(16, 2), new Cell(16, 6), new Cell(26, 6), new Cell(26, 2), new Cell(38, 2), new Cell(38, 16) },
                        // The lit road: straight through the middle of the night, from the west edge to the last leg.
                        ThirdRoad = new[] { new Cell(0, 6), new Cell(10, 6), new Cell(10, 10), new Cell(34, 10), new Cell(34, 16) },
                        MainGateShares = new[] { 0.45, 0.62 },
                        SecondGateShares = new[] { 0.42, 0.66 },
                        ThirdGateShares = new[] { 0.45 },
                        // rRED: the south pocket stands within a gun's reach of the stretch from the join to the base (Round88lTests: 8
                        // cells there, room for two sky guns); at (32,18)-(34,19) it was a cell out of reach.
                        SecondLine = new[] { new Cell(35, 17), new Cell(36, 19), new Cell(41, 10), new Cell(41, 11) },
                        ApproachFlats = string.Empty, MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Ice", 1) },
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(10, 16), "Ice", LongNightFirstBurrow), new LayoutSinkhole(new Cell(16, 17), "Ice", LongNightSecondBurrow) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_17", Waves = LongNightWaves, SplitFronts = true, ExtraRoads = new[] { LayoutChecks.ThirdRoadPath }, FrontGround = new[] { 63f, 38f, 27f },
                    Budget = 28f, FinalBudget = 400f,
                    Troops = new[]
                    {
                        // The heaviest mix so far: runners and packs in the dusk, plate and glass from the first hours, fire walkers in the
                        // middle of the night, weavers and huddles behind them, stampedes towards morning.
                        Join("Skitter", 1, 1f, LooseRunners, loose: true, lastWave: 20), Join("Prowler", 1, 2f, 0.9f, pack: 5, lastWave: 26),
                        Join(ProjectGenerator.ShardbackId, 3, 4.5f, 2.4f, pack: 2), Join(ProjectGenerator.GlazebackId, 9, GlazeWeight, 2.6f, minDifficulty: Hard, pack: 1), Join(ProjectGenerator.GlazebackId, 9, GlazeLightWeight, 2.6f, maxDifficulty: Medium, pack: 1),
                        Join("Slagstrider", 12, 2.4f, 1.1f, pack: 3, lastWave: 32), Join(ProjectGenerator.HoarweaverId, 17, 2f, 1.6f, pack: 2),
                        Join(ProjectGenerator.ShiverlingId, 21, 3.5f, 0.2f, pack: 10), Join("Roller", 33, 2.4f, 0.9f, pack: 5),
                        Join("Frostbat", 10, 1.2f, DenseFlock, Nest, 5f, pack: 5, nest: 1, lastWave: 44),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { LongNightFirstRaid, 16, 25, 38, 13, 45 }, AirWavesPerDifficulty = new[] { 3, 4, 5, 6 }, AirSprinkleFrom = 1, AirRaidScale = NightRaids,
                    Rhythm = "PPRPHP" + "PPRPHP" + "PPPPHP" + "PRPPHP" + "PPPPHP" + "PRPPHP" + "PPPPHP" + "PRPPHP" + "PP",
                    RoadPlan = LongNightRoads(),
                    Bosses = new[] { Boss(LongNightWaves, "StormMatriarch"), Boss(28, "PackAlpha", Hard, new[] { BossRoute.SecondRoad }) },
                    Surprises = new[]
                    {
                        Surprise(LongNightFirstBurrow, FromNest(2, ProjectGenerator.SiftjawId, 6, interval: 0.9f, delay: 4f)),
                        Surprise(LongNightSecondBurrow, FromNest(3, ProjectGenerator.ShardbackId, 4, interval: 2f, delay: 4f)),
                        // In the dark: the preview is blank, and both burrows open on the same wave.
                        Surprise(LongNightDarkFrom + 2, FromNest(2, ProjectGenerator.GlazebackId, 3, interval: 2f, delay: 4f), FromNest(3, "Roller", 6, interval: 0.8f, delay: 8f)),
                        Surprise(42, FromNest(2, ProjectGenerator.HoarweaverId, 4, interval: 0.9f, delay: 4f), FromNest(3, ProjectGenerator.ShardbackId, 4, interval: 2f, delay: 7f)),
                    },
                    WalkerShare = LongNightHealth.Walkers, LastBossShare = LongNightHealth.LastBoss, EarlyBossShare = LongNightHealth.EarlyBoss,
                },
                Events = new[] { LevelEvent.Whiteout(LongNightDarkFrom, LongNightDarkTo, RelaySnowfall, RelayWhiteoutWarning, RelayFogThinned) },
                Look = Dressed("C3_17", NorthLook("C3_17", new Cell(38, 21))),
                Story = NorthStory("C3_17"),
                Money = NorthMoney + CrystalMoneyStep * 16, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_18", Name = "Crown Stair", Area = "Crown stair",
                Briefing = "A stair of old terraces climbs to a ridge, and our base sits on the top step. Guns on the terraces see further. Two of the landings are hollow underneath. From the ridge, the great lake is in sight.",
                Tint = "Stone",
                Layout = new LayoutSpec
                {
                    Key = "C3_18", Template = RoadTemplate.LateJoin, Seed = 318, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = StairWest,
                        // rF9: the mouth sits on row 3, not 2 (the south flight's pod over the corner (43,0) covered a mound on row 2 from the
                        // play camera, LevelValidator.CheckSpawnProps), and the leg back east on row 8, so two build rows stay between them.
                        SecondRoad = SplitBaseRoad(StairWest, 2, new Cell(43, 3), new Cell(26, 3), new Cell(26, 8), new Cell(39, 8), new Cell(39, 23), new Cell(28, 23), new Cell(28, 12)),
                        // The ridge road: in from the west across the top of the stair and down to the west door's last leg.
                        ThirdRoad = new[] { new Cell(0, 18), new Cell(6, 18), new Cell(6, 22), new Cell(22, 22), new Cell(22, 17), new Cell(15, 17), new Cell(15, 13) },
                        SplitBase = true,
                        MainGateShares = new[] { 0.42, 0.55 },
                        SecondGateShares = new[] { 0.36, 0.6 },
                        ThirdGateShares = new[] { 0.36 },
                        // The steps: raised blocks between the legs, each one closer to the base.
                        Plateaus = new[] { new Cell(5, 8), new Cell(7, 10), new Cell(31, 9), new Cell(36, 12), new Cell(32, 17), new Cell(36, 20) },
                        SecondLine = new[] { new Cell(8, 10), new Cell(11, 11), new Cell(29, 13), new Cell(30, 16), new Cell(29, 17), new Cell(30, 20) },
                        ApproachFlats = string.Empty, MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(10, 3), "Ice", CrownStairFirstLanding), new LayoutSinkhole(new Cell(22, 4), "Ice", CrownStairSecondLanding) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_18", Waves = CrownStairWaves, SplitFronts = true, ExtraRoads = new[] { LayoutChecks.ThirdRoadPath }, FrontGround = new[] { 45f, 59f, 20f },
                    Budget = 28f, FinalBudget = 400f,
                    Troops = new[]
                    {
                        // Up the stair: plate and packs, then weavers with huddles; from the second landing on, glass and fire walk the
                        // same roads; the last climb is everything with a stampede on top.
                        Join("Prowler", 1, 2f, 0.9f, pack: 5, lastWave: 23), Join(ProjectGenerator.ShardbackId, 2, 4.5f, 2.4f, pack: 2), Join("Skitter", 3, 1f, 0.34f, pack: 8, lastWave: 20),
                        Join(ProjectGenerator.HoarweaverId, 9, 2.2f, 1.6f, pack: 2), Join(ProjectGenerator.ShiverlingId, 9, 3.5f, 0.2f, pack: 10),
                        Join(ProjectGenerator.GlazebackId, 12, 2f, 2.6f, pack: 1), Join("Cragback", 18, 1.6f, 2f, lastWave: 34), Join("Slagstrider", 24, 2.4f, 1.1f, pack: 3),
                        Join("Roller", 36, 2.2f, 0.9f, pack: 5),
                    },
                    Flyer = "Frostbat", FlyerInterval = DenseFlock, AirWaves = new[] { CrownStairFirstRaid, 19, 28, 40, 13, 46 }, AirWavesPerDifficulty = new[] { 3, 4, 5, 6 }, AirSprinkleFrom = SplitBaseSprinkleFrom, AirRaidScale = StairRaids,
                    Rhythm = "PPRPHP" + "PPRPHP" + "PPPPHP" + "PRPPHP" + "PPPPHP" + "PRPPHP" + "PPPPHP" + "PRPPHP" + "PPPP",
                    RoadPlan = CrownStairRoads(),
                    Bosses = new[] { Boss(CrownStairWaves, ProjectGenerator.HoarMatronId), Boss(26, "Sandreaver", Hard, new[] { BossRoute.ThirdRoad }) },
                    Surprises = new[]
                    {
                        Surprise(CrownStairFirstLanding, FromNest(1, "Roller", 6, interval: 0.8f, delay: 4f)),
                        Surprise(22, FromNest(1, ProjectGenerator.HoarweaverId, 4, interval: 0.9f, delay: 4f)),
                        Surprise(CrownStairSecondLanding, FromNest(2, ProjectGenerator.SiftjawId, 6, interval: 0.9f, delay: 4f)),
                        Surprise(43, FromNest(1, ProjectGenerator.GlazebackId, 3, interval: 2f, delay: 4f), FromNest(2, "Roller", 8, interval: 0.7f, delay: 8f)),
                    },
                    WalkerShare = CrownStairHealth.Walkers, LastBossShare = CrownStairHealth.LastBoss, EarlyBossShare = CrownStairHealth.EarlyBoss,
                },
                Look = Dressed("C3_18", NorthLook("C3_18", new Cell(11, 17))),
                Story = NorthStory("C3_18"),
                Money = NorthMoney + CrystalMoneyStep * 17, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_19", Name = "Three Gates", Area = "Three gates",
                Briefing = "The last camp before the lake: three old gates of stone, and our base between them with a door behind each. Every road gets its turn, and the turns come faster. Whatever the gates were built to keep out, it is close now.",
                Tint = "Stone",
                Layout = new LayoutSpec
                {
                    Key = "C3_19", Template = RoadTemplate.LateJoin, Seed = 319, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = GatesWest,
                        SecondRoad = SplitBaseRoad(GatesWest, 2, new Cell(43, 24), new Cell(24, 24), new Cell(24, 19), new Cell(39, 19), new Cell(39, 12)),
                        // The south road: in from the south-east, it ends beside the base and has its own door (C3-F6).
                        ThirdRoad = new[] { new Cell(43, 4), new Cell(38, 4), new Cell(38, 8), new Cell(28, 8), new Cell(28, 1), new Cell(12, 1), new Cell(12, 7), new Cell(21, 7), new Cell(21, 11) },
                        SplitBase = true,
                        MainGateShares = new[] { 0.38, 0.55 },
                        SecondGateShares = new[] { 0.45 },
                        ThirdGateShares = new[] { 0.36, 0.5 },
                        SecondLine = new[] { new Cell(12, 14), new Cell(15, 17), new Cell(32, 14), new Cell(33, 16), new Cell(14, 3), new Cell(17, 4) },
                        ApproachFlats = string.Empty,
                    },
                    Terrain = new TerrainShare[0],
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(7, 14), "Ice", ThreeGatesFirstBurrow), new LayoutSinkhole(new Cell(2, 19), "Ice", ThreeGatesSecondBurrow) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_19", Waves = ThreeGatesWaves, SplitFronts = true, ExtraRoads = new[] { LayoutChecks.ThirdRoadPath }, FrontGround = new[] { 41f, 20f, 29f },
                    Budget = 26f, FinalBudget = 380f,
                    Troops = new[]
                    {
                        // Everything the continent has, one family at a time on the road that has its turn: packs and runners, then
                        // plate and glass, then huddles behind weavers, fire and stampedes for the last third.
                        Join("Prowler", 1, 2f, 0.9f, pack: 6, lastWave: 29), Join("Skitter", 1, 1.2f, 0.34f, pack: 8, lastWave: 18), Join(ProjectGenerator.ShardbackId, 3, 5f, 2.4f, pack: 2, lastWave: 35),
                        Join(ProjectGenerator.GlazebackId, 10, GlazeWeight, 2.6f, minDifficulty: Hard, pack: 1), Join(ProjectGenerator.GlazebackId, 10, GlazeLightWeight, 2.6f, maxDifficulty: Medium, pack: 1), Join(ProjectGenerator.HoarweaverId, 16, 2f, 1.6f, pack: 2), Join(ProjectGenerator.ShiverlingId, 16, 3.5f, 0.2f, pack: 10),
                        Join("Slagstrider", 30, 2.4f, 1.1f, pack: 3), Join("Roller", 30, 2.6f, 0.8f, pack: 6), Join(ProjectGenerator.SiftjawId, 36, 2f, 1f, pack: 2),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { ThreeGatesFirstRaid, 18, 28, 39, 15, 46 }, AirWavesPerDifficulty = new[] { 3, 4, 5, 6 }, AirSprinkleFrom = SplitBaseSprinkleFrom, AirRaidScale = GateRaids,
                    Rhythm = "PPRPHP" + "PPRPHP" + "PPPPHP" + "PRPPHP" + "PPPPHP" + "PRPPHP" + "PPPPHP" + "PRPPHP" + "PPPPHP",
                    RoadPlan = ThreeGatesRoads(),
                    Crowd = new[] { Crowd(1, ThreeGatesWaves, Medium, Medium, ThreeGatesMediumCrowd), Crowd(1, ThreeGatesWaves, Hard, Hard, ThreeGatesHardCrowd) },
                    Bosses = new[] { Boss(ThreeGatesWaves, "HiveQueen", 0, new[] { BossRoute.ThirdRoad }), Boss(27, ProjectGenerator.FloebreakerId, Hard, new[] { BossRoute.SecondRoad }) },
                    Surprises = new[]
                    {
                        Surprise(ThreeGatesFirstBurrow, FromNest(1, "Roller", 6, interval: 0.8f, delay: 4f)),
                        // rC3T: two glass on Easy and Medium. The three of the nest lived ten waves at the door and broke the base in the
                        // expected player's Medium run (78 % of its base damage); Hard and Psycho keep three.
                        Surprise(ThreeGatesSecondBurrow, 0, Medium, FromNest(2, ProjectGenerator.GlazebackId, 2, interval: 2f, delay: 4f)),
                        Surprise(ThreeGatesSecondBurrow, Hard, Psycho, FromNest(2, ProjectGenerator.GlazebackId, 3, interval: 2f, delay: 4f)),
                        // rC3T: a lighter burrow on Easy and Medium. Its eight Rollers out of the second nest did 57 % of the base damage in
                        // the expected player's lost Medium runs (with one upgrade step more, too); Hard and Psycho keep the full one.
                        Surprise(44, 0, Medium, FromNest(1, ProjectGenerator.HoarweaverId, 3, interval: 0.9f, delay: 4f), FromNest(2, "Roller", 5, interval: 0.7f, delay: 8f)),
                        Surprise(44, Hard, Psycho, FromNest(1, ProjectGenerator.HoarweaverId, 4, interval: 0.9f, delay: 4f), FromNest(2, "Roller", 8, interval: 0.7f, delay: 8f)),
                    },
                    WalkerShare = ThreeGatesHealth.Walkers, LastBossShare = ThreeGatesHealth.LastBoss, EarlyBossShare = ThreeGatesHealth.EarlyBoss,
                },
                Look = Dressed("C3_19", NorthLook("C3_19", new Cell(33, 3))),
                Story = NorthStory("C3_19"),
                Money = NorthMoney + CrystalMoneyStep * 18, StartEnergy = FirstDroneByWaveThree,
            },
        };

        // West door and east door in turns, the lock road from the wave it opens; the whole map from the middle of the level.
        private static RoadSpec[] LocksRoads()
        {
            MainRoads[] before = { MainRoads.First, MainRoads.Second, MainRoads.Both };
            MainRoads[] after = { MainRoads.Third, MainRoads.All, MainRoads.First | MainRoads.Third, MainRoads.Both, MainRoads.All };
            var plan = new RoadSpec[LocksWaves];
            for (int wave = 1; wave <= LocksWaves; wave++)
            {
                MainRoads roads = wave == LocksWaves ? MainRoads.Both
                    : wave < LocksMiddleDrains ? before[(wave - 1) % before.Length]
                    : after[(wave - LocksMiddleDrains) % after.Length];
                plan[wave - 1] = OnRoads(wave, roads);
            }

            return plan;
        }

        private static RoadSpec[] LongNightRoads() => Turns(
            LongNightWaves, 9, 20,
            new[] { MainRoads.First, MainRoads.Second, MainRoads.Third },
            new[] { MainRoads.Both, MainRoads.Second | MainRoads.Third, MainRoads.First | MainRoads.Third },
            new[] { MainRoads.All, MainRoads.Second | MainRoads.Third, MainRoads.All, MainRoads.Both, MainRoads.First | MainRoads.Third });

        private static RoadSpec[] CrownStairRoads() => Turns(
            CrownStairWaves, 9, 22,
            new[] { MainRoads.First, MainRoads.Second, MainRoads.Third },
            new[] { MainRoads.First | MainRoads.Third, MainRoads.Second, MainRoads.Both },
            new[] { MainRoads.All, MainRoads.Second | MainRoads.Third, MainRoads.Both, MainRoads.All, MainRoads.First | MainRoads.Third });

        // One door at a time, then two; from wave 19 the weight turns from door to door every three waves, with all three
        // between the turns, so no door's guns are a reserve for long. The last six waves come through all three.
        private static RoadSpec[] ThreeGatesRoads()
        {
            RoadSpec[] plan = Turns(
                ThreeGatesWaves, 9, ThreeGatesAllDoors - 1,
                new[] { MainRoads.First, MainRoads.Third, MainRoads.Second },
                new[] { MainRoads.First | MainRoads.Second, MainRoads.Second | MainRoads.Third, MainRoads.First | MainRoads.Third },
                new[] { MainRoads.All });
            MainRoads[] turns = { MainRoads.First, MainRoads.Third, MainRoads.Second, MainRoads.All };
            for (int wave = ThreeGatesAllDoors; wave <= ThreeGatesWaves - 6; wave++)
            {
                MainRoads turn = turns[(wave - ThreeGatesAllDoors) / 3 % turns.Length];
                plan[wave - 1] = OnRoads(wave, (wave - ThreeGatesAllDoors) % 3 == 2 ? MainRoads.All : turn);
            }

            return plan;
        }
    }
}

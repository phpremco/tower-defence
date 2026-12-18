using Game.Balance;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Ashen Reach, levels 1 to 5 (batch C2-L1; PLAN_C2 section 2): the continent's opening on known creatures and new
    /// ground. Ashfall Landing is one road round a rift on an ash plain, Pumice Flats two roads that meet on a plaza,
    /// Glassdune Pass a tight switchback of five legs over the dunes, Cinderwall a climb in terraces against an ash
    /// cliff with the Fire Larva's hive beside its foot, and Smoke Causeway two causeways over black-glass islands in
    /// the continent's first lava field. The player owns every gun of Crystal Plains from wave 1, so flyers come from
    /// the first level; no new creature and no teaser before level 6 (the Slagstrider). Lava lies only on level 5.
    /// The looks, the story rows and the Crysium Rounds reward were written ahead of the levels (rounds C2-F8a, C2-F1).
    /// </summary>
    public static partial class LevelSpecs
    {
        // Ashen Reach goes on where Crystal Plains' start money stopped (its last level: 200 + 19 steps).
        private const int AshenMoney = 200 + CrystalMoneyStep * 20;

        public const int AshfallWaves = 24;
        public const int AshfallEarlyBossWave = 13;
        public const int AshfallRiftWave = 16;
        public const int AshfallSecondRiftWave = 21;

        // The nests of Ashfall Landing, counted from 1: the rift the road walks round and the sand pit west of it.
        private const int AshfallRift = 1;
        private const int AshfallSandPit = 2;

        public const int PumiceWaves = 26;
        public const int PumiceEarlyBossWave = 14;
        public const int PumiceStampedeWave = 19;
        private const int PumiceSandPit = 1;

        public const int GlassduneWaves = 28;
        public const int GlassduneEarlyBossWave = 15;
        public const int GlassduneFirstBatRaid = 12;
        public const int GlassduneSandWalkers = 11;
        public const int GlassduneSandRollers = 17;
        public const int GlassduneSecondBatRaid = 23;
        public const int GlassduneMediumSwarm = 18;

        // rTUN (pressure judge): the Easy/Medium Roller weight at the gate and the Rollers in the Medium swarm (was 1.2 and 4).
        public const float GlassduneLightRollers = 0.7f;
        public const int GlassduneSwarmRollers = 2;
        private const int GlassduneSandSea = 1;

        public const int CinderwallWaves = 30;
        public const int CinderwallEarlyBossWave = 16;
        public const int CinderwallFirstFile = 12;
        public const int CinderwallSecondFile = 20;
        public const int CinderwallThirdFile = 27;
        private const int CinderwallHive = 1;

        public const int CausewayAshWaves = 31;
        public const int CausewayAshEarlyBossWave = 17;
        private const int CausewayAshVent = 1;

        /// <summary>
        /// First values on the Crystal Plains curve (QUESTIONS_REMCO 2: Ashen Reach's Medium stays on it, the extra
        /// comes from the maps): the walkers per difficulty (Easy to Psycho). Hard starts at one (specs v2, ruling 4) and
        /// is lowered where the sensible bot loses it (playbook: Hard is a cliff on many maps).
        /// C2-L1, measured on seed 1: Hard held x1.25 with the whole base on the first three maps (raised), lost
        /// Cinderwall at x1 and Smoke Causeway at every multiple (lowered).
        /// </summary>
        public static readonly float[] AshfallWalkers = { 1.6f, 2.6f, 5.4f, 3.9f };
        public static readonly float[] PumiceWalkers = { 1.5f, 1.5f, 3.36f, 4.2f };
        public static readonly float[] GlassduneWalkers = { 0.85f, 0.85f, 1.74f, 1.05f };
        public static readonly float[] CinderwallWalkers = { 1.74f, 1.74f, 2.53f, 3.35f };
        public static readonly float[] CausewayAshWalkers = { 1.75f, 1.75f, 1f, 2.45f };

        /// <summary>
        /// Round rUPG stage 2 (2026-12-15): the walkers above (C2_01, C2_02) measured for a player who arrives with the
        /// expected upgrades. Medium: Remco's own build order wins with its gates pressed and a thought-out plan wins at
        /// x1.25 (C2_01's Medium was raised again by its crowd under ruling 299, below). Easy: his Medium order wins
        /// with less pressure than on Medium (Easy pays about half the coins). Hard wins x1.12 and loses by x1.4, Psycho wins
        /// x1.0 and loses by x1.25. Medium was measured with its raids as they were, so they are thinned back here.
        /// </summary>
        public static readonly float[] AshfallRaids = { 1f, 0.62f, 1f, 1f };
        public static readonly float[] PumiceRaids = { 1f, 0.66f, 1f, 1f };

        /// <summary>
        /// Ruling 299 (2026-12-15): Remco, with the expected upgrades, held every gate of C2_01 and C2_20 on Medium, so
        /// Medium is made harder by the crowd (more creatures per wave), not by health alone: the share of each wave's
        /// budget spent on Medium. C2_03 to C2_06, C2_08 and C2_10 take the same lesson (rUPG2 batch 2: their walkers were
        /// measured against the planner first, Easy on Medium's share, Hard and Psycho on their own windows).
        /// </summary>
        public const float AshfallMediumCrowd = 1.6f;
        public const float BatchTwoMediumCrowd = 1.2f;

        /// <summary>
        /// The last boss's share of its formula bar per difficulty: the boss ladder's lever (WaveFormulaTests). The
        /// formula starts again at the continent's border and the walkers do not, so most rungs here stand on their
        /// floor (three bars of the toughest walker) and a share only lifts a rung to the level or difficulty before it.
        /// </summary>
        public static readonly float[] AshfallLastBoss = { 1f, 1f, 1f, 1f };
        public static readonly float[] PumiceLastBoss = { 2.13f, 2.9f, 1.89f, 1.94f };
        public static readonly float[] GlassduneLastBoss = { 1.13f, 1.13f, 2.93f, 2.05f };
        public static readonly float[] CinderwallLastBoss = { 1.88f, 1.88f, 4.63f, 7.09f };
        public static readonly float[] CausewayAshLastBoss = { 1.71f, 2.33f, 3.22f, 4.03f };

        private static CampaignLevelSpec[] Ashen01To05 => new[]
        {
            // The landing: one road in three columns round a rift, two kill zones, every creature a known one.
            new CampaignLevelSpec
            {
                Key = "C2_01",
                Name = "Ashfall Landing",
                Area = "Ashfall plain",
                Briefing = "A plain of fallen ash and one road across it, bent round a rift. Two pairs of gates, far apart. Nothing here is new, but they were waiting for us.",
                Tint = AshenTint("C2_01"),
                Layout = new LayoutSpec
                {
                    // One road: in at the north-west, down the west column, east along the south edge, up the middle
                    // column, east along the north run and down the east column to the base. The rift lies in the
                    // first U (between the west and the middle column), the sand pit west of the first column. A
                    // pair of gates on the south run and a pair round the top of the middle column, more than a
                    // ground gun's double reach apart: two kill zones.
                    Key = "C2_01", Template = RoadTemplate.Hook, Seed = 201, Width = 44, Height = 24, Legs = 3, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 4), new Cell(8, 4), new Cell(8, 20), new Cell(24, 20), new Cell(24, 6), new Cell(34, 6),
                            new Cell(34, 16), new Cell(43, 16),
                        },
                        MainGateShares = new[] { 0.3614, 0.4337, 0.5783, 0.6988 },
                        Liquids = new[] { new LiquidRect("Stone", new Cell(13, 7), new Cell(18, 15)) },
                        SecondLine = new[] { new Cell(37, 10), new Cell(39, 12), new Cell(29, 18), new Cell(31, 19) },
                        Nests = new[] { new Cell(15, 11), new Cell(3, 12) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Stone", 1), new NestCount("Sand", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_01",
                    Waves = AshfallWaves,
                    Budget = 13f, FinalBudget = 215f,
                    // Known creatures on new ground: Skitter packs and loose runners, Prowler packs, Cragbacks three
                    // abreast, Dustbats out of the sand pit. Five kinds with the Skyray.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 8), Join("Cragback", 2, 1.5f, 2.2f, pack: 3), Join("Prowler", 3, 2f, 1f, pack: 5),
                        Join("Skitter", 4, 1.4f, LooseRunners, loose: true), Join("Dustbat", 6, 1.3f, 1.4f, Nest, 8f, nest: AshfallSandPit),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    // The sky guns are owned from wave 1, so the first raid comes early; the second and third stand
                    // clear of the bosses.
                    AirWaves = new[] { 9, 17, 20, 6 },
                    AirWavesPerDifficulty = new[] { 1, 2, 3, 4 },
                    AirSprinkleFrom = Medium,
                    // Build-up to a heavy wave at 5, a peak at 11, the Brood Mother at 13 (Hard and Psycho), the
                    // rift's packs at 16 and 21, a last heavy wave and the Pack Alpha on a plain one.
                    Rhythm = "PPRPHP" + "PRPPHP" + "PRPPPH" + "RPPHPP",
                    Bosses = new[] { Boss(AshfallWaves, "PackAlpha"), Boss(AshfallEarlyBossWave, "BroodMother", Hard) },
                    AirRaidScale = AshfallRaids,
                    WalkerShare = AshfallWalkers,
                    Crowd = new[] { Crowd(1, AshfallWaves, Medium, Medium, AshfallMediumCrowd) },
                    LastBossShare = AshfallLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = DraftEarlyBoss,
                    // The level's surprise: the rift is not empty. Cragbacks climb out of it behind the first pair
                    // of gates' guns, three on wave 16 and three with a Prowler pack on wave 21 (two as written on
                    // Hard and Psycho, where the count multiplier makes three of them).
                    Surprises = new[]
                    {
                        Surprise(AshfallRiftWave, 0, 0, FromNest(AshfallRift, "Cragback", 3, interval: 2f, delay: 4f)),
                        Surprise(AshfallRiftWave, Medium, Medium, FromNest(AshfallRift, "Cragback", 4, interval: 2f, delay: 4f)),
                        Surprise(AshfallRiftWave, Hard, Psycho, FromNest(AshfallRift, "Cragback", 2, interval: 2f, delay: 4f)),
                        Surprise(AshfallSecondRiftWave, 0, 0, FromNest(AshfallRift, "Cragback", 3, interval: 2f, delay: 4f), FromNest(AshfallRift, "Prowler", 5, interval: 0.6f, delay: 10f)),
                        Surprise(AshfallSecondRiftWave, Medium, Medium, FromNest(AshfallRift, "Cragback", 4, interval: 2f, delay: 4f), FromNest(AshfallRift, "Prowler", 7, interval: 0.6f, delay: 10f)),
                        Surprise(AshfallSecondRiftWave, Hard, Psycho, FromNest(AshfallRift, "Cragback", 2, interval: 2f, delay: 4f), FromNest(AshfallRift, "Prowler", 4, interval: 0.6f, delay: 10f)),
                    },
                },
                Look = Dressed("C2_01", AshenLook("C2_01", new Cell(29, 13))),
                Story = AshenStory("C2_01"),
                Money = AshenMoney,
                StartEnergy = FirstDroneByWaveThree,
            },

            // Two roads over a crusted flat that meet on a plaza before the base; Rollers and a stampede.
            new CampaignLevelSpec
            {
                Key = "C2_02",
                Name = "Pumice Flats",
                Area = "Pumice flats",
                Briefing = "Crusted pumice, flat to the horizon. Two roads cross it and meet on a plaza before the base. Rollers like this ground: when the sand pit stirs, they come all at once.",
                Tint = AshenTint("C2_02"),
                Layout = new LayoutSpec
                {
                    // Two fronts: the long road winds down from the north-west over three legs, a pair of gates on its
                    // third leg; the track runs straight along the south edge, a pair of gates on it, and joins on
                    // the plaza seven cells before the base. The sand pit lies west of the long road's second turn.
                    Key = "C2_02", Template = RoadTemplate.LateJoin, Seed = 202, Width = 44, Height = 24, Legs = 3, Gates = 4, Plazas = 1,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 21), new Cell(20, 21), new Cell(20, 15), new Cell(6, 15), new Cell(6, 9), new Cell(30, 9),
                            new Cell(30, 13), new Cell(43, 13),
                        },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(36, 2), new Cell(36, 13) },
                        MainGateShares = new[] { 0.6067, 0.6742 },
                        SecondGateShares = new[] { 0.4815, 0.5926 },
                        SecondLine = new[] { new Cell(36, 16), new Cell(38, 17), new Cell(39, 6), new Cell(41, 7) },
                        Nests = new[] { new Cell(2, 12) },
                        ApproachFlats = string.Empty,
                        NorthAirVia = new[] { new Cell(19, 12), new Cell(41, 20) },
                        SouthAirVia = new[] { new Cell(29, 1), new Cell(41, 4) },
                        MinGateGroups = 2,
                    },
                    Terrain = new[] { new TerrainShare(LayoutTerrain.RaisedName, 0.03f) },
                    Nests = new[] { new NestCount("Sand", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_02",
                    Waves = PumiceWaves,
                    SplitFronts = true,
                    FrontGround = new[] { 54f, 33f },
                    AirRouteFronts = new[] { 0, 1 },
                    Budget = 13f, FinalBudget = 220f,
                    // Known creatures on new roads: Skitter packs and loose runners, Prowler packs and Cragbacks,
                    // Rollers from wave 5, Dustbats out of the pit. Six kinds with the Skyray.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 8), Join("Cragback", 2, 1.4f, 2.2f, pack: 3), Join("Prowler", 3, 1.8f, 1f, pack: 5),
                        Join("Skitter", 4, 1.4f, LooseRunners, loose: true), Join("Roller", 5, 1.3f, 1.6f),
                        Join("Dustbat", 8, 1.2f, 1.4f, Nest, 8f, nest: PumiceSandPit),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 9, 18, 21, 6, 15 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up, a heavy wave at 5, a peak at 11, the Brood Mother at 14 (Hard and Psycho), the
                    // stampede at 19, a last heavy wave and the Roller King on a plain one.
                    Rhythm = "PPRPHP" + "PRPPHP" + "RPPPHP" + "RPPHPR" + "PP",
                    Bosses = new[] { Boss(PumiceWaves, "RollerKing"), Boss(PumiceEarlyBossWave, "BroodMother", Hard) },
                    AirRaidScale = PumiceRaids,
                    WalkerShare = PumiceWalkers,
                    LastBossShare = PumiceLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = DraftEarlyBoss,
                    // The level's surprise: a stampede. Rollers dig up out of the sand pit and roll down the long
                    // road's last two legs together (ten as played on Medium and on Hard, six on Easy and Psycho).
                    Surprises = new[]
                    {
                        Surprise(PumiceStampedeWave, 0, 0, FromNest(PumiceSandPit, "Roller", 6, WavePattern.Swarm, interval: 0.5f, delay: 4f)),
                        Surprise(PumiceStampedeWave, Medium, Medium, FromNest(PumiceSandPit, "Roller", 10, WavePattern.Swarm, interval: 0.5f, delay: 4f)),
                        Surprise(PumiceStampedeWave, Hard, Hard, FromNest(PumiceSandPit, "Roller", 8, WavePattern.Swarm, interval: 0.5f, delay: 4f)),
                        Surprise(PumiceStampedeWave, Psycho, Psycho, FromNest(PumiceSandPit, "Roller", 6, WavePattern.Swarm, interval: 0.5f, delay: 4f)),
                    },
                },
                Look = Dressed("C2_02", AshenLook("C2_02", new Cell(11, 5))),
                Story = AshenStory("C2_02"),
                Money = AshenMoney + CrystalMoneyStep,
                StartEnergy = FirstDroneByWaveThree,
            },

            // A switchback of five short legs over the dunes: plate on a road that doubles back under the same guns.
            new CampaignLevelSpec
            {
                Key = "C2_03",
                Name = "Glassdune Pass",
                Area = "Glassdune pass",
                Briefing = "Dunes with a crust of black glass and a road that doubles back five times across them. A gun between two legs fires twice. Plate walks this pass, and the sand sea west of it is full of bats.",
                Tint = AshenTint("C2_03"),
                Layout = new LayoutSpec
                {
                    // One road as a tight switchback: a long first leg along the north edge, then four short legs
                    // (eighteen cells) five rows apart, and out east along the south edge to the base. A pair of
                    // gates where the second and third legs turn in the west, a pair on the fourth leg in the east:
                    // two kill zones. The sand sea fills the west, with the bats' nest in it; sand flats lie south
                    // of the base's road.
                    Key = "C2_03", Template = RoadTemplate.Serpentine, Seed = 203, Width = 44, Height = 26, Legs = 5, Gates = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 2), new Cell(32, 2), new Cell(32, 7), new Cell(14, 7), new Cell(14, 12), new Cell(32, 12),
                            new Cell(32, 17), new Cell(14, 17), new Cell(14, 22), new Cell(43, 22),
                        },
                        // Round FB1: the first gate stays at the mouth of the first U. Further west ((19,7), (17,7); the
                        // west connector is too short for a gate) the bot builds its park round the gate and loses the
                        // U's double cover: Medium broke at x1.06 instead of x1.48.
                        MainGateShares = new[] { 0.3556, 0.4667, 0.6519 },
                        Liquids = new[] { new LiquidRect("Sand", new Cell(2, 8), new Cell(8, 19)) },
                        SecondLine = new[] { new Cell(36, 18), new Cell(38, 19), new Cell(17, 19), new Cell(20, 20) },
                        Nests = new[] { new Cell(5, 14) },
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Sand", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_03",
                    Waves = GlassduneWaves,
                    Budget = 14f, FinalBudget = 225f,
                    // Plate comes back as Cragback packs from wave 5 (no Bulwark before Smoke Causeway: a boss stands on
                    // three bars of the toughest walker, and a Bulwark here put this boss over 7600 on Medium, with the
                    // island map's flying boss held to it by the ladder). Skitter packs and Rollers keep the stream guns
                    // in the plan, Prowler packs ask for a shell.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 8), Join("Prowler", 2, 1.8f, 1f, pack: 5), Join("Skitter", 3, 1.4f, LooseRunners, loose: true),
                        // rTUN: Rollers did all the base damage of the lost Medium runs, and lighter walkers did not move the
                        // loss, so Easy and Medium meet fewer of them (their share goes to the other troops).
                        Join("Cragback", 5, 1.5f, 2.2f, pack: 3), Join("Roller", 6, GlassduneLightRollers, 1.6f, maxDifficulty: Medium), Join("Roller", 6, 1.2f, 1.6f, minDifficulty: Hard),
                        Join("Dustbat", 7, 1.3f, 1.4f, Nest, 8f, nest: GlassduneSandSea),
                        // Round FB1 (Remco won it on Medium without a walker passing the first gate): from mid-level the
                        // sand sea sends walkers too, inside the nest's share of the wave's budget. They reach the road
                        // at the west turn, past the first gate and the first two legs, and bite the second gate. On
                        // Medium that is a Skitter pack on waves 16 and 21 and Prowlers, Skitters and Rollers on 26. The
                        // weights are the measured middle: at 1.2 / 1 / 0.8 Medium broke at x1.18, at 0.8 / 0.7 / 0.5
                        // at x1.32 to x1.48; these give x1.32 on two seeds.
                        Join("Prowler", GlassduneSandWalkers, 1f, 1f, Nest, 9f, pack: 5, nest: GlassduneSandSea),
                        Join("Skitter", GlassduneSandWalkers + 2, 0.85f, 0.4f, Nest, 14f, pack: 8, nest: GlassduneSandSea),
                        Join("Roller", GlassduneSandRollers, 0.65f, 1.6f, Nest, 6f, nest: GlassduneSandSea),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 9, 19, 24, 6, 21 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up, a heavy wave at 5, the bats' first raid at 12, the Pack Alpha at 15 (Hard and
                    // Psycho), heavy waves at 17 and 22, the second raid at 23 and the Crystal Warlord on a plain wave.
                    Rhythm = "PPRPHP" + "PRPPHP" + "RPPPHP" + "PRPHPP" + "RPPP",
                    Bosses = new[] { Boss(GlassduneWaves, "CrystalWarlord"), Boss(GlassduneEarlyBossWave, "PackAlpha", Hard) },
                    WalkerShare = GlassduneWalkers,
                    Crowd = new[] { Crowd(1, GlassduneWaves, Medium, Medium, BatchTwoMediumCrowd) },
                    LastBossShare = GlassduneLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = DraftEarlyBoss,
                    // The level's surprise: the sand sea's bats rise together and cross the switchback's west turns,
                    // where the first pair of gates' guns stand (six as written on Hard and Psycho).
                    // rUPG3 (ruling 299, Medium): the bats bring walkers up behind the first gates with them, and a mixed
                    // swarm of Rollers and Skitters climbs out between the raids.
                    Surprises = new[]
                    {
                        Surprise(GlassduneFirstBatRaid, 0, 0, FromNest(GlassduneSandSea, "Dustbat", 8, interval: 0.6f, delay: 6f)),
                        Surprise(GlassduneFirstBatRaid, Medium, Medium, FromNest(GlassduneSandSea, "Dustbat", 8, interval: 0.6f, delay: 6f), FromNest(GlassduneSandSea, "Prowler", 5, interval: 0.8f, delay: 9f)),
                        Surprise(GlassduneFirstBatRaid, Hard, Psycho, FromNest(GlassduneSandSea, "Dustbat", 6, interval: 0.6f, delay: 6f)),
                        Surprise(GlassduneMediumSwarm, Medium, Medium, FromNest(GlassduneSandSea, "Roller", GlassduneSwarmRollers, WavePattern.Swarm, interval: 0.6f, delay: 4f), FromNest(GlassduneSandSea, "Skitter", 8, interval: 0.4f, delay: 6f)),
                        Surprise(GlassduneSecondBatRaid, 0, 0, FromNest(GlassduneSandSea, "Dustbat", 12, interval: 0.6f, delay: 6f)),
                        Surprise(GlassduneSecondBatRaid, Medium, Medium, FromNest(GlassduneSandSea, "Dustbat", 12, interval: 0.6f, delay: 6f), FromNest(GlassduneSandSea, "Roller", 3, interval: 1f, delay: 8f), FromNest(GlassduneSandSea, "Prowler", 5, interval: 0.8f, delay: 11f)),
                        Surprise(GlassduneSecondBatRaid, Hard, Psycho, FromNest(GlassduneSandSea, "Dustbat", 9, interval: 0.6f, delay: 6f)),
                    },
                },
                Look = Dressed("C2_03", AshenLook("C2_03", new Cell(38, 10))),
                Story = AshenStory("C2_03"),
                Money = AshenMoney + CrystalMoneyStep * 2,
                StartEnergy = FirstDroneByWaveThree,
            },

            // The cliff: a road that climbs in three long legs, terraces between them, the hive at its foot. Base in the west.
            new CampaignLevelSpec
            {
                Key = "C2_04",
                Name = "Cinderwall",
                Area = "Cinderwall",
                Briefing = "An ash cliff, and the road climbs it in three long legs. The terraces between the legs see two of them at once. There is a hive in the cinder at the foot: when it opens, the larvae come in files.",
                Tint = AshenTint("C2_04"),
                Layout = new LayoutSpec
                {
                    // Written with the base in the east and mirrored (Flip): the road runs along the foot of the cliff
                    // (the south edge of the map), climbs at the far end, comes back along the middle and climbs again to the
                    // top leg and the base. A terrace between the first and the second leg overlooks the first pair
                    // of gates, one between the second and the third leg the second pair. The hive is a vent in the
                    // cinder beside the first climb.
                    Key = "C2_04", Template = RoadTemplate.Hook, Seed = 204, Width = 44, Height = 24, Legs = 3, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[] { new Cell(0, 4), new Cell(34, 4), new Cell(34, 11), new Cell(8, 11), new Cell(8, 18), new Cell(43, 18) },
                        MainGateShares = new[] { 0.4037, 0.4587, 0.578, 0.7431 },
                        Terraces = new[]
                        {
                            new Cell(24, 7), new Cell(30, 8),
                            new Cell(10, 14), new Cell(16, 15),
                        },
                        SecondLine = new[] { new Cell(35, 14), new Cell(38, 15), new Cell(36, 20), new Cell(38, 21) },
                        Nests = new[] { new Cell(38, 8) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 2,
                        Flip = true,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Fire", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_04",
                    Waves = CinderwallWaves,
                    Budget = 14f, FinalBudget = 230f,
                    // The cliff's own crowd is small and many: Skitter packs and loose runners, Prowler packs, with
                    // Rollers and Cragbacks between so that a field of Lasers alone does not hold it (no Bulwark, as on
                    // Glassdune Pass).
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.6f, 0.4f, pack: 8), Join("Skitter", 2, 1.4f, LooseRunners, loose: true), Join("Prowler", 3, 1.8f, 1f, pack: 5),
                        Join("Roller", 6, 1.2f, 1.6f), Join("Cragback", 8, 1.2f, 2.4f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 10, 22, 28, 7, 25 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up, a heavy wave at 5, the hive's first file at 12, the Crystal Warlord at 16 (Hard and
                    // Psycho), the second file at 20, a heavy wave at 23, the third file at 27 and the Hive Queen last.
                    Rhythm = "PPRPHP" + "PRPPHP" + "RPPPHP" + "PPRPHP" + "PRPPHP",
                    Bosses = new[] { Boss(CinderwallWaves, "HiveQueen"), Boss(CinderwallEarlyBossWave, "CrystalWarlord", Hard) },
                    WalkerShare = CinderwallWalkers,
                    Crowd = new[] { Crowd(1, CinderwallWaves, Medium, Medium, BatchTwoMediumCrowd) },
                    LastBossShare = CinderwallLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = DraftEarlyBoss,
                    // The level's surprise: the hive opens. Fire Larvae come out of it in a file, a third of a
                    // second apart, beside the first climb and behind the guns of the foot (twenty as written on
                    // Hard and Psycho, where the count multiplier makes thirty of them). A beam is the answer.
                    Surprises = new[]
                    {
                        // rUPG3 (ruling 299): on Medium and Hard the files bring walkers behind them (Prowlers and Rollers
                        // past the guns of the foot), and Medium gets a mixed swarm out of the hive on the Warlord's wave.
                        Surprise(CinderwallFirstFile, 0, 0, FromNest(CinderwallHive, "FireLarva", 24, interval: 0.3f, delay: 3f)),
                        Surprise(CinderwallFirstFile, Medium, Medium, FromNest(CinderwallHive, "FireLarva", 24, interval: 0.3f, delay: 3f), FromNest(CinderwallHive, "Prowler", 5, interval: 0.8f, delay: 8f)),
                        Surprise(CinderwallFirstFile, Hard, Hard, FromNest(CinderwallHive, "FireLarva", 16, interval: 0.3f, delay: 3f), FromNest(CinderwallHive, "Prowler", 4, interval: 0.8f, delay: 8f)),
                        Surprise(CinderwallFirstFile, Psycho, Psycho, FromNest(CinderwallHive, "FireLarva", 16, interval: 0.3f, delay: 3f)),
                        Surprise(CinderwallEarlyBossWave, Medium, Medium, FromNest(CinderwallHive, "Skitter", 8, interval: 0.4f, delay: 4f), FromNest(CinderwallHive, "Roller", 3, interval: 1f, delay: 6f)),
                        Surprise(CinderwallSecondFile, 0, 0, FromNest(CinderwallHive, "FireLarva", 30, interval: 0.3f, delay: 3f)),
                        Surprise(CinderwallSecondFile, Medium, Medium, FromNest(CinderwallHive, "FireLarva", 30, interval: 0.3f, delay: 3f), FromNest(CinderwallHive, "Roller", 3, interval: 1f, delay: 7f)),
                        Surprise(CinderwallSecondFile, Hard, Hard, FromNest(CinderwallHive, "FireLarva", 20, interval: 0.3f, delay: 3f), FromNest(CinderwallHive, "Roller", 3, interval: 1f, delay: 7f)),
                        Surprise(CinderwallSecondFile, Psycho, Psycho, FromNest(CinderwallHive, "FireLarva", 20, interval: 0.3f, delay: 3f)),
                        Surprise(CinderwallThirdFile, 0, 0, FromNest(CinderwallHive, "FireLarva", 36, interval: 0.3f, delay: 3f)),
                        Surprise(CinderwallThirdFile, Medium, Medium, FromNest(CinderwallHive, "FireLarva", 36, interval: 0.3f, delay: 3f), FromNest(CinderwallHive, "Prowler", 5, interval: 0.8f, delay: 8f), FromNest(CinderwallHive, "Roller", 3, interval: 1f, delay: 10f)),
                        Surprise(CinderwallThirdFile, Hard, Hard, FromNest(CinderwallHive, "FireLarva", 24, interval: 0.3f, delay: 3f), FromNest(CinderwallHive, "Prowler", 4, interval: 0.8f, delay: 8f), FromNest(CinderwallHive, "Roller", 2, interval: 1f, delay: 10f)),
                        Surprise(CinderwallThirdFile, Psycho, Psycho, FromNest(CinderwallHive, "FireLarva", 24, interval: 0.3f, delay: 3f)),
                    },
                },
                Look = Dressed("C2_04", AshenLook("C2_04", new Cell(40, 11))),
                RewardHeroPerk = "Perk_CrysiumRounds",
                Credit = "Crysium grown into the rounds by Dr. Voss",
                Story = AshenStory("C2_04"),
                Money = AshenMoney + CrystalMoneyStep * 3,
                StartEnergy = FirstDroneByWaveThree,
            },

            // Islands of black glass in a lava field, a causeway from the south-west and one along the north.
            new CampaignLevelSpec
            {
                Key = "C2_05",
                Name = "Smoke Causeway",
                Area = "Smoke causeway",
                Briefing = "Black glass islands in a field of lava, under smoke. Two causeways cross it and meet just before the base. Build ground is only what the islands give. The vents breed fire bats.",
                Tint = AshenTint("C2_05"),
                Layout = new LayoutSpec
                {
                    // An island map in lava: the south causeway winds over four turns between the islands of its three
                    // gates, the other causeway runs straight along the far edge past two islands with a gate each, and they
                    // meet four cells before the base. The spire stands in the lava between the two causeways, on bare ground of its own (a landmark closes no island cell). No island's gun reaches both causeways. The vent lies in the
                    // lava between the two.
                    Key = "C2_05", Template = RoadTemplate.LateJoin, Seed = 205, Width = 44, Height = 24, Legs = 5, Gates = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 14), new Cell(4, 14), new Cell(4, 21), new Cell(12, 21), new Cell(12, 13), new Cell(22, 13),
                            new Cell(22, 21), new Cell(34, 21), new Cell(34, 11), new Cell(43, 11),
                        },
                        SecondRoad = new[]
                        {
                            new Cell(0, 3), new Cell(39, 3), new Cell(39, 11),
                        },
                        MainGateShares = new[] { 0.4211, 0.5395, 0.6711 },
                        SecondGateShares = new[] { 0.4118, 0.5882 },
                        Islands = new[]
                        {
                            new Cell(15, 15), new Cell(20, 19),
                            new Cell(25, 14), new Cell(31, 19),
                            new Cell(15, 9), new Cell(20, 10),
                            new Cell(6, 16), new Cell(9, 18),
                            new Cell(18, 4), new Cell(24, 5),
                            new Cell(27, 4), new Cell(33, 5),
                            new Cell(18, 0), new Cell(24, 1),
                            new Cell(27, 0), new Cell(33, 1),
                        },
                        IslandLiquid = "Fire",
                        SecondLine = new[] { new Cell(36, 13), new Cell(38, 15) },
                        Nests = new[] { new Cell(8, 9) },
                        ApproachFlats = string.Empty,
                        NorthAirVia = new[] { new Cell(26, 19), new Cell(41, 20) },
                        SouthAirVia = new[] { new Cell(22, 3), new Cell(41, 3) },
                    },
                    Nests = new[] { new NestCount("Fire", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_05",
                    Waves = CausewayAshWaves,
                    SplitFronts = true,
                    FrontGround = new[] { 44f, 52f },
                    AirRouteFronts = new[] { 0, 1 },
                    Budget = 14f, FinalBudget = 235f,
                    // Little ground and two bridges: Skitter packs (of eight, so a leaning wave of thirteen can be dealt), Prowler packs and Rollers on the causeways,
                    // Bulwarks a blast apart, Emberbats out of the vent between them. Six kinds with the Skyray.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.42f, pack: 8), Join("Prowler", 3, 2f, 1.1f, pack: 5), Join("Cragback", 2, 1.3f, 2.4f),
                        Join("Roller", 5, 1.3f, 1.6f), Join("Bulwark", 7, 1.3f, LooseBulwarks, loose: true),
                        Join("Emberbat", 6, 1.3f, 1.3f, Nest, 8f, nest: CausewayAshVent),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 9, 20, 27, 6, 24, 14 },
                    AirWavesPerDifficulty = new[] { 3, 4, 5, 6 },
                    AirSprinkleFrom = 1,
                    // Build-up, a heavy wave at 5, a peak at 11, the Roller King at 17 (Hard and Psycho), heavy
                    // waves at 23 and 29 and the Sky Sovereign over a plain last wave (31: a wave more than Cinderwall).
                    Rhythm = "PPRPHP" + "PRPPHR" + "PPPHPP" + "RPPPHP" + "PRPPHP" + "P",
                    Bosses = new[] { Boss(CausewayAshWaves, "SkySovereign"), Boss(CausewayAshEarlyBossWave, "RollerKing", Hard) },
                    WalkerShare = CausewayAshWalkers,
                    Crowd = new[] { Crowd(1, CausewayAshWaves, Medium, Medium, BatchTwoMediumCrowd) },
                    LastBossShare = CausewayAshLastBoss,
                    EarlyBossShare = DraftEarlyBoss,
                    // As its neighbours: a surprise takes at most the escort share of its wave, so the front still walks.
                    AuthoredShare = AuthoredEscortShare,
                    // rUPG3 (ruling 299, Medium only): plate with a swarm round it out of the vent between the causeways,
                    // so the splash gun and the slug are needed at the same moment.
                    Surprises = new[]
                    {
                        Surprise(15, Medium, Medium, FromNest(CausewayAshVent, "Bulwark", 1, delay: 3f), FromNest(CausewayAshVent, "Skitter", 8, interval: 0.4f, delay: 4f)),
                        Surprise(22, Medium, Medium, FromNest(CausewayAshVent, "Prowler", 5, interval: 0.8f, delay: 3f), FromNest(CausewayAshVent, "Bulwark", 1, delay: 7f)),
                        Surprise(28, Medium, Medium, FromNest(CausewayAshVent, "Bulwark", 2, interval: 2f, delay: 3f), FromNest(CausewayAshVent, "Skitter", 8, interval: 0.4f, delay: 5f), FromNest(CausewayAshVent, "Roller", 3, interval: 1f, delay: 8f)),
                    },
                },
                Look = Dressed("C2_05", AshenLook("C2_05", new Cell(27, 8))),
                Story = AshenStory("C2_05"),
                Money = AshenMoney + CrystalMoneyStep * 4,
                StartEnergy = FirstDroneByWaveThree,
            },
        };
    }
}

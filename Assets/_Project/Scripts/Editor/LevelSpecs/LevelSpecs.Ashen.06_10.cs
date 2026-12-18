using Game.Balance;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Ashen Reach, levels 6 to 10 (batch C2-L2; PLAN_C2 section 2): the continent's two new creatures and the first
    /// maps that change while they are played. Kiln Run is one road that crosses a lava river twice on spans, and near
    /// its end something walks out of that river; Hearthbreak two roads, one a causeway through a lava lake, with the
    /// fire walkers as troops and the Cryo Turret to answer them; Shifting Sea one long road over dune ridges between
    /// quicksand, where the first diggers go under; Sinkhole Basin two roads and two sinkholes that open behind the
    /// first gate; Ashen Crossroads three roads, fire on one flank and sand on the other. Lava lies on levels 6, 7
    /// and (a pool) 10; levels 8 and 9 are pale dune levels.
    /// </summary>
    public static partial class LevelSpecs
    {
        public const int KilnWaves = 32;
        public const int KilnEarlyBossWave = 17;
        public const int KilnFirstTeaser = 24;
        public const int KilnSecondTeaser = 28;

        // The nests of Kiln Run, counted from 1: the river's own, where the fire walkers come up.
        private const int KilnRiver = 1;

        public const int HearthWaves = 32;
        public const int HearthEarlyBossWave = 18;
        public const int HearthFirstStriders = 4;
        private const int HearthLake = 1;

        public const int ShiftingWaves = 34;
        public const int ShiftingEarlyBossWave = 18;
        public const int ShiftingFirstTeaser = 24;
        public const int ShiftingSecondTeaser = 30;
        private const int ShiftingSandSea = 1;

        public const int SinkWaves = 34;
        public const int SinkEarlyBossWave = 19;
        public const int SinkFirstSinkhole = 13;
        public const int SinkSecondSinkhole = 22;

        // The nests of Sinkhole Basin, counted from 1: the sand pit west of the long road, then the two sinkholes in
        // the order they open (the generator writes a map's sinkholes after its nests).
        /// <summary>Medium's first raid keeps the whole-budget crowd: with more bodies its ground lean filled the far road
        /// past the heavy one (Round88nTests, the previews' rows).</summary>
        public const int SinkFirstLeaningRaid = 10;

        private const int SinkSandPit = 1;
        private const int SinkWestHole = 2;
        private const int SinkEastHole = 3;

        public const int CrossroadsWaves = 36;
        public const int CrossroadsEarlyBossWave = 20;
        public const int CrossroadsThirdFrontFrom = 5;
        private const int CrossroadsLavaPool = 1;
        private const int CrossroadsSandPit = 2;

        /// <summary>The walkers per difficulty (Easy to Psycho). Hard started at one; C2-L2 measured on seed 1: the sensible
        /// bot held Hard far past x1.25 on Kiln Run, Shifting Sea and Sinkhole Basin (raised) and lost Hearthbreak's lava
        /// road to an early swarm (lowered).</summary>
        public static readonly float[] KilnWalkers = { 2.21f, 2.21f, 3.63f, 3.16f };
        public static readonly float[] HearthWalkers = { 1.6f, 1.76f, 2.08f, 2.52f };
        public static readonly float[] ShiftingWalkers = { 3.36f, 3.36f, 3.6f, 3.46f };
        public static readonly float[] SinkWalkers = { 0.86f, 0.86f, 1.85f, 1.93f };
        public static readonly float[] CrossroadsWalkers = { 1.61f, 1.61f, 1.88f, 3.65f };

        /// <summary>Round rUPG stage 2 (2026-12-15): Hearthbreak measured for a player with the expected upgrades (see
        /// LevelSpecs.AshfallRaids); Medium was measured with its raids as they were, so they are thinned back.</summary>
        public static readonly float[] HearthRaids = { 1f, 0.57f, 1f, 1f };

        /// <summary>The last boss's share of its formula bar per difficulty: the boss ladder's lever (WaveFormulaTests).</summary>
        public static readonly float[] KilnLastBoss = { 3.1f, 4.2f, 4.92f, 4.02f };
        public static readonly float[] HearthLastBoss = { 1.39f, 3.55f, 2.92f, 2.4f };
        public static readonly float[] ShiftingLastBoss = { 2.91f, 3.48f, 3.31f, 4.47f };
        public static readonly float[] SinkLastBoss = { 1.31f, 2.62f, 2.5f, 2.91f };
        public static readonly float[] CrossroadsLastBoss = { 2.01f, 2.67f, 2.22f, 4.13f };

        /// <summary>Sinkhole Basin, round T9 (Remco's win of 2026-12-13): the two roads run side by side, so one cluster of
        /// guns holds both and only the sky asked for more. From Medium on the raids are larger, and the Sandreaver comes
        /// down the short track with a larger bar (SinkLastBoss) and reaches its second gate. Easy stays as it was.</summary>
        public static readonly float[] SinkRaids = { 1f, 1f, 1.55f, 1.6f };
        private static readonly BossRoute[] SinkBossRoutes = { BossRoute.MainGate, BossRoute.SecondRoad };

        // Ashen Crossroads: until its last third a plain wave walks two of the three roads, and the pair changes wave by
        // wave; a heavy wave and every wave from CrossroadsAllRoadsFrom walk all three (SplitFronts). The first waves
        // keep the long road and the sand's (start money opens two fronts).
        private const int CrossroadsAllRoadsFrom = 25;

        private static RoadSpec[] CrossroadsRotation(string rhythm)
        {
            MainRoads[] pairs = { MainRoads.First | MainRoads.Third, MainRoads.Second | MainRoads.Third, MainRoads.Both };
            var plan = new System.Collections.Generic.List<RoadSpec>();
            int turn = 0;
            for (int wave = 1; wave < CrossroadsAllRoadsFrom; wave++)
            {
                if (wave < CrossroadsThirdFrontFrom)
                {
                    plan.Add(OnRoads(wave, MainRoads.Both));
                    continue;
                }

                if (rhythm[(wave - 1) % rhythm.Length] == 'H')
                {
                    continue;
                }

                // The Hard boss walks the first road: its wave's pair holds that road.
                MainRoads pair = pairs[turn++ % pairs.Length];
                plan.Add(OnRoads(wave, wave == CrossroadsEarlyBossWave ? MainRoads.First | MainRoads.Third : pair));
            }

            return plan.ToArray();
        }

        private const string KilnRhythm = "PPRPHP" + "PRPPHP" + "RPPPHP" + "PRPHPP" + "RPPPHP" + "PP";
        private const string HearthRhythm = "PPRPHP" + "PRPPHR" + "PPPHPP" + "RPPPHP" + "PRPPHP" + "PP";
        private const string ShiftingRhythm = "PPRPHP" + "PRPPHP" + "RPPPHP" + "PRPHPP" + "RPPPHP" + "PRPP";
        private const string SinkRhythm = "PPRPHP" + "PRPPHP" + "PRPPHP" + "RPPHPP" + "RPPPHP" + "PRPP";
        private const string CrossroadsRhythm = "PPRPPH" + "PRPPHP" + "PRPPHP" + "RPPPHP" + "PRPPHP" + "RPPHPP";

        private static CampaignLevelSpec[] Ashen06To10 => new[]
        {
            // The river: one road that crosses a lava river twice on spans, a kill zone on each bank.
            new CampaignLevelSpec
            {
                Key = "C2_06",
                Name = "Kiln Run",
                Area = "Kiln run",
                Briefing = "A river of lava cuts the plain in two, and the road crosses it twice on old spans. Gates on the far bank and gates on the near one. Nothing we know can swim in that. Watch the river anyway.",
                Tint = AshenTint("C2_06"),
                Layout = new LayoutSpec
                {
                    // One road: in at the north-west, south over the first span, east along the far bank, north over
                    // the second span, east again and down to the base. The river runs from the west edge to past the
                    // second span, four cells wide; the banks beside both crossings are bare, so each crossing is a
                    // span. A pair of gates on the far bank's run and a pair past the second span: two kill zones, a
                    // river and more than a ground gun's double reach apart. The river's nest lies between the spans.
                    Key = "C2_06", Template = RoadTemplate.Hook, Seed = 206, Width = 44, Height = 24, Legs = 3, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 20), new Cell(10, 20), new Cell(10, 3), new Cell(24, 3), new Cell(24, 20), new Cell(34, 20),
                            new Cell(34, 11), new Cell(43, 11),
                        },
                        MainGateShares = new[] { 0.3678, 0.4368, 0.6322, 0.7241 },
                        Liquids = new[] { new LiquidRect("Fire", new Cell(0, 10), new Cell(30, 13)) },
                        BareGround = new[]
                        {
                            new Cell(8, 10), new Cell(8, 13), new Cell(11, 10), new Cell(11, 13),
                            new Cell(23, 10), new Cell(23, 13), new Cell(26, 10), new Cell(26, 13),
                        },
                        SecondLine = new[] { new Cell(37, 14), new Cell(39, 16), new Cell(37, 6), new Cell(39, 7) },
                        Nests = new[] { new Cell(17, 12) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Fire", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_06",
                    Waves = KilnWaves,
                    Budget = 14f, FinalBudget = 240f,
                    // Known creatures on a road that passes every gun twice: Skitter packs and loose runners, Prowler
                    // packs, Cragbacks, Rollers from wave 6, Emberbats out of the river. Six kinds with
                    // the Skyray; no plate heavier than a Cragback (the boss ladder, batch C2-L1).
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 8), Join("Prowler", 2, 1.9f, 1f, pack: 5), Join("Skitter", 3, 1.4f, LooseRunners, loose: true),
                        Join("Cragback", 4, 1.4f, 2.2f), Join("Roller", 6, 1.2f, 1.6f),
                        Join("Emberbat", 7, 1.3f, 1.3f, Nest, 8f, nest: KilnRiver),
                    },
                    // The level's surprise and the continent's first new creature: late in the level three fire walkers
                    // wade out of the river between the spans, and four of them four waves later (a nest never sends
                    // fewer than three: one stray behind the gate is no surprise). Outside the wave's
                    // budget, the same on every difficulty, on plain waves clear of both bosses and of every raid.
                    Teasers = new[] { TeaserFromNest("Slagstrider", KilnFirstTeaser, 3, KilnRiver), TeaserFromNest("Slagstrider", KilnSecondTeaser, 4, KilnRiver) },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 10, 21, 26, 7, 30, 15 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up, a heavy wave at 5, a peak at 11, the Roller King at 17 (Hard and Psycho), heavy waves
                    // at 22 and 29, the fire walkers at 24 and 28 and the Crystal Warlord on a plain last wave.
                    Rhythm = KilnRhythm,
                    Bosses = new[] { Boss(KilnWaves, "CrystalWarlord"), Boss(KilnEarlyBossWave, "RollerKing", Hard) },
                    WalkerShare = KilnWalkers,
                    Crowd = new[] { Crowd(1, KilnWaves, Medium, Medium, BatchTwoMediumCrowd) },
                    LastBossShare = KilnLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = DraftEarlyBoss,
                    // rUPG3 (ruling 299, Medium only): walkers wade out of the river between the spans, behind the far
                    // bank's gates, mixed so that one gun type does not hold them (the Slagstrider is the teaser here and stays on its waves).
                    Surprises = new[]
                    {
                        Surprise(14, Medium, Medium, FromNest(KilnRiver, "Prowler", 5, interval: 0.8f, delay: 3f), FromNest(KilnRiver, "Roller", 3, interval: 1f, delay: 6f)),
                        Surprise(19, Medium, Medium, FromNest(KilnRiver, "Skitter", 8, interval: 0.4f, delay: 3f), FromNest(KilnRiver, "Roller", 3, interval: 1f, delay: 5f), FromNest(KilnRiver, "Prowler", 5, interval: 0.8f, delay: 8f)),
                        Surprise(30, Medium, Medium, FromNest(KilnRiver, "Roller", 3, interval: 1f, delay: 3f), FromNest(KilnRiver, "Prowler", 5, interval: 0.8f, delay: 6f)),
                    },
                },
                Spans = new[]
                {
                    new SpanSpec { Road = 0, From = new Cell(10, 13), To = new Cell(10, 10) },
                    new SpanSpec { Road = 0, From = new Cell(24, 10), To = new Cell(24, 13) },
                },
                Look = Dressed("C2_06", AshenLook("C2_06", new Cell(17, 16))),
                RewardTower = AshenCryo.Tower,
                Source = AshenCryo.Source,
                Credit = AshenCryo.Credit,
                RewardStory = AshenCryo.RewardStory,
                Story = AshenStory("C2_06"),
                Money = AshenMoney + CrystalMoneyStep * 5,
                StartEnergy = FirstDroneByWaveThree,
            },

            // Two roads, one a causeway through a lava lake; the fire walkers as troops, the Cryo Turret's first level.
            new CampaignLevelSpec
            {
                Key = "C2_07",
                Name = "Hearthbreak",
                Area = "Hearthbreak",
                Briefing = "The old hearth has broken open: a lake of lava along the north, and a causeway straight through it. The long road winds over the cinder south of it. The fire walkers use both. Dr. Voss has something cold for them.",
                Tint = AshenTint("C2_07"),
                Layout = new LayoutSpec
                {
                    // Two fronts: the long road winds over the cinder in the south half (down, east, up, east, and up
                    // to the last leg), a pair of gates on its second column and one past it; the causeway runs along
                    // the north through the lava lake, which opens round a shelf of rock in its middle where the
                    // causeway's two gates stand, and joins seven cells before the base. The lake's nest lies in its
                    // west half.
                    Key = "C2_07", Template = RoadTemplate.LateJoin, Seed = 207, Width = 44, Height = 24, Legs = 3, Gates = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 11), new Cell(7, 11), new Cell(7, 3), new Cell(18, 3), new Cell(18, 11), new Cell(29, 11),
                            new Cell(29, 3), new Cell(36, 3), new Cell(36, 12), new Cell(43, 12),
                        },
                        SecondRoad = new[] { new Cell(0, 20), new Cell(41, 20), new Cell(41, 12) },
                        MainGateShares = new[] { 0.3951, 0.5132, 0.642 },
                        SecondGateShares = new[] { 0.3774, 0.4906 },
                        Liquids = new[]
                        {
                            new LiquidRect("Fire", new Cell(0, 15), new Cell(12, 23)),
                            new LiquidRect("Fire", new Cell(28, 16), new Cell(36, 23)),
                        },
                        // The causeway's shoulders inside the lake are bare ground (a liquid keeps off a road, so a gun
                        // could stand in the lake beside it); the field draws them as lava (ApplyCausewayWater).
                        BareGround = new[]
                        {
                            new Cell(0, 21), new Cell(12, 21), new Cell(0, 18), new Cell(12, 18),
                            new Cell(28, 21), new Cell(36, 21), new Cell(28, 18), new Cell(36, 18),
                        },
                        SecondLine = new[] { new Cell(31, 13), new Cell(33, 15), new Cell(40, 6), new Cell(41, 8) },
                        Nests = new[] { new Cell(6, 17) },
                        ApproachFlats = string.Empty,
                        NorthAirVia = new[] { new Cell(22, 22), new Cell(41, 21) },
                        SouthAirVia = new[] { new Cell(24, 6), new Cell(41, 3) },
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Fire", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_07",
                    Waves = HearthWaves,
                    SplitFronts = true,
                    FrontGround = new[] { 81f, 49f },
                    AirRouteFronts = new[] { 1, 0 },
                    Budget = 14f, FinalBudget = 245f,
                    // The fire walkers' level: Slagstriders from wave 4, fast and soft, on both roads. Skitter
                    // packs and Prowler packs keep the splash guns in the plan, Cragbacks the slug, Emberbats come out
                    // of the lake. Six kinds with the Skyray.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.2f, 0.4f, pack: 8), Join("Prowler", 2, 1.6f, 1f, pack: 5), Join("Cragback", 3, 1.3f, 2.2f),
                        Join("Slagstrider", HearthFirstStriders, 3.2f, 1.1f), Join("Skitter", 5, 1.2f, LooseRunners, loose: true),
                        Join("Emberbat", 7, 1.3f, 1.3f, Nest, 8f, nest: HearthLake),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 10, 21, 27, 7, 24, 15 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up, a heavy wave at 5, a peak at 11, the Brood Mother at 18 (Hard and Psycho), heavy waves
                    // at 16, 23 and 29 and the Kilnstrider, the great fire walker, on a plain last wave.
                    Rhythm = HearthRhythm,
                    Bosses = new[] { Boss(HearthWaves, "Kilnstrider"), Boss(HearthEarlyBossWave, "BroodMother", Hard) },
                    AirRaidScale = HearthRaids,
                    WalkerShare = HearthWalkers,
                    LastBossShare = HearthLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = DraftEarlyBoss,
                },
                LastBossRaisedOnPurpose = true,
                LastBossRaisedReason = "Measured for a player with the expected upgrades: on its formula bar the Kilnstrider fell in under half a minute, and a level boss has to threaten the gates.",
                Look = Dressed("C2_07", AshenLook("C2_07", new Cell(20, 16))),
                Story = AshenStory("C2_07"),
                Money = AshenMoney + CrystalMoneyStep * 6,
                StartEnergy = FirstDroneByWaveThree,
            },

            // One long road in square waves over dune ridges; quicksand fills every second bay.
            new CampaignLevelSpec
            {
                Key = "C2_08",
                Name = "Shifting Sea",
                Area = "Shifting sea",
                Briefing = "A sea of dunes, and it moves. One long road rides the ridges in square bends; the bays between are quicksand, and nothing stands on quicksand. Build on the ridges. Something out here digs.",
                Tint = AshenTint("C2_08"),
                Layout = new LayoutSpec
                {
                    // One road in four columns: in at the west, up, east, down the second column, east, up the third,
                    // east, and down the fourth to the base's leg. Quicksand fills the bay south of the first ridge and
                    // the bay north of the second, so the build ground alternates sides. A pair of gates round the
                    // foot of the second column and a pair round the head of the third: two kill zones.
                    Key = "C2_08", Template = RoadTemplate.Hook, Seed = 208, Width = 44, Height = 24, Legs = 5, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 12), new Cell(6, 12), new Cell(6, 20), new Cell(15, 20), new Cell(15, 4), new Cell(24, 4),
                            new Cell(24, 20), new Cell(33, 20), new Cell(33, 10), new Cell(43, 10),
                        },
                        MainGateShares = new[] { 0.3656, 0.4731, 0.6129, 0.7312 },
                        Liquids = new[]
                        {
                            new LiquidRect("Sand", new Cell(0, 0), new Cell(11, 8)),
                            new LiquidRect("Sand", new Cell(18, 9), new Cell(21, 23)),
                            new LiquidRect("Sand", new Cell(27, 0), new Cell(31, 15)),
                        },
                        SecondLine = new[] { new Cell(36, 13), new Cell(38, 15), new Cell(36, 5), new Cell(38, 6) },
                        Nests = new[] { new Cell(1, 6) },
                        ApproachFlats = "Sand",
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Sand", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_08",
                    Waves = ShiftingWaves,
                    Budget = 15f, FinalBudget = 250f,
                    // The dunes' own: Rollers early and often, Skitter packs and loose runners, Prowler packs, Cragbacks, Dustbats out of the sand sea. Six kinds with the Skyray.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 8), Join("Roller", 2, 1.5f, 1.6f), Join("Prowler", 3, 1.8f, 1f, pack: 5),
                        Join("Skitter", 4, 1.3f, LooseRunners, loose: true), Join("Cragback", 6, 1.4f, 2.2f),
                        Join("Dustbat", 7, 1.3f, 1.4f, Nest, 8f, nest: ShiftingSandSea),
                    },
                    // The second new creature: two diggers walk in late in the level and go under on the first ridge,
                    // and three six waves later. Outside the wave's budget, the same on every difficulty.
                    Teasers = new[] { Teaser("Siftjaw", ShiftingFirstTeaser, 2), Teaser("Siftjaw", ShiftingSecondTeaser, 3) },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 10, 21, 27, 7, 32, 15 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up, a heavy wave at 5, a peak at 11, the Pack Alpha at 18 (Hard and Psycho), heavy waves at
                    // 22 and 29, the diggers at 24 and 30 and the Roller King on a plain last wave.
                    Rhythm = ShiftingRhythm,
                    Bosses = new[] { Boss(ShiftingWaves, "RollerKing"), Boss(ShiftingEarlyBossWave, "PackAlpha", Hard) },
                    WalkerShare = ShiftingWalkers,
                    Crowd = new[] { Crowd(1, ShiftingWaves, Medium, Medium, BatchTwoMediumCrowd) },
                    LastBossShare = ShiftingLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = DraftEarlyBoss,
                    // rUPG3 (ruling 299, Medium only): mixed packs out of the sand sea while the road's wave is still
                    // walking (no diggers: the Siftjaw is this level's teaser and walks on its teaser waves only).
                    Surprises = new[]
                    {
                        Surprise(16, Medium, Medium, FromNest(ShiftingSandSea, "Prowler", 5, interval: 0.8f, delay: 3f), FromNest(ShiftingSandSea, "Roller", 3, interval: 1f, delay: 6f)),
                        Surprise(26, Medium, Medium, FromNest(ShiftingSandSea, "Skitter", 8, interval: 0.4f, delay: 3f), FromNest(ShiftingSandSea, "Prowler", 5, interval: 0.8f, delay: 5f), FromNest(ShiftingSandSea, "Roller", 3, interval: 1f, delay: 8f)),
                        Surprise(31, Medium, Medium, FromNest(ShiftingSandSea, "Roller", 4, interval: 1f, delay: 3f), FromNest(ShiftingSandSea, "Prowler", 5, interval: 0.8f, delay: 6f)),
                    },
                },
                Look = Dressed("C2_08", AshenLook("C2_08", new Cell(10, 16))),
                Story = AshenStory("C2_08"),
                Money = AshenMoney + CrystalMoneyStep * 7,
                StartEnergy = FirstDroneByWaveThree,
            },

            // Two roads and two sinkholes that break open behind the long road's first gate: three fronts.
            new CampaignLevelSpec
            {
                Key = "C2_09",
                Name = "Sinkhole Basin",
                Area = "Sinkhole basin",
                Briefing = "A dry basin with two roads through it. The ground between them is hollow: the survey reads two voids under the long road's first bend, behind our forward gate. If they open, the diggers come up inside the line.",
                Tint = AshenTint("C2_09"),
                Layout = new LayoutSpec
                {
                    // Three fronts: the long road comes in at the north-west, drops down the first column, runs east
                    // along the basin floor (its first gate there), climbs the second column (its second gate) and
                    // crosses the north to the last leg (its third); the track runs along the south edge with a pair
                    // of gates and joins three cells before the base. Two sinkholes inside the long road's U, both
                    // behind its first gate and before its second: one front of their own, held by the second gate.
                    Key = "C2_09", Template = RoadTemplate.LateJoin, Seed = 209, Width = 44, Height = 24, Legs = 3, Gates = 5, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 20), new Cell(13, 20), new Cell(13, 7), new Cell(27, 7), new Cell(27, 18), new Cell(36, 18),
                            new Cell(36, 11), new Cell(43, 11),
                        },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(40, 2), new Cell(40, 11) },
                        MainGateShares = new[] { 0.3919, 0.6081, 0.7297 },
                        SecondGateShares = new[] { 0.4038, 0.5192 },
                        Liquids = new[] { new LiquidRect("Sand", new Cell(2, 9), new Cell(8, 16)) },
                        SecondLine = new[] { new Cell(38, 16), new Cell(40, 18), new Cell(32, 12), new Cell(34, 13) },
                        Nests = new[] { new Cell(5, 12) },
                        ApproachFlats = string.Empty,
                        NorthAirVia = new[] { new Cell(20, 21), new Cell(41, 20) },
                        SouthAirVia = new[] { new Cell(24, 4), new Cell(42, 5) },
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Sand", 1) },
                    Sinkholes = new[]
                    {
                        new LayoutSinkhole(new Cell(19, 10), "Sand", SinkFirstSinkhole),
                        new LayoutSinkhole(new Cell(23, 10), "Sand", SinkSecondSinkhole),
                    },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_09",
                    Waves = SinkWaves,
                    SplitFronts = true,
                    FrontGround = new[] { 77f, 49f },
                    AirRouteFronts = new[] { 0, 1 },
                    Budget = 15f, FinalBudget = 255f,
                    // The diggers' level: Siftjaws on the roads from wave 4, and out of each sinkhole from the
                    // wave it opens. Skitter packs, Prowler packs and Rollers round them, Cragbacks for the slug,
                    // Dustbats out of the sand pit. Six kinds with the Skyray.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.2f, 0.4f, pack: 8), Join("Prowler", 2, 1.6f, 1f, pack: 5), Join("Roller", 3, 1.2f, 1.6f),
                        // rTUN: Siftjaws did most of the base damage of the lost Medium runs and lighter walkers did not move the loss:
                        // Easy and Medium meet fewer diggers at the gate and out of the sinkholes (their share goes to the other troops).
                        Join("Siftjaw", 4, 1f, 1.2f, maxDifficulty: Medium), Join("Siftjaw", 4, 2.8f, 1.2f, minDifficulty: Hard), Join("Cragback", 6, 1.3f, 2.2f),
                        // Loose runners make up on one front what a whole pack puts on the other (a leaning wave is dealt by threat).
                        Join("Skitter", 5, 0.6f, LooseRunners, loose: true),
                        Join("Dustbat", 8, 1.2f, 1.4f, Nest, 8f, nest: SinkSandPit),
                    },
                    // What the sinkholes send is written wave by wave (a troop's share of a small budget left them
                    // silent for waves on end): the west one from the wave it opens, the east one from its own, both
                    // together near the end. Off the raids, the swarms and both boss waves.
                    Surprises = new[]
                    {
                        // rTUN: Easy and Medium, about 0.6 of the diggers (first entry that applies wins).
                        Surprise(SinkFirstSinkhole, 0, Medium, FromNest(SinkWestHole, "Siftjaw", 2, interval: 1.2f, delay: 5f)),
                        Surprise(18, 0, Medium, FromNest(SinkWestHole, "Siftjaw", 2, interval: 1.2f, delay: 5f)),
                        Surprise(21, 0, Medium, FromNest(SinkWestHole, "Siftjaw", 3, interval: 1.2f, delay: 5f)),
                        Surprise(SinkSecondSinkhole, 0, Medium, FromNest(SinkEastHole, "Siftjaw", 2, interval: 1.2f, delay: 5f)),
                        Surprise(24, 0, Medium, FromNest(SinkWestHole, "Siftjaw", 3, interval: 1.2f, delay: 5f), FromNest(SinkEastHole, "Prowler", 5, interval: 1f, delay: 8f)),
                        Surprise(26, 0, Medium, FromNest(SinkEastHole, "Siftjaw", 3, interval: 1.2f, delay: 5f)),
                        Surprise(30, 0, Medium, FromNest(SinkWestHole, "Siftjaw", 3, interval: 1.2f, delay: 5f), FromNest(SinkEastHole, "Siftjaw", 3, interval: 1.2f, delay: 8f)),
                        Surprise(31, 0, Medium, FromNest(SinkEastHole, "Siftjaw", 4, interval: 1.2f, delay: 5f), FromNest(SinkWestHole, "Prowler", 6, interval: 1f, delay: 8f)),
                        Surprise(33, 0, Medium, FromNest(SinkWestHole, "Siftjaw", 4, interval: 1.2f, delay: 5f), FromNest(SinkEastHole, "Siftjaw", 4, interval: 1.2f, delay: 8f)),
                        Surprise(SinkFirstSinkhole, FromNest(SinkWestHole, "Siftjaw", 4, interval: 1.2f, delay: 5f)),
                        Surprise(15, FromNest(SinkWestHole, "Skitter", 8, interval: 0.4f, delay: 5f)),
                        Surprise(18, FromNest(SinkWestHole, "Siftjaw", 4, interval: 1.2f, delay: 5f)),
                        Surprise(21, FromNest(SinkWestHole, "Siftjaw", 5, interval: 1.2f, delay: 5f)),
                        Surprise(SinkSecondSinkhole, FromNest(SinkEastHole, "Siftjaw", 4, interval: 1.2f, delay: 5f)),
                        Surprise(24, FromNest(SinkWestHole, "Siftjaw", 5, interval: 1.2f, delay: 5f), FromNest(SinkEastHole, "Prowler", 5, interval: 1f, delay: 8f)),
                        Surprise(26, FromNest(SinkEastHole, "Siftjaw", 5, interval: 1.2f, delay: 5f)),
                        Surprise(27, FromNest(SinkWestHole, "Skitter", 10, interval: 0.4f, delay: 5f)),
                        Surprise(30, FromNest(SinkWestHole, "Siftjaw", 5, interval: 1.2f, delay: 5f), FromNest(SinkEastHole, "Siftjaw", 5, interval: 1.2f, delay: 8f)),
                        Surprise(31, FromNest(SinkEastHole, "Siftjaw", 6, interval: 1.2f, delay: 5f), FromNest(SinkWestHole, "Prowler", 6, interval: 1f, delay: 8f)),
                        Surprise(33, FromNest(SinkWestHole, "Siftjaw", 6, interval: 1.2f, delay: 5f), FromNest(SinkEastHole, "Siftjaw", 6, interval: 1.2f, delay: 8f)),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 10, 20, 28, 7, 25, 16 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirRaidScale = SinkRaids,
                    // rTUN: no loose Skyrays between the raids on Easy and Medium (Skyrays did 45 % of the lost Medium run's base damage).
                    AirSprinkleFrom = Hard,
                    // Build-up, a heavy wave at 5, a peak at 11, the first sinkhole at 13, the Roller King at 19 (Hard
                    // and Psycho), the second sinkhole at 22, heavy waves at 23 and 29 and the Sandreaver on a plain
                    // last wave.
                    Rhythm = SinkRhythm,
                    Bosses = new[] { Boss(SinkWaves, "Sandreaver", 0, SinkBossRoutes), Boss(SinkEarlyBossWave, "RollerKing", Hard) },
                    WalkerShare = SinkWalkers,
                    Crowd = new[] { Crowd(SinkFirstLeaningRaid, SinkFirstLeaningRaid, Medium, Medium, 1f), Crowd(1, SinkWaves, Medium, Medium, BatchThreeMediumCrowd) },
                    LastBossShare = SinkLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = DraftEarlyBoss,
                },
                LastBossRaisedOnPurpose = true,
                LastBossRaisedReason = "One cluster of guns holds both roads here, so the boss needs the larger bar to reach the second gate.",
                Look = Dressed("C2_09", AshenLook("C2_09", new Cell(20, 14))),
                RewardHeroPerk = "Perk_ChargedSlash",
                Credit = "A capacitor in the blade's grip, from engineering",
                RewardStory = "Engineering fitted a capacitor into the grip of Spencer's blade: hold it, and the next cut goes through everything in front of him.",
                Story = AshenStory("C2_09"),
                Money = AshenMoney + CrystalMoneyStep * 8,
                StartEnergy = FirstDroneByWaveThree,
            },

            // Three roads: fire on the north flank, sand on the south, everything the continent has shown so far.
            new CampaignLevelSpec
            {
                Key = "C2_10",
                Name = "Ashen Crossroads",
                Area = "Ashen crossroads",
                Briefing = "Three roads meet in front of the base: the long one through the middle, one past a lava pool in the north, one along the quicksand in the south. Fire walkers and diggers, together. Our money opens two fronts; hold the third yourself.",
                Tint = AshenTint("C2_10"),
                Layout = new LayoutSpec
                {
                    // Three fronts on the tallest grid: the long road winds through the middle band in three humps,
                    // two gates round its second hump; the sand's road runs along the south edge with a pair of gates,
                    // the fire's along the north edge with one. The three meet only on the last stretch (89 % and
                    // 95 % of the long road). A lava pool north of the first hump, quicksand south of the second.
                    Key = "C2_10", Template = RoadTemplate.LateJoin, Seed = 210, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 13), new Cell(6, 13), new Cell(6, 18), new Cell(13, 18), new Cell(13, 7), new Cell(20, 7),
                            new Cell(20, 18), new Cell(27, 18), new Cell(27, 13), new Cell(43, 13),
                        },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(35, 2), new Cell(35, 13) },
                        ThirdRoad = new[] { new Cell(0, 23), new Cell(40, 23), new Cell(40, 13) },
                        MainGateShares = new[] { 0.44, 0.5733 },
                        SecondGateShares = new[] { 0.463, 0.5926 },
                        ThirdGateShares = new[] { 0.5385 },
                        Liquids = new[]
                        {
                            new LiquidRect("Fire", new Cell(0, 15), new Cell(4, 20)),
                            new LiquidRect("Sand", new Cell(15, 4), new Cell(18, 5)),
                        },
                        SecondLine = new[] { new Cell(37, 16), new Cell(38, 17), new Cell(30, 8), new Cell(31, 9) },
                        Nests = new[] { new Cell(2, 18), new Cell(16, 4) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Fire", 1), new NestCount("Sand", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C2_10",
                    Waves = CrossroadsWaves,
                    SplitFronts = true,
                    ExtraRoads = new[] { LayoutChecks.ThirdRoadPath },
                    FrontGround = new[] { 53f, 41f, 19f },
                    Budget = 15f, FinalBudget = 260f,
                    // Fire and sand together: Slagstriders and Siftjaws from the first act, Skitter
                    // packs and Prowler packs round them, Cragbacks for the slug. The bats of both elements come out of
                    // their nests as the level's own surprises; no plain wave carries Skyrays.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 8), Join("Prowler", 2, 1.6f, 1f, pack: 5), Join("Slagstrider", 3, 2.2f, 1.1f),
                        Join("Siftjaw", 6, 2.2f, 1.2f), Join("Cragback", 9, 1.3f, 2.2f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 16, 26, 33, 9, 30 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 4,
                    // Build-up on two fronts, the third joins at 5 in rotation, heavy waves at 6, 11, 17, 23 and 29, the
                    // Sandreaver at 20 (Hard and Psycho), all three fronts from 25 and the Kilnstrider on a plain last wave.
                    Rhythm = CrossroadsRhythm,
                    Bosses = new[] { Boss(CrossroadsWaves, "Kilnstrider"), Boss(CrossroadsEarlyBossWave, "Sandreaver", Hard) },
                    WalkerShare = CrossroadsWalkers,
                    Crowd = new[] { Crowd(1, CrossroadsWaves, Medium, Medium, BatchTwoMediumCrowd) },
                    LastBossShare = CrossroadsLastBoss,
                    EarlyBossShare = DraftEarlyBoss,
                    RoadPlan = CrossroadsRotation(CrossroadsRhythm),
                    Surprises = new[]
                    {
                        Surprise(7, FromNest(CrossroadsLavaPool, "Emberbat", 3, interval: 1.3f, delay: 4f)),
                        Surprise(12, FromNest(CrossroadsSandPit, "Dustbat", 4, interval: 1.2f, delay: 4f)),
                        Surprise(18, FromNest(CrossroadsLavaPool, "Emberbat", 4, interval: 1.3f, delay: 4f)),
                        // rUPG3 (ruling 299, Medium only): walkers come up with the bats (flyers over a ground push).
                        Surprise(22, Medium, Medium, FromNest(CrossroadsSandPit, "Dustbat", 5, interval: 1.2f, delay: 4f), FromNest(CrossroadsLavaPool, "Emberbat", 4, interval: 1.3f, delay: 7f), FromNest(CrossroadsSandPit, "Siftjaw", 3, interval: 1.2f, delay: 5f)),
                        Surprise(22, FromNest(CrossroadsSandPit, "Dustbat", 5, interval: 1.2f, delay: 4f), FromNest(CrossroadsLavaPool, "Emberbat", 4, interval: 1.3f, delay: 7f)),
                        Surprise(28, Medium, Medium, FromNest(CrossroadsLavaPool, "Emberbat", 5, interval: 1.3f, delay: 4f), FromNest(CrossroadsLavaPool, "Slagstrider", 3, interval: 1.1f, delay: 6f), FromNest(CrossroadsSandPit, "Prowler", 5, interval: 0.8f, delay: 8f)),
                        Surprise(28, FromNest(CrossroadsLavaPool, "Emberbat", 5, interval: 1.3f, delay: 4f)),
                        Surprise(32, Medium, Medium, FromNest(CrossroadsSandPit, "Dustbat", 6, interval: 1.2f, delay: 4f), FromNest(CrossroadsLavaPool, "Emberbat", 5, interval: 1.3f, delay: 7f), FromNest(CrossroadsLavaPool, "Slagstrider", 4, interval: 1.1f, delay: 5f), FromNest(CrossroadsSandPit, "Siftjaw", 3, interval: 1.2f, delay: 6f)),
                        Surprise(32, FromNest(CrossroadsSandPit, "Dustbat", 6, interval: 1.2f, delay: 4f), FromNest(CrossroadsLavaPool, "Emberbat", 5, interval: 1.3f, delay: 7f)),
                    },
                },
                Look = Dressed("C2_10", AshenLook("C2_10", new Cell(31, 20))),
                Story = AshenStory("C2_10"),
                Money = AshenMoney + CrystalMoneyStep * 9,
                StartEnergy = FirstDroneByWaveThree,
            },
        };
    }
}

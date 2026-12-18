using Game.Balance;
using Game.Levels;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Northern Crown, levels 11 to 15 (draft C3-P3; PLAN_C3 section 2). Level 11 is two roads on a cliff shelf with the
    /// flocks over the drop beside them, level 12 a basin whose roosts empty in turns, level 13 snow fields split by heat,
    /// level 14 a ring of old stones with a door on three sides, level 15 a strait whose black ice breaks and freezes again.
    /// </summary>
    public static partial class LevelSpecs
    {
        public const int GaleWaves = 40;
        public const int GaleFlockWave = 33;
        public const int FlockfallWaves = 44;
        public const int KilnCracksWaves = 42;
        public const int KilnSplitWave = 15;
        public const int BrokenRingWaves = 46;
        public const int BlackIceWaves = 48;
        public const int BrokenRingFirstBurrow = 13;
        public const int BrokenRingSecondBurrow = 24;
        public const int BrokenRingThreeSides = 20;
        public const int BrokenRingPlateReturns = 32;
        public const int BlackIceBreaks = 20;
        public const int BlackIceTeaserWave = 37;
        public const int GaleFirstBurrow = 10;
        public const int GaleSecondBurrow = 18;
        public const int FlockfallFirstRoost = 6;
        public const int FlockfallSecondRoost = 16;
        public const int FlockfallThirdRoost = 30;
        public const int KilnWeaverWave = 31;
        public const int KilnSecondSplit = 26;
        public const int BlackIceHeavyFrom = 17;
        public const int BlackIceWeaverWave = 32;
        public const int BlackIceFirstBurrow = 14;

        // The first flyers of each level (a raid, a flock in a walking wave or a roost that wakes): the air warning plays two waves before.
        public const int GaleFirstFlyers = 5;
        public const int GaleFirstRaid = 7;
        public const int FlockfallFirstRaid = 10;
        public const int KilnFirstRaid = 8;
        public const int BrokenRingFirstRaid = 10;
        public const int BlackIceFirstRaid = 8;

        /// <summary>The wave the black ice has closed again and all three roads are open. Needs a second window per road (DESIGNS.md 3); until that is built it lies after the last wave.</summary>
        public const int BlackIceRefreezes = BlackIceWaves + 1;

        // ---- HEALTH, one line per level: filled in by the round that measures the common health rule (rUPG) ----------
        // Walkers, last boss, early boss; Easy to Psycho. The level's scalar is its line in
        // Tools/PlayTest/wave_tuning.txt (proposed lines: rC3P3/specs/wave_tuning_11_15.txt). Nothing else on these levels holds a health number.
        // C3-H4: the last bosses stand above level 10's on the test's ladder (Easy 4990, Medium 12130, Hard 12458, Psycho 26635) and rise each level.
        private static readonly HealthSlot GaleHealth = new HealthSlot(new[] { 1.25f, 1.65f, 2.0f, 2.9f }, 1.81f, 3.05f, 2.57f, 3.73f);
        private static readonly HealthSlot FlockfallHealth = new HealthSlot(new[] { 1.8f, 1.95f, 2.35f, 4.1f }, 1.74f, 2.93f, 2.46f, 3.57f);
        private static readonly HealthSlot KilnHealth = new HealthSlot(new[] { 1.44f, 1.44f, 1.47f, 2.7f }, 1.67f, 2.82f, 2.36f, 3.42f);
        private static readonly HealthSlot BrokenRingHealth = new HealthSlot(new[] { 2.15f, 2.8f, 3.5f, 4.2f }, 1.62f, 2.71f, 2.27f, 3.29f);
        private static readonly HealthSlot BlackIceHealth = new HealthSlot(new[] { 0.77f, 1.0f, 2.15f, 3.0f }, 1.56f, 2.62f, 2.19f, 3.17f);

        private sealed class HealthSlot
        {
            public readonly float[] Walkers;
            public readonly float[] LastBoss;
            public readonly float[] EarlyBoss = { 1f, 1f, 1f, 1f };

            public HealthSlot(float[] walkers, params float[] lastBoss)
            {
                Walkers = walkers;
                LastBoss = lastBoss;
            }
        }

        private const float DenseFlock = 0.3f;

        // C3-H4: Broken Ring's Medium and Hard waves spend more than their budget (more creatures at the same health).
        private const float BrokenRingMediumCrowd = 1.2f;
        private const float BrokenRingHardCrowd = 1.3f;

        // rRED: the loose Skitters of the quick waves (16-31) walk closer together than LooseRunners. At one a second the
        // stream of 2.6 weight, with the crowd, made ground waves of up to 76 s, longer than the Chrono Field lasts
        // (ProjectGenerator.ChronoFieldSeconds, Round88aFeelTests). The same bodies, a shorter wave.
        private const float BrokenRingRunners = 0.7f;

        // C3-H4: Gale Shelf's Psycho waves, once their packs were small, need more bodies, not only more health.
        private const float GalePsychoCrowd = 1.2f;

        // Flocks of small flyers: larger raids than a raid of Skyrays, because each flyer is light.
        private static readonly float[] FlockRaids = { 0.8f, 0.8f, 1.6f, 1.4f };

        // Level 12: the west road loops over the north-west roost and runs east into the base; the low gap joins it there.
        private static readonly Cell[] FlockfallWest =
        {
            new Cell(0, 18), new Cell(4, 18), new Cell(4, 24), new Cell(20, 24), new Cell(20, 18), new Cell(9, 18), new Cell(9, 13), new Cell(22, 13),
        };

        // Level 14: the west road winds through the south-west and comes in at the west door.
        private static readonly Cell[] BrokenRingWest =
        {
            new Cell(0, 1), new Cell(17, 1), new Cell(17, 7), new Cell(3, 7), new Cell(3, 13), new Cell(21, 13),
        };

        private static readonly Cell[] BrokenRingEast =
            SplitBaseRoad(BrokenRingWest, 2, new Cell(43, 23), new Cell(32, 23), new Cell(32, 18), new Cell(40, 18), new Cell(40, 2), new Cell(30, 2), new Cell(30, 7), new Cell(34, 7), new Cell(34, 12));

        private static CampaignLevelSpec[] North11To15 => new[]
        {
            new CampaignLevelSpec
            {
                Key = "C3_11", Name = "Gale Shelf", Area = "Gale shelf",
                Briefing = "Two roads on a shelf of rock, and nothing but wind between them. Guns on one road do not see the other. The flocks ride the updraught over the drop, so look up before you look down.",
                Tint = "Stone",
                Layout = new LayoutSpec
                {
                    Key = "C3_11", Template = RoadTemplate.LateJoin, Seed = 311, Width = 44, Height = 26, Legs = 5, Gates = 4, MaxFronts = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 23), new Cell(8, 23), new Cell(8, 14), new Cell(19, 14), new Cell(19, 23), new Cell(30, 23), new Cell(30, 15), new Cell(37, 15), new Cell(37, 10), new Cell(43, 10),
                        },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(13, 2), new Cell(13, 6), new Cell(25, 6), new Cell(25, 2), new Cell(40, 2), new Cell(40, 10) },
                        MainGateShares = new[] { 0.43, 0.58 },
                        SecondGateShares = new[] { 0.4, 0.66 },
                        Liquids = new[] { new LiquidRect("Stone", new Cell(3, 10), new Cell(27, 12)) },
                        SecondLine = new[] { new Cell(32, 10), new Cell(34, 12), new Cell(35, 5), new Cell(37, 6) },
                        NorthAirVia = new[] { new Cell(14, 19), new Cell(32, 20), new Cell(41, 20) },
                        SouthAirVia = new[] { new Cell(19, 4), new Cell(34, 1), new Cell(41, 1) },
                        ApproachFlats = string.Empty, MinGateGroups = 2, Flip = true,
                    },
                    Terrain = new TerrainShare[0],
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(24, 20), "Ice", GaleFirstBurrow), new LayoutSinkhole(new Cell(13, 18), "Ice", GaleSecondBurrow) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_11", Waves = GaleWaves, SplitFronts = true, FrontGround = new[] { 50f, 49f }, AirRouteFronts = new[] { 0, 1 },
                    Budget = 30f, FinalBudget = 380f,
                    Troops = new[]
                    {
                        // Plate under the flocks from the third wave on; then the diggers, the stampede, and huddles for the last quarter. Packs stay small so a leaning wave sends its share down the heavy road (Round88m lean).
                        Join("Prowler", 1, 2f, 0.9f, pack: 2), Join("Skitter", 1, 1f, 0.34f, pack: 8, lastWave: 16), Join(ProjectGenerator.ShardbackId, 3, 5f, 2.4f, pack: 1),
                        // rTUN: Frostbats did all the base damage of the lost Medium run (wave 11): on Easy and Medium the flock joins three
                        // waves later, smaller and lighter.
                        Join("Frostbat", GaleFirstFlyers + 3, 0.5f, DenseFlock, pack: 4, maxDifficulty: Medium), Join("Frostbat", GaleFirstFlyers, 1.2f, DenseFlock, pack: 6, minDifficulty: Hard), Join(ProjectGenerator.SiftjawId, 11, 2f, 1f), Join("Roller", 19, 2.2f, 1.1f, pack: 3, lastWave: 34),
                        Join(ProjectGenerator.ShiverlingId, 26, 3f, 0.22f, pack: 4),
                    },
                    Flyer = "Frostbat", FlyerInterval = DenseFlock, AirWaves = new[] { GaleFirstRaid, 15, 24, GaleFlockWave, 12 }, AirWavesPerDifficulty = new[] { 3, 4, 4, 5 }, AirSprinkleFrom = 1, AirRaidScale = FlockRaids,
                    Rhythm = "PPRPHP" + "PPRPHP" + "PPPPHP" + "PRPPHP" + "PPRPHP" + "PPPPHP" + "PRPP",
                    Bosses = new[] { Boss(GaleWaves, "SkySovereign"), Boss(21, "StormMatriarch", Hard) },
                    // Both burrows are on the north road: the south road has the length, the north road the ambushes.
                    Surprises = new[]
                    {
                        Surprise(GaleFirstBurrow, FromNest(1, ProjectGenerator.SiftjawId, 5, interval: 0.9f, delay: 4f)),
                        Surprise(GaleSecondBurrow, FromNest(2, "Roller", 6, interval: 0.8f, delay: 4f)),
                        Surprise(27, FromNest(1, ProjectGenerator.ShardbackId, 4, interval: 2f, delay: 4f)),
                        Surprise(36, FromNest(1, "Roller", 6, interval: 0.8f, delay: 4f), FromNest(2, ProjectGenerator.SiftjawId, 6, interval: 0.9f, delay: 9f)),
                    },
                    Crowd = new[] { Crowd(1, GaleWaves, Psycho, Psycho, GalePsychoCrowd) },
                    WalkerShare = GaleHealth.Walkers, LastBossShare = GaleHealth.LastBoss, EarlyBossShare = GaleHealth.EarlyBoss,
                    // C3-H4: the burrow of wave 10 took the whole Medium-to-Psycho budget, which left that leaning wave no walkers on the roads.
                    AuthoredShare = AuthoredEscortShare,
                },
                Look = Dressed("C3_11", NorthLook("C3_11", new Cell(4, 18))),
                RewardRecipe = NorthRecipeOf("C3_11").Id, Source = NorthRecipeOf("C3_11").Source, Credit = NorthRecipeOf("C3_11").Credit,
                RewardStory = NorthRecipeOf("C3_11").RewardStory,
                Story = NorthStory("C3_11"),
                Money = NorthMoney + CrystalMoneyStep * 10, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_12", Name = "Flockfall Basin", Area = "Flockfall basin",
                Briefing = "A snow basin with three roosts on its rim, and our base at the bottom. Two roads come in at the west door, one at the east. All three are asleep. They do not wake together.",
                Tint = "Snow",
                Layout = new LayoutSpec
                {
                    Key = "C3_12", Template = RoadTemplate.LateJoin, Seed = 312, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = FlockfallWest,
                        SecondRoad = SplitBaseRoad(FlockfallWest, 2, new Cell(43, 24), new Cell(25, 24), new Cell(25, 18), new Cell(40, 18), new Cell(40, 5), new Cell(29, 5), new Cell(29, 12)),
                        ThirdRoad = new[] { new Cell(0, 2), new Cell(5, 2), new Cell(5, 9), new Cell(11, 9), new Cell(11, 2), new Cell(17, 2), new Cell(17, 13) },
                        SplitBase = true,
                        MainGateShares = new[] { 0.475, 0.64 },
                        SecondGateShares = new[] { 0.4, 0.62 },
                        ThirdGateShares = new[] { 0.47 },
                        SecondLine = new[] { new Cell(13, 10), new Cell(16, 11), new Cell(31, 10), new Cell(34, 12) },
                        Nests = new[] { new Cell(12, 21) },
                        ApproachFlats = string.Empty,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Ice", 1) },
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(23, 21), "Ice", FlockfallSecondRoost), new LayoutSinkhole(new Cell(3, 12), "Ice", FlockfallThirdRoost) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_12", Waves = FlockfallWaves, SplitFronts = true, ExtraRoads = new[] { LayoutChecks.ThirdRoadPath }, FrontGround = new[] { 37f, 54f, 21f },
                    Budget = 26f, FinalBudget = 360f,
                    Troops = new[]
                    {
                        // Each roost has its own third of the level; under the flocks huddles and plate, and from wave 13 weavers that mend both.
                        Join("Prowler", 1, 2f, 0.9f, pack: 5, lastWave: 34), Join(ProjectGenerator.ShiverlingId, 2, 4f, 0.2f, pack: 10), Join(ProjectGenerator.ShardbackId, 5, 5f, 2.4f, pack: 2),
                        Join("Frostbat", FlockfallFirstRoost, 2f, DenseFlock, Nest, 6f, pack: 6, nest: 1, lastWave: FlockfallSecondRoost - 1),
                        Join("Frostbat", FlockfallSecondRoost, 2f, DenseFlock, Nest, 6f, pack: 6, nest: 2, lastWave: FlockfallThirdRoost - 1),
                        Join("Frostbat", FlockfallThirdRoost, 2f, DenseFlock, Nest, 6f, pack: 6, nest: 3),
                        Join(ProjectGenerator.HoarweaverId, 13, 2f, 1.6f, pack: 2), Join("Roller", 31, 2f, 0.9f, pack: 4),
                    },
                    Flyer = "Frostbat", FlyerInterval = DenseFlock, AirWaves = new[] { FlockfallFirstRaid, 20, 27, 14, 33 }, AirWavesPerDifficulty = new[] { 3, 3, 4, 5 }, AirSprinkleFrom = 1, AirRaidScale = RoostRaids,
                    Rhythm = "PPRPHP" + "PPRPHP" + "PPPPHP" + "PPPPHP" + "PPPPHP" + "PPPPHP" + "PRPPHP" + "PP",
                    RoadPlan = FlockfallRoads(),
                    Bosses = new[] { Boss(FlockfallWaves, "HiveQueen"), Boss(24, "Sandreaver", Hard, new[] { BossRoute.ThirdRoad }) },
                    // A roost empties all at once on the wave it wakes; near the end all three do.
                    Surprises = new[]
                    {
                        // rTUN: Easy and Medium, about 0.6 of each roost's flock (Frostbats did most of the lost Medium run's base damage).
                        Surprise(FlockfallFirstRoost, 0, Medium, FromNest(1, "Frostbat", 5, interval: DenseFlock, delay: 4f)),
                        Surprise(FlockfallSecondRoost, 0, Medium, FromNest(2, "Frostbat", 8, interval: DenseFlock, delay: 4f)),
                        Surprise(FlockfallThirdRoost, 0, Medium, FromNest(3, "Frostbat", 10, interval: DenseFlock, delay: 4f)),
                        Surprise(39, 0, Medium, FromNest(1, "Frostbat", 6, interval: DenseFlock, delay: 4f), FromNest(2, "Frostbat", 6, interval: DenseFlock, delay: 8f), FromNest(3, "Frostbat", 6, interval: DenseFlock, delay: 12f)),
                        Surprise(FlockfallFirstRoost, FromNest(1, "Frostbat", 8, interval: DenseFlock, delay: 4f)),
                        Surprise(FlockfallSecondRoost, FromNest(2, "Frostbat", 14, interval: DenseFlock, delay: 4f)),
                        Surprise(FlockfallThirdRoost, FromNest(3, "Frostbat", 16, interval: DenseFlock, delay: 4f)),
                        Surprise(39, FromNest(1, "Frostbat", 10, interval: DenseFlock, delay: 4f), FromNest(2, "Frostbat", 10, interval: DenseFlock, delay: 8f), FromNest(3, "Frostbat", 10, interval: DenseFlock, delay: 12f)),
                    },
                    WalkerShare = FlockfallHealth.Walkers, LastBossShare = FlockfallHealth.LastBoss, EarlyBossShare = FlockfallHealth.EarlyBoss,
                },
                Look = Dressed("C3_12", NorthLook("C3_12", new Cell(24, 4))),
                Story = NorthStory("C3_12"),
                Money = NorthMoney + CrystalMoneyStep * 11, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_13", Name = "Kiln Cracks", Area = "Kiln cracks",
                Briefing = "Snow on top, heat underneath. Creatures of ice and creatures of fire walk side by side here, and what stops the one does little to the other. The ground is thin. Do not trust the quiet parts.",
                Tint = "Snow",
                Layout = new LayoutSpec
                {
                    Key = "C3_13", Template = RoadTemplate.LateJoin, Seed = 313, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 9), new Cell(7, 9), new Cell(7, 1), new Cell(15, 1), new Cell(15, 7), new Cell(22, 7), new Cell(22, 1), new Cell(30, 1), new Cell(30, 12), new Cell(43, 12),
                        },
                        SecondRoad = new[] { new Cell(0, 24), new Cell(16, 24), new Cell(16, 20), new Cell(24, 20), new Cell(24, 24), new Cell(40, 24), new Cell(40, 12) },
                        ThirdRoad = new[] { new Cell(0, 16), new Cell(16, 16), new Cell(16, 12), new Cell(24, 12), new Cell(24, 16), new Cell(36, 16), new Cell(36, 12) },
                        MainGateShares = new[] { 0.447, 0.64 },
                        SecondGateShares = new[] { 0.4, 0.69 },
                        ThirdGateShares = new[] { 0.437 },
                        Liquids = new[] { new LiquidRect("Fire", new Cell(3, 11), new Cell(13, 13)), new LiquidRect("Fire", new Cell(19, 16), new Cell(21, 17)) },
                        SecondLine = new[] { new Cell(36, 8), new Cell(37, 9), new Cell(36, 19), new Cell(37, 20) },
                        Nests = new[] { new Cell(9, 13) },
                        ApproachFlats = string.Empty, MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Fire", 1) },
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(19, 3), "Fire", KilnSplitWave), new LayoutSinkhole(new Cell(26, 6), "Ice", KilnSecondSplit) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_13", Waves = KilnCracksWaves, SplitFronts = true, ExtraRoads = new[] { LayoutChecks.ThirdRoadPath }, FrontGround = new[] { 47f, 36f, 32f },
                    Budget = 28f, FinalBudget = 380f,
                    Troops = new[]
                    {
                        // Fire and ice side by side. First light fire over stray plate, in the middle heavy fire that marches with the plate (no
                        // runners, no stampede: slow bodies that want opposite guns), at the end weavers and rollers over both.
                        Join("Prowler", 1, 2f, 0.9f, pack: 5, lastWave: KilnSplitWave - 1), Join("Cragback", 1, 1.4f, 2f, lastWave: 12), Join("Slagstrider", 2, 2.4f, 1f, lastWave: KilnSplitWave - 1),
                        Join(ProjectGenerator.ShardbackId, 3, 5f, 2.4f, pack: 2), Join("FireLarva", 4, 1.2f, 0.4f, Nest, 6f, pack: 6, nest: 1),
                        Join("Emberbat", 9, 1.4f, 0.5f, Nest, 6f, pack: 5, nest: 1, lastWave: KilnWeaverWave - 1), Join("Slagstrider", KilnSplitWave, 4f, 1.2f, pack: 3),
                        Join(ProjectGenerator.HoarweaverId, KilnWeaverWave, 1.8f, 1.6f, pack: 2), Join("Roller", KilnWeaverWave + 2, 2.2f, 0.9f, pack: 4),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { KilnFirstRaid, 18, 27, 13, 33 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = 1, AirRaidScale = HeavyRaids,
                    Rhythm = "PPRPHP" + "PPRPHP" + "PPPPHP" + "PPPPHP" + "PPPPHP" + "PPPPHP" + "PRPPPP",
                    RoadPlan = KilnRoads(),
                    Bosses = new[] { Boss(KilnCracksWaves, "Kilnstrider"), Boss(22, "RollerKing", Hard, new[] { BossRoute.SecondRoad }) },
                    // The ground opens behind the first gate of the south road, both times.
                    Surprises = new[]
                    {
                        Surprise(KilnSplitWave, FromNest(2, "Slagstrider", 5, interval: 1f, delay: 5f)),
                        Surprise(21, FromNest(2, "FireLarva", 14, interval: 0.4f, delay: 4f)),
                        Surprise(KilnSecondSplit, FromNest(3, ProjectGenerator.ShardbackId, 4, interval: 2f, delay: 4f)),
                        Surprise(37, FromNest(2, "Slagstrider", 6, interval: 1f, delay: 4f), FromNest(3, ProjectGenerator.ShardbackId, 4, interval: 2f, delay: 7f)),
                    },
                    WalkerShare = KilnHealth.Walkers, LastBossShare = KilnHealth.LastBoss, EarlyBossShare = KilnHealth.EarlyBoss,
                },
                Events = new[] { LevelEvent.Quake(KilnSplitWave) },
                Look = Dressed("C3_13", NorthLook("C3_13", new Cell(12, 6))),
                Story = NorthStory("C3_13"),
                Money = NorthMoney + CrystalMoneyStep * 12, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_14", Name = "Broken Ring", Area = "Broken ring",
                Briefing = "A ring of old stones, broken in three places. Our base stands in it, and every gap is a door. No door is the front. Whatever you build on one side is missing on the other two.",
                Tint = "Stone",
                Layout = new LayoutSpec
                {
                    Key = "C3_14", Template = RoadTemplate.LateJoin, Seed = 314, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = BrokenRingWest,
                        SecondRoad = BrokenRingEast,
                        ThirdRoad = new[] { new Cell(0, 18), new Cell(4, 18), new Cell(4, 24), new Cell(10, 24), new Cell(10, 18), new Cell(16, 18), new Cell(16, 24), new Cell(28, 24), new Cell(28, 18), new Cell(22, 18), new Cell(22, 14) },
                        SplitBase = true,
                        MainGateShares = new[] { 0.46 },
                        SecondGateShares = new[] { 0.4, 0.57 },
                        ThirdGateShares = new[] { 0.403, 0.597 },
                        SecondLine = new[] { new Cell(13, 11), new Cell(16, 11), new Cell(28, 9), new Cell(31, 10), new Cell(24, 20), new Cell(25, 22) },
                        ApproachFlats = string.Empty,
                    },
                    Terrain = new TerrainShare[0],
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(9, 4), "Ice", BrokenRingFirstBurrow), new LayoutSinkhole(new Cell(21, 5), "Ice", BrokenRingSecondBurrow) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_14", Waves = BrokenRingWaves, SplitFronts = true, ExtraRoads = new[] { LayoutChecks.ThirdRoadPath }, FrontGround = new[] { 20f, 44f, 25f },
                    Budget = 26f, FinalBudget = 360f,
                    Troops = new[]
                    {
                        // The plate tests each door, then goes; from wave 16 to 31 everything that comes is quick, and the side it comes from changes
                        // every other wave. The last act brings plate, weavers and huddles to all three doors.
                        Join("Prowler", 1, 2f, 0.9f, pack: 6), Join("Skitter", 1, 1.2f, 0.34f, pack: 8, lastWave: 15), Join(ProjectGenerator.ShardbackId, 3, 5f, 2.4f, pack: 2, lastWave: 15),
                        Join("Slagstrider", 7, 1.8f, 1f, lastWave: 15), Join("Roller", 12, 3f, 0.8f, pack: 6), Join("Skitter", 16, 2.6f, BrokenRingRunners, loose: true, lastWave: BrokenRingPlateReturns - 1),
                        Join(ProjectGenerator.ShardbackId, BrokenRingPlateReturns, 6f, 2.4f, pack: 2), Join(ProjectGenerator.HoarweaverId, BrokenRingPlateReturns, 2f, 1.6f, pack: 2),
                        Join(ProjectGenerator.ShiverlingId, 36, 4f, 0.2f, pack: 10),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { BrokenRingFirstRaid, 18, 28, 15, 33 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = 1, AirRaidScale = RingRaids,
                    Rhythm = "PPRPHP" + "PPRPHP" + "PPPPHP" + "PPPPHP" + "PPPPHP" + "PPPPHP" + "PRPPHP" + "PPPP",
                    RoadPlan = BrokenRingRoads(),
                    // C3-H4: the expected player held all three doors on Medium and Hard with the base untouched; more bodies, not more health.
                    Crowd = new[] { Crowd(1, BrokenRingWaves, Medium, Medium, BrokenRingMediumCrowd), Crowd(1, BrokenRingWaves, Hard, Hard, BrokenRingHardCrowd) },
                    Bosses = new[] { Boss(BrokenRingWaves, "CrystalWarlord", 0, new[] { BossRoute.ThirdRoad }), Boss(22, "Sandreaver", Hard, new[] { BossRoute.SecondRoad }) },
                    Surprises = new[]
                    {
                        Surprise(BrokenRingFirstBurrow, FromNest(1, "Roller", 6, interval: 0.8f, delay: 4f)),
                        Surprise(BrokenRingSecondBurrow, FromNest(2, ProjectGenerator.HoarweaverId, 4, interval: 0.9f, delay: 4f)),
                        Surprise(32, FromNest(1, "Roller", 8, interval: 0.7f, delay: 4f), FromNest(2, "Roller", 8, interval: 0.7f, delay: 8f)),
                        Surprise(40, FromNest(1, ProjectGenerator.ShardbackId, 4, interval: 2f, delay: 4f), FromNest(2, ProjectGenerator.SiftjawId, 6, interval: 0.9f, delay: 8f)),
                    },
                    WalkerShare = BrokenRingHealth.Walkers, LastBossShare = BrokenRingHealth.LastBoss, EarlyBossShare = BrokenRingHealth.EarlyBoss,
                },
                Look = Dressed("C3_14", NorthLook("C3_14", new Cell(25, 4))),
                Story = NorthStory("C3_14"),
                Money = NorthMoney + CrystalMoneyStep * 13, StartEnergy = FirstDroneByWaveThree,
            },

            new CampaignLevelSpec
            {
                Key = "C3_15", Name = "Black Ice Narrows", Area = "Black ice narrows",
                Briefing = "A strait of black ice between two shores. It carries an army, until it does not. When the ice breaks, one road is gone and another is open. Look at the ice before you spend.",
                Tint = "Ice",
                Layout = new LayoutSpec
                {
                    Key = "C3_15", Template = RoadTemplate.LateJoin, Seed = 315, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 24), new Cell(8, 24), new Cell(8, 18), new Cell(15, 18), new Cell(15, 24), new Cell(22, 24), new Cell(22, 18), new Cell(28, 18), new Cell(28, 24), new Cell(33, 24), new Cell(33, 14), new Cell(43, 14),
                        },
                        // C3-H4: the three roads meet the last leg two build rows apart (x 33, 36, 40): at x 41 the south road's right lane ran under the base past the doorstep.
                        SecondRoad = new[] { new Cell(0, 2), new Cell(40, 2), new Cell(40, 14) },
                        ThirdRoad = new[] { new Cell(0, 12), new Cell(12, 12), new Cell(12, 8), new Cell(36, 8), new Cell(36, 14) },
                        MainGateShares = new[] { 0.397, 0.555 },
                        SecondGateShares = new[] { 0.5 },
                        ThirdGateShares = new[] { 0.4, 0.6 },
                        // The strait: the sheet in the middle, and the black ice under the south road that breaks.
                        Liquids = new[] { new LiquidRect("Ice", new Cell(16, 10), new Cell(31, 14)), new LiquidRect("Ice", new Cell(11, 0), new Cell(21, 5)) },
                        SecondLine = new[] { new Cell(34, 4), new Cell(35, 5), new Cell(36, 16), new Cell(37, 17) },
                        Nests = new[] { new Cell(21, 12) },
                        ApproachFlats = string.Empty, MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Ice", 1) },
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(12, 21), "Ice", BlackIceFirstBurrow) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_15", Waves = BlackIceWaves, SplitFronts = true, ExtraRoads = new[] { LayoutChecks.ThirdRoadPath }, FrontGround = new[] { 46f, 27f, 35f },
                    Budget = 28f, FinalBudget = 380f,
                    Troops = new[]
                    {
                        // Huddles and runners on the two old roads; round the road change only plate and diggers, so the guns that move must be the
                        // heavy ones; from wave 32 the huddles come back behind weavers.
                        Join(ProjectGenerator.ShiverlingId, 1, 4f, 0.2f, pack: 10, lastWave: BlackIceHeavyFrom - 1), Join("Prowler", 1, 1.6f, 0.9f, pack: 5, lastWave: BlackIceHeavyFrom - 1),
                        Join("Skitter", 4, 0.8f, LooseRunners, loose: true, lastWave: BlackIceHeavyFrom - 1), Join(ProjectGenerator.ShardbackId, 3, 6f, 2.4f, pack: 2, lastWave: BlackIceHeavyFrom - 1),
                        Join(ProjectGenerator.SiftjawId, 7, 2f, 1f, lastWave: BlackIceHeavyFrom - 1),
                        Join(ProjectGenerator.ShardbackId, BlackIceHeavyFrom, 9f, 2f, pack: 2), Join(ProjectGenerator.SiftjawId, BlackIceHeavyFrom, 5f, 0.9f, pack: 2),
                        Join(ProjectGenerator.ShiverlingId, BlackIceWeaverWave, 4f, 0.2f, pack: 10), Join(ProjectGenerator.HoarweaverId, BlackIceWeaverWave, 2f, 1.6f, pack: 2),
                        Join("Frostbat", 9, 1.4f, DenseFlock, Nest, 4f, pack: 5, nest: 1, lastWave: 36), // C3-H4: 8 s left 16 s of silence after the small heavy waves 17-18 (validator)
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers, AirWaves = new[] { BlackIceFirstRaid, 16, 26, 13, 33 }, AirWavesPerDifficulty = new[] { 2, 3, 4, 5 }, AirSprinkleFrom = 1, AirRaidScale = RingRaids,
                    Rhythm = "PPRPHP" + "PPRPHP" + "PPPPHP" + "PPPPHP" + "PPPPHP" + "PPPPHP" + "PRPPHP" + "PPPPPP",
                    // A breath before the ice goes, and one after the new creature.
                    Crowd = new[] { Crowd(BlackIceBreaks - 1, BlackIceBreaks - 1, 0, 3, 0.7f), Crowd(BlackIceTeaserWave, BlackIceTeaserWave, 0, 3, 0.6f) },
                    RoadPlan = BlackIceRoads(),
                    Bosses = new[] { Boss(BlackIceWaves, ProjectGenerator.FloebreakerId), Boss(23, ProjectGenerator.HoarMatronId, Hard) },
                    Teasers = new[] { Teaser(ProjectGenerator.GlazebackId, BlackIceTeaserWave, 3) },
                    Surprises = new[]
                    {
                        Surprise(BlackIceFirstBurrow, FromNest(2, ProjectGenerator.SiftjawId, 5, interval: 0.9f, delay: 4f)),
                        Surprise(21, FromNest(1, ProjectGenerator.SiftjawId, 6, interval: 0.9f, delay: 4f)),
                        Surprise(31, FromNest(2, ProjectGenerator.HoarweaverId, 4, interval: 0.9f, delay: 4f)),
                        Surprise(40, FromNest(1, "Roller", 8, interval: 0.8f, delay: 4f), FromNest(2, ProjectGenerator.ShardbackId, 4, interval: 2f, delay: 8f)),
                    },
                    WalkerShare = BlackIceHealth.Walkers, LastBossShare = BlackIceHealth.LastBoss, EarlyBossShare = BlackIceHealth.EarlyBoss,
                },
                // The south road runs over black ice: it breaks, and what is behind it comes through the middle. Both run on one schedule wave.
                Routes = new[]
                {
                    new RouteScheduleSpec { Road = 1, ClosesAtWave = new[] { BlackIceBreaks }, WarnWaves = 3, CountdownWaves = 3, Colour = "#9FE4FF" },
                    new RouteScheduleSpec { Road = 2, OpensAtWave = new[] { BlackIceBreaks }, WarnWaves = 3, CountdownWaves = 3, Colour = "#9FE4FF" },
                },
                Look = Dressed("C3_15", NorthLook("C3_15", new Cell(3, 20))),
                RewardHeroPerk = ProjectGenerator.OverclockId, Source = "HomePlanetIntel", Credit = "Field amplifier built by Dr. Voss",
                RewardStory = "Dr. Voss tuned Spencer's suit to the guns around him. When he calls, they fire faster for a few seconds.",
                Story = NorthStory("C3_15"),
                Money = NorthMoney + CrystalMoneyStep * 14, StartEnergy = FirstDroneByWaveThree,
            },
        };
        // Level 12 has its roosts as well, and on levels 12 and 14 the two flight lanes end on opposite sides of the base, so each needs a Flak Turret of its own: smaller raids.
        private static readonly float[] RoostRaids = { 0.8f, 0.8f, 1.1f, 1.1f };

        // Raids of Skyrays that a single Rocket does not hold (level 10's first raid was two flyers, a walkover).
        private static readonly float[] HeavyRaids = { 1f, 1.5f, 1.4f, 1.3f };

        // Levels 14 and 15 run on a small budget per wave (three doors, a road change), so a raid takes a larger share of it.
        private static readonly float[] RingRaids = { 1.5f, 2.4f, 2.2f, 1.9f };

        // One road a wave while the first guns go up, then pairs, and the whole map from the middle of the level.
        private static RoadSpec[] Turns(int waves, int singles, int pairs, MainRoads[] one, MainRoads[] two, MainRoads[] all)
        {
            var plan = new RoadSpec[waves];
            for (int wave = 1; wave <= waves; wave++)
            {
                MainRoads[] turns = wave <= singles ? one : wave <= pairs ? two : all;
                plan[wave - 1] = OnRoads(wave, wave == waves ? MainRoads.All : turns[(wave - 1) % turns.Length]);
            }

            return plan;
        }

        // West door, east door, and the whole basin once the second roost is awake.
        private static RoadSpec[] FlockfallRoads() => Turns(
            FlockfallWaves, 9, FlockfallSecondRoost - 1,
            new[] { MainRoads.First, MainRoads.Third, MainRoads.Second },
            new[] { MainRoads.First | MainRoads.Third, MainRoads.Second, MainRoads.Both },
            new[] { MainRoads.All, MainRoads.Second | MainRoads.Third, MainRoads.First | MainRoads.Third, MainRoads.All, MainRoads.Both });

        private static RoadSpec[] KilnRoads() => Turns(
            KilnCracksWaves, 9, KilnSplitWave,
            new[] { MainRoads.First, MainRoads.Second, MainRoads.Third },
            new[] { MainRoads.Both, MainRoads.Second | MainRoads.Third },
            new[] { MainRoads.Second | MainRoads.Third, MainRoads.All, MainRoads.Both, MainRoads.First | MainRoads.Third });

        // Door by door, then two at a time; then the weight of the waves moves: two waves on one door, two on another, with one on all three
        // in between, so the guns of the quiet doors are never a reserve. In the last act all three come together, or two of them.
        private static RoadSpec[] BrokenRingRoads()
        {
            RoadSpec[] plan = Turns(
                BrokenRingWaves, 9, BrokenRingThreeSides - 1,
                new[] { MainRoads.First, MainRoads.Third, MainRoads.Second },
                new[] { MainRoads.First | MainRoads.Second, MainRoads.Second | MainRoads.Third, MainRoads.First | MainRoads.Third },
                new[] { MainRoads.All, MainRoads.All, MainRoads.Second | MainRoads.Third, MainRoads.All, MainRoads.First | MainRoads.Third });
            MainRoads[] swings = { MainRoads.All, MainRoads.Second, MainRoads.Second, MainRoads.Third, MainRoads.Third, MainRoads.All, MainRoads.First, MainRoads.First, MainRoads.Third, MainRoads.Second };
            for (int wave = BrokenRingThreeSides; wave < BrokenRingPlateReturns; wave++)
            {
                plan[wave - 1] = OnRoads(wave, swings[(wave - BrokenRingThreeSides) % swings.Length]);
            }

            return plan;
        }

        // North and south until the ice breaks, north and middle after it, and all three if it freezes again.
        private static RoadSpec[] BlackIceRoads()
        {
            MainRoads[] before = { MainRoads.First, MainRoads.Second, MainRoads.Both };
            MainRoads[] after = { MainRoads.Third, MainRoads.First | MainRoads.Third, MainRoads.First, MainRoads.First | MainRoads.Third };
            var plan = new RoadSpec[BlackIceWaves];
            for (int wave = 1; wave <= BlackIceWaves; wave++)
            {
                MainRoads roads = wave < BlackIceBreaks ? before[(wave - 1) % before.Length]
                    : wave >= BlackIceRefreezes ? MainRoads.All
                    : wave == BlackIceWaves ? MainRoads.First | MainRoads.Third
                    : after[(wave - BlackIceBreaks) % after.Length];
                plan[wave - 1] = OnRoads(wave, roads);
            }

            return plan;
        }
    }
}

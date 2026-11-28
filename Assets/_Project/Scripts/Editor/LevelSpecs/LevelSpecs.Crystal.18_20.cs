using Game.Balance;
using Game.Levels;
using UnityEngine;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Crystal Plains, levels 18 to 20 (S5; Tools/PlayTest/S5_spec.md): the close of the continent. Level 18 is the Lava
    /// Ball's lane (a long straight between two kill zones, files of larvae on it), 19 the hardest ordinary level (two
    /// long fronts over a ravine, the R.A.T., a span that falls) and 20 the finale at the drill, with the Gravemaw.
    /// DRAFT (2026-11-27, written outside Unity): the maps pass LayoutChecks in the LayoutLab tool; every wave number is
    /// a first value, nothing here was played by a bot. Lines marked TODO(unity) wait for runtime code.
    /// SPECS V2 (2026-11-28, after the design critique; Tools/PlayTest/S5_specs_v2_report.md): the Stair is bare
    /// between its pairs, Kestrel Drop plays in five acts with its own bosses and no quake, and Drillhead Prime has
    /// a map of its own (two roads round the drill pit), six climbs with different guests and a tremor that builds.
    /// </summary>
    public static partial class LevelSpecs
    {
        // Molten Stair: no raid before this wave, and the wave the Rollers come down the Stair at full roll.
        // Specs v2: the Acid Empress walks in at 23 (it was the exact half), the first raid is wave 16, seven waves
        // clear of her (it was 22, so the alert and the sky gun's purse landed on the boss wave).
        public const int StairWaves = 40;
        public const int StairEarlyBossWave = 23;
        public const int StairFirstRaid = 16;
        public const int StairRollersWave = 26;
        public const float StairRollersCrowd = 0.6f;
        public const int StairHardThinFrom = 29;
        public const int StairHardThinTo = 32;
        public const float StairHardThinCrowd = 0.7f;
        private const int StairChannel = 1;

        // Kestrel Drop: the nests in the order of the spec (ravine, pool, sand), the wave the north span starts to
        // groan and the wave it falls. Specs v2: five acts (the roster changes with each), the Hive Queen of Hard and
        // Psycho in the second act, and no quake: the tremors are Drillhead Prime's.
        public const int KestrelWaves = 50;
        public const int KestrelEarlyBossWave = 22;
        public const int KestrelSpanGroans = 27;
        public const int KestrelSpanFalls = 35;
        public const int KestrelFastActTo = 12;
        public const int KestrelPlateActTo = 24;
        public const int KestrelFilesActTo = 42;
        private const int KestrelRavine = 1;
        private const int KestrelPool = 2;
        private const int KestrelSand = 3;

        // Drillhead Prime: the tremor that builds (specs v2: a quake at 8, a quake and a new crack at 20, the
        // Gravemaw's cameo at 29, a quake at 40, a pass under the road at 52, the fight at 60), the Crystal Warlord
        // of Hard and Psycho and the three waves behind it that Hard thins.
        public const int DrillWaves = 60;
        public const int DrillEarlyBossWave = 37;
        public const int DrillFirstQuake = 8;
        public const int DrillCrackQuake = 20;
        public const int DrillCameoWave = 29;
        public const int DrillThirdQuake = 40;
        public const int DrillPassUnder = 52;
        public const float DrillPassUnderStrength = 1f;
        public const float DrillAfterWarlordCrowd = 0.8f;
        public const int DrillClimb = 10;

        /// <summary>DRAFT first values, as BasaltWalkers: the walkers of levels 18 to 20 per difficulty.</summary>
        public static readonly float[] StairWalkers = { 1f, 1f, 1f, 1.4f };
        public static readonly float[] KestrelWalkers = { 1f, 1f, 1f, 1.3f };
        public static readonly float[] DrillWalkers = { 1f, 1f, 1f, 1.25f };

        /// <summary>
        /// DRAFT: the stretch of Kestrel Drop after the span has fallen, where everything comes down one road. The
        /// lesson of Sparkfield Hard (bodies against affordable guns): the crowd is thinned on every difficulty while
        /// the player re-sites guns, and a little longer on Hard.
        /// </summary>
        public const float KestrelAfterSpanCrowd = 0.7f;

        private static CampaignLevelSpec[] Crystal18To20 => new[]
        {
            // The Lava Ball's lane: a long straight with lava on both sides, a gate pair at its head and one at its foot.
            new CampaignLevelSpec
            {
                Key = "C1_18",
                Name = "Molten Stair",
                Area = "Molten stair",
                Briefing = "A stair of red rock with lava running down both sides of it. They come in files, nose to tail. Gates at the head of the Stair and gates at its foot, and nothing to build on between: that stretch is the ball's.",
                Tint = "Molten",
                Layout = new LayoutSpec
                {
                    // S5 draft: one road in a Z. It runs east along the north edge, drops down the east side, comes back
                    // west down the Stair (thirty-eight cells straight) and leaves east along the south edge. A pair of
                    // gates at the head of the Stair, a pair round its foot (one before the bend, one after it), with
                    // twenty-four walk cells of bare road between them: lava channels lie along both sides of that
                    // stretch, so no gun stands there and the Stair is the ball's lane between two kill zones (D1).
                    // The Emberbats rise from the north channel.
                    // Specs v2 (ruling 2): the lava runs the whole way between the pairs (x 11 to 30; it was 14 to 28)
                    // and the shoulder rows it cannot take (a liquid keeps two cells off a road) are bare ground, so
                    // the Stair really has no build cell on it. So are the flanks of the lead-in along the north edge,
                    // west of the head pair's zone: the first gun stands at a gate.
                    Key = "C1_18", Template = RoadTemplate.Hook, Seed = 118, Width = 44, Height = 22, Legs = 3, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[] { new Cell(0, 19), new Cell(41, 19), new Cell(41, 11), new Cell(3, 11), new Cell(3, 3), new Cell(43, 3) },
                        MainGateShares = new[] { 0.3852, 0.4296, 0.6074, 0.6741 },
                        Liquids = new[]
                        {
                            new LiquidRect("Fire", new Cell(11, 14), new Cell(30, 16)),
                            new LiquidRect("Fire", new Cell(11, 6), new Cell(30, 9)),
                        },
                        BareGround = new[]
                        {
                            // The Stair's shoulders between the pairs.
                            new Cell(11, 13), new Cell(30, 13),
                            new Cell(11, 10), new Cell(30, 10),
                            // The lead-in's flanks.
                            new Cell(0, 20), new Cell(33, 21),
                            new Cell(0, 17), new Cell(33, 17),
                        },
                        SecondLine = new[] { new Cell(30, 5), new Cell(35, 6) },
                        Nests = new[] { new Cell(21, 15) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Fire", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_18",
                    Waves = StairWaves,
                    Budget = 13f, FinalBudget = 230f,
                    // Files: Fire Larvae and Skitters ten to a pack a quarter of a second apart, with Lichenhides and
                    // Bulwarks as the tanks they queue behind, and Emberbats out of the channel. Five kinds; the plain
                    // waves carry no Skyrays (AirSprinkleFrom is off), so the Rollers' wave lists six.
                    Troops = new[]
                    {
                        Join("FireLarva", 1, 2.4f, 0.25f, pack: 10), Join("Skitter", 1, 2.2f, 0.25f, pack: 10), Join("Lichenhide", 4, 1.4f, 2.6f, loose: true),
                        Join("Bulwark", 6, 1.3f, LooseBulwarks, loose: true), Join("Emberbat", 10, 1.2f, 1.3f, Nest, 8f, nest: StairChannel),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    // Raids from wave 16 (the spec's wave 9 of 17), seven waves clear of the Acid Empress.
                    AirWaves = new[] { StairFirstRaid, 31, 37, 34 },
                    AirWavesPerDifficulty = new[] { 1, 2, 3, 4 },
                    AirSprinkleFrom = 4,
                    // Four climbs: a lighter opening (specs v2: one heavy wave in the first ten, the Emberbats from
                    // 10; it was heavy waves at 6 and 9 round a swarm with three debuts inside), the Acid Empress at
                    // 23 (Hard and Psycho) with a plain wave behind her, through the Rollers at 26 to a peak at 30,
                    // and the last climb to the Roller King on a plain wave.
                    Rhythm = "PPRPPH" + "PPRPHP" + "PPRPHP" + "PPPRPP" + "HPPPRH" + "PRPPHP" + "RPPP",
                    Bosses = new[] { Boss(StairWaves, "RollerKing"), Boss(StairEarlyBossWave, "AcidEmpress", Hard) },
                    WalkerShare = StairWalkers,
                    EarlyBossShare = DraftEarlyBoss,
                    // The stampede is the wave: the Rollers' wave is thin on every difficulty. And Hard's rush, heavy,
                    // raid, rush over waves 29 to 32 is thinned before anyone plays it (specs v2, ruling 4: this is
                    // the swarm level, and the swarm is what beat Remco on Sparkfield).
                    Crowd = new[]
                    {
                        Crowd(StairRollersWave, StairRollersWave, 0, Psycho, StairRollersCrowd),
                        Crowd(StairHardThinFrom, StairHardThinTo, Hard, Hard, StairHardThinCrowd),
                    },
                    // The level's surprise (S5 1.5): wave 26, twelve Rollers down the Stair at full roll. Twelve as
                    // played on every difficulty (eight times the count multiplier on Hard and Psycho).
                    Surprises = new[]
                    {
                        Surprise(StairRollersWave, 0, Medium, DownPath(MainRoadPath, "Roller", 12, WavePattern.Swarm, interval: 0.5f, delay: 3f)),
                        Surprise(StairRollersWave, Hard, Psycho, DownPath(MainRoadPath, "Roller", 8, WavePattern.Swarm, interval: 0.5f, delay: 3f)),
                    },
                },
                Look = new LookSpec
                {
                    Background = "#0C0204", Ground = "#3A0C10", Rock = "#4A1A1C", Accent = "#FFD060", Liquid = "#FFD060", LiquidElement = "Fire", Rift = "#FF7A30",
                    Light = "#FFB090", LightIntensity = 1.2f, SunPitch = 38f, SunYaw = -90f, Sky = "#3A1014", Fog = "#200608", FogDensity = 0.012f,
                    Bloom = 2f, Vein = 0.6f, GroundLift = 1.1f,
                    // Specs v2: columns and amber crystal, no Spike, so the two lava levels differ in silhouette too.
                    Props = new[] { "Column", "Crystal", "Column", "Boulder", "Column", "Crystal" },
                    Ambience = "Lava", AmbientRate = 28f, AmbientRise = 0.8f,
                    MossCoverage = 0.9f, Mist = "#5A1A10",
                    GroundTint = "#8A3A34", RoadTint = "#7A7474", DecorGlow = "#FFB040",
                    Landmark = new LandmarkSpec { Name = "Lava fall at the head of the Stair", Mesh = "Column", Cell = new Cell(42, 15), Scale = 4f, Count = 2, Glow = "#FFD060", NeedsArt = true },
                },
                RewardGadgets = new[] { "GroundDrone" },
                Source = "HomePlanetIntel",
                Credit = "Dropped from the colony ship",
                RewardStory = "The colony ship had one more crate for us: the R.A.T., a tracked gun that drives down the road with them and shoots what gets through.",
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L18_Start" },
                    new StorySpec { Kind = "FirstUse", PathObject = "LavaBall", Dialogue = "Dlg_L18_Ball" },
                },
                Money = 200 + CrystalMoneyStep * 17,
                StartEnergy = FirstDroneByWaveThree,
            },

            // The hardest ordinary level: two long fronts over a ravine, everything the continent has, and a span that falls.
            new CampaignLevelSpec
            {
                Key = "C1_19",
                Name = "Kestrel Drop",
                Area = "Kestrel drop",
                Briefing = "Dusk over the ravine. Two roads cross it, each on its own span, and everything we have met comes down them. The north span is old. If it goes, all of it comes south: the R.A.T. buys the time to move the guns.",
                Tint = "Dusk",
                Layout = new LayoutSpec
                {
                    // S5 draft: two fronts on the tallest map of the continent, written with the base in the east and
                    // mirrored (Flip). The long road runs along the south edge over the south span, climbs and comes
                    // back through the middle (three gates there) to the last leg; the track runs along the north edge
                    // over the north span (two gates) and joins ten cells before the base. The ravine cuts the map
                    // from north to south between the spawns and the gates; both roads cross it, so a span is the
                    // stretch of road over it. A nest per element near the long road's first leg: the ravine's rift,
                    // a pool, a patch of quicksand.
                    // The spec's lengths (160 and 95) do not fit two roads on 44 by 26 with the build rows between the
                    // legs: 107 and 53 here. TODO(unity): if the level plays short, lengthen by a fifth leg, not by width.
                    Key = "C1_19", Template = RoadTemplate.LateJoin, Seed = 119, Width = 44, Height = 26, Legs = 3, Gates = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[] { new Cell(0, 2), new Cell(39, 2), new Cell(39, 8), new Cell(13, 8), new Cell(13, 14), new Cell(43, 14) },
                        SecondRoad = new[] { new Cell(0, 24), new Cell(33, 24), new Cell(33, 14) },
                        MainGateShares = new[] { 0.4673, 0.5234, 0.5794 },
                        SecondGateShares = new[] { 0.4151, 0.5283 },
                        Liquids = new[] { new LiquidRect("Stone", new Cell(7, 0), new Cell(9, 25)) },
                        SecondLine = new[] { new Cell(27, 17), new Cell(30, 18) },
                        Nests = new[] { new Cell(8, 5), new Cell(18, 5), new Cell(42, 5) },
                        ApproachFlats = string.Empty,
                        NorthAirVia = new[] { new Cell(25, 22), new Cell(43, 23) },
                        SouthAirVia = new[] { new Cell(28, 5), new Cell(43, 3) },
                        Flip = true,
                    },
                    Terrain = new[] { new TerrainShare(LayoutTerrain.RaisedName, 0.03f) },
                    Nests = new[] { new NestCount("Stone", 1), new NestCount("Water", 1), new NestCount("Sand", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_19",
                    Waves = KestrelWaves,
                    SplitFronts = true,
                    // TODO(unity): the kill zones as built; LayoutLab's count before rock is scattered.
                    FrontGround = new[] { 57f, 27f },
                    AirRouteFronts = new[] { 1, 0 },
                    Budget = 14f, FinalBudget = 240f,
                    // Everything, in five acts (specs v2, ruling 5: a troop's last wave), so wave 40 is not wave 12 with
                    // a larger budget and this is not Drillhead Prime's roster. Skitter packs walk every act.
                    //   1 to 12, fast: Prowler packs and Rollers.
                    //   13 to 24, plate: Bulwarks a blast apart and Cragbacks.
                    //   25 to 34, regrowth and wear: Lichenhides and Stingers, while the span groans.
                    //   35 to 42, files on the one road: Fire Larvae ten to a pack behind the Lichenhides.
                    //   43 to 50, everything: Prowlers, Bulwarks, Lichenhides, Stingers and the files.
                    // The bats of three elements come out of their nests as the level's own surprises, one kind a
                    // wave; the plain waves carry no Skyrays (AirSprinkleFrom is off), so the last act's waves list
                    // eight kinds at most (six that walk, the Skyray on a raid or behind the boss, a bat or the boss).
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.38f, pack: 8),
                        // Packs of four in the first act: a pack of six is not bought on Hard's first twelve waves.
                        Join("Prowler", 2, 2f, 1f, pack: 4, lastWave: KestrelFastActTo), Join("Roller", 4, 1.2f, 1.6f, lastWave: KestrelFastActTo),
                        Join("Bulwark", KestrelFastActTo + 1, 1.4f, LooseBulwarks, loose: true, lastWave: KestrelPlateActTo),
                        Join("Cragback", KestrelFastActTo + 1, 1.3f, 2.4f, lastWave: KestrelPlateActTo),
                        Join("Lichenhide", KestrelPlateActTo + 1, 1.4f, 2.6f, loose: true),
                        Join("Stinger", KestrelPlateActTo + 1, 1f, 2.6f, lastWave: KestrelSpanFalls - 1),
                        Join("FireLarva", KestrelSpanFalls, 2f, 0.25f, pack: 10),
                        Join("Prowler", KestrelFilesActTo + 1, 1.6f, 1f, pack: 6), Join("Bulwark", KestrelFilesActTo + 1, 1.3f, LooseBulwarks, loose: true),
                        Join("Stinger", KestrelFilesActTo + 1, 1f, 2.6f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    // The wear rule (S5 1.2): no raid on a heavy wave or a boss wave; none within three waves before the
                    // Hive Queen or in the two waves round the fall of the span. Specs v2: no raid after wave 44 on any
                    // difficulty, and one raid fewer than Drillhead Prime from Hard on (3/4/5/6).
                    AirWaves = new[] { 12, 31, 44, 8, 39, 26 },
                    AirWavesPerDifficulty = new[] { 3, 4, 5, 6 },
                    AirSprinkleFrom = 4,
                    // Five climbs, one an act: a heavy wave at 9, a peak at 16, the Hive Queen at 22 (Hard and Psycho),
                    // a quiet stretch while the span groans, the fall at 35 and the thinned waves behind it, and the
                    // last climb to the Storm Matriarch on a plain wave: air over the fallen span.
                    Rhythm = "PPRPPP" + "PRHPPR" + "PPPHRP" + "PPRPHP" + "PPRPPH" + "PRPPPH" + "PPRPPH" + "PRPPRP" + "HP",
                    Bosses = new[] { Boss(KestrelWaves, "StormMatriarch"), Boss(KestrelEarlyBossWave, "HiveQueen", Hard) },
                    WalkerShare = KestrelWalkers,
                    EarlyBossShare = DraftEarlyBoss,
                    Crowd = new[]
                    {
                        Crowd(KestrelSpanFalls, KestrelSpanFalls + 3, Hard, Psycho, KestrelAfterSpanCrowd),
                        Crowd(KestrelSpanFalls, KestrelSpanFalls + 1, 0, Medium, KestrelAfterSpanCrowd),
                    },
                    // The level's surprise (S5 1.5, a route closes): from wave 35 the north span is gone and every wave
                    // comes down the long road alone. What has crossed keeps walking.
                    RoadPlan = RoadsOver(KestrelSpanFalls, KestrelWaves, 0, Psycho, MainRoads.First),
                    Surprises = new[]
                    {
                        Surprise(6, FromNest(KestrelRavine, "Shalebat", 3, interval: 1.4f, delay: 4f)),
                        Surprise(14, FromNest(KestrelPool, "Tidebat", 4, interval: 1.2f, delay: 4f)),
                        Surprise(20, FromNest(KestrelSand, "Dustbat", 4, interval: 1.2f, delay: 4f)),
                        Surprise(28, FromNest(KestrelRavine, "Shalebat", 5, interval: 1.4f, delay: 4f)),
                        Surprise(38, FromNest(KestrelPool, "Tidebat", 5, interval: 1.2f, delay: 4f)),
                        Surprise(45, FromNest(KestrelSand, "Dustbat", 6, interval: 1.2f, delay: 4f)),
                    },
                },
                // TODO(unity): RouteSchedule (round H): the span view groans from KestrelSpanGroans and falls on RouteChanged.
                Routes = new[] { new RouteScheduleSpec { Road = 1, ClosesAtWave = new[] { KestrelSpanFalls }, WarnWaves = KestrelSpanFalls - KestrelSpanGroans, Colour = "#FFA040" } },
                Look = new LookSpec
                {
                    Background = "#140C1E", Ground = "#3A2A55", Rock = "#4A3A60", Accent = "#FFA040", Liquid = "#2A6A8A", LiquidElement = "Water", Rift = "#FF8A30",
                    Light = "#FFC890", LightIntensity = 1.2f, SunPitch = 15f, SunYaw = -90f, Sky = "#6A4050", Rim = "#DCEBFF", Fog = "#3A2418", FogDensity = 0.014f,
                    Bloom = 1.5f, Vein = 0.4f, GroundLift = 1.2f, ShadowTint = "#B090FF", HighlightTint = "#FFD0A0",
                    Props = new[] { "Boulder", "Frond", "Boulder", "Crystal", "Frond", "Rock" },
                    Ambience = "Wind", AmbientRate = 8f, AmbientRise = 0.1f,
                    Mist = "#6A4030",
                    GroundTint = "#8A6A9A", DecorGlow = "#FFA040",
                    Landmark = new LandmarkSpec { Name = "The north span (falls in wave 35; RouteSchedule view)", Mesh = "Column", Cell = new Cell(8, 24), Scale = 1f, NeedsArt = true, Glow = "#DCEBFF" },
                },
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L19_Start" },
                    new StorySpec { Kind = "WaveStart", Wave = KestrelSpanGroans, Dialogue = "Dlg_L19_Span" },
                    new StorySpec { Kind = "FirstUse", PathObject = "GroundDrone", Dialogue = "Dlg_L19_Rat" },
                },
                Money = 200 + CrystalMoneyStep * 18,
                StartEnergy = FirstDroneByWaveThree,
            },

            // The finale at the main drill: two fronts, the rig beside the base, and what is under it.
            new CampaignLevelSpec
            {
                Key = "C1_20",
                Name = "Drillhead Prime",
                Area = "Drillhead prime",
                Briefing = "The main drill, at night, under our own floodlights. The pit is in the middle and a road runs round each side of it. The rocks and the cracks on the map are where the ground has already moved: build where it comes up, and keep a second line. Something under the rig is awake.",
                Tint = "Drill",
                Layout = new LayoutSpec
                {
                    // Specs v2 (ruling 1), the finale's own ground: the drill pit lies in the middle of the map and a
                    // road runs round each side of it. The north road is the long one: it climbs the west side,
                    // runs east along the north edge, dips to the pit's rim and back (the notch), and drops down the
                    // east side to the last leg. The south road runs along the south edge with a notch of its own up
                    // to the pit's south rim and joins three cells before the base. No three-leg road and no straight
                    // edge track: this is not Shard Ridge's skeleton (levels 3, 6, 12 and 19 have it).
                    // Three single gates on the north road, each a zone of its own (before the notch, on the notch at
                    // the pit's rim, behind it), and a pair on the south road's notch: four gate groups round the pit.
                    // The Gravemaw's surfacing spots are the level's BossSpots (see there).
                    Key = "C1_20", Template = RoadTemplate.LateJoin, Seed = 120, Width = 44, Height = 24, Legs = 5, Gates = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 8), new Cell(6, 8), new Cell(6, 22), new Cell(18, 22), new Cell(18, 18), new Cell(26, 18),
                            new Cell(26, 22), new Cell(37, 22), new Cell(37, 12), new Cell(43, 12),
                        },
                        SecondRoad = new[]
                        {
                            new Cell(0, 2), new Cell(12, 2), new Cell(12, 6), new Cell(30, 6), new Cell(30, 2), new Cell(40, 2),
                            new Cell(40, 12),
                        },
                        MainGateShares = new[] { 0.36, 0.5333, 0.7067 },
                        SecondGateShares = new[] { 0.3607, 0.4918 },
                        // The pit: one rift from rim to rim (the generator keeps it two cells off both roads and
                        // off the gates' ground).
                        Liquids = new[] { new LiquidRect("Stone", new Cell(10, 9), new Cell(33, 15)) },
                        SecondLine = new[] { new Cell(33, 14), new Cell(34, 16), new Cell(37, 5), new Cell(38, 8) },
                        ApproachFlats = string.Empty,
                        // A short main road (75 cells): the approach is its last nine cells, not fourteen, so the east
                        // side's gate keeps a kill zone of its own north of the closed ground.
                        ApproachShare = 0.12,
                        NorthAirVia = new[] { new Cell(22, 20), new Cell(43, 21) },
                        SouthAirVia = new[] { new Cell(22, 4), new Cell(43, 3) },
                        MinGateGroups = 4,
                    },
                    Terrain = new TerrainShare[0],
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_20",
                    Waves = DrillWaves,
                    SplitFronts = true,
                    // TODO(unity): the kill zones as built; LayoutLab's count before rock is scattered (the north road's
                    // three zones together, the south road's pair).
                    FrontGround = new[] { 67f, 53f },
                    AirRouteFronts = new[] { 0, 1 },
                    // Sixty waves: the budget per wave ends little above Kestrel Drop's, the level is long, not denser.
                    Budget = 14f, FinalBudget = 250f,
                    // Six climbs of ten waves, each with guests of its own beside the Skitter packs (specs v2, ruling
                    // 5: a troop's last wave), so the six climbs are not one climb six times:
                    //   1 to 10 Prowler packs, 11 to 20 Rollers and Cragbacks, 21 to 30 Bulwarks and Prowlers,
                    //   31 to 40 Lichenhides and Stingers, 41 to 50 files of Fire Larvae and Bulwarks,
                    //   51 to 60 the continent's ground roster in full (Prowler, Bulwark, Lichenhide, Stinger).
                    // The order follows what a climb's budget buys (composed with Tools/WaveHash: a Bulwark costs
                    // eighty Skitters, and none was bought before wave 21 in the first draft either).
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.38f, pack: 8),
                        Join("Prowler", 2, 2f, 1f, pack: 4, lastWave: DrillClimb),
                        Join("Roller", DrillClimb + 1, 1.4f, 1.6f, lastWave: 2 * DrillClimb), Join("Cragback", DrillClimb + 1, 1.5f, 2.4f, lastWave: 2 * DrillClimb),
                        Join("Bulwark", 2 * DrillClimb + 1, 1.3f, LooseBulwarks, loose: true, lastWave: 3 * DrillClimb), Join("Prowler", 2 * DrillClimb + 1, 1.8f, 1f, pack: 6, lastWave: 3 * DrillClimb),
                        Join("Lichenhide", 3 * DrillClimb + 1, 1.4f, 2.6f, loose: true, lastWave: 4 * DrillClimb), Join("Stinger", 3 * DrillClimb + 1, 1f, 2.6f, lastWave: 4 * DrillClimb),
                        Join("FireLarva", 4 * DrillClimb + 1, 2f, 0.25f, pack: 10, lastWave: 5 * DrillClimb), Join("Bulwark", 4 * DrillClimb + 1, 1.3f, LooseBulwarks, loose: true, lastWave: 5 * DrillClimb),
                        Join("Prowler", 5 * DrillClimb + 1, 1.8f, 1f, pack: 6), Join("Bulwark", 5 * DrillClimb + 1, 1.3f, LooseBulwarks, loose: true),
                        Join("Lichenhide", 5 * DrillClimb + 1, 1.4f, 2.6f, loose: true), Join("Stinger", 5 * DrillClimb + 1, 1f, 2.6f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    // Raids keep three waves or more clear of the cameo (29) and the Crystal Warlord (37), and off the
                    // heavy waves.
                    AirWaves = new[] { 9, 22, 43, 53, 15, 26, 48 },
                    AirWavesPerDifficulty = new[] { 3, 4, 6, 7 },
                    // No Skyrays on the plain waves: the sky is the raids'.
                    AirSprinkleFrom = 4,
                    // Six climbs of ten waves. The tremor builds through them (the quakes of 8, 20, 40 and 52, the
                    // cameo at 29), the Crystal Warlord walks in at 37 (Hard and Psycho) and the three waves behind it
                    // are plain or thinned on Hard, and the last ten waves climb to the Gravemaw on a plain wave.
                    Rhythm = "PPRPPHPRPH" + "PPRPPHPRPP" + "HPPRPPHPRP" + "PHPPRPPPRP" + "PPRPPHPRPH" + "PPRPHPRPHP",
                    Bosses = new[] { Boss(DrillWaves, "Gravemaw"), Boss(DrillEarlyBossWave, "CrystalWarlord", Hard) },
                    WalkerShare = DrillWalkers,
                    EarlyBossShare = DraftEarlyBoss,
                    // Specs v2 (ruling 4): Hard's waves behind the Warlord.
                    Crowd = new[] { Crowd(DrillEarlyBossWave + 1, DrillEarlyBossWave + 3, Hard, Hard, DrillAfterWarlordCrowd) },
                    // The cameo's wave is the Gravemaw's alone to surprise.
                    Surprises = new[] { Surprise(DrillCameoWave, 0, Psycho) },
                },
                // TODO(unity): the Gravemaw's spots, weak-point window, last burrow, cue and the rig's fall are round
                // J's (S5 3.8). Specs v2: the tremor builds instead of one quake in thirty waves: a quake at 8, a
                // quake that opens a new crack at the pit's rim at 20, the cameo at 29 (on the third spot, in the
                // first gate's kill zone), a quake at 40, a stronger one at 52 (the pass under the road), the fight.
                Events = new[]
                {
                    LevelEvent.Quake(DrillFirstQuake),
                    LevelEvent.Quake(DrillCrackQuake, cells: new[] { new Vector2Int(22, 16) }),
                    LevelEvent.BossCameo(DrillCameoWave, new Vector2Int(10, 22)),
                    LevelEvent.Quake(DrillThirdQuake),
                    LevelEvent.Quake(DrillPassUnder, DrillPassUnderStrength),
                },
                // Specs v2 (ruling 9, D6): only the last burrow may pass the gates. The first three spots lie on the
                // north road before its first gate (the lead-in, the west side, and in front of gate 1 inside its
                // kill zone), so no burrow between them carries the Gravemaw past a gate; the fourth is the last
                // burrow's, behind every gate at the head of the second line.
                BossSpots = new[] { new Cell(3, 8), new Cell(6, 15), new Cell(10, 22), new Cell(37, 16) },
                Look = new LookSpec
                {
                    Background = "#020203", Ground = "#0C0C0E", Rock = "#1C1C20", Accent = "#FFD21E", Rift = "#FF6A1A",
                    Light = "#F4F8FF", LightIntensity = 0.5f, SunPitch = 75f, SunYaw = 0f, Sky = "#0A0C12", Rim = "#F4F8FF", Fog = "#040406", FogDensity = 0.008f,
                    Bloom = 1.7f, Vein = 0.7f, GroundLift = 0.6f, Contrast = 30f, Saturation = -5f,
                    Props = new[] { "Rock", "Scree", "Rock", "Scree", "Boulder", "Rock" },
                    Ambience = "Wind", AmbientRate = 10f, AmbientRise = 0.6f,
                    MossCoverage = 1f, Silhouettes = new string[0], Mist = "none",
                    GroundTint = "#2A2A2E", DecorGlow = "#FF6A1A",
                    Landmark = new LandmarkSpec { Name = "The colony rig, enlarged, with hazard beacons", Mesh = "Column", Cell = new Cell(41, 15), Scale = 4f, NeedsArt = true, Glow = "#FFD21E" },
                },
                Story = new[]
                {
                    // Dlg_L20_Boss is dropped (S5 decisions: Intro_Gravemaw already plays on the boss's entrance).
                    new StorySpec { Kind = "WaveStart", Wave = DrillFirstQuake, Dialogue = "Dlg_L20_Tremor" },
                    new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_L20_Won" },
                },
                Money = 200 + CrystalMoneyStep * 19,
                StartEnergy = FirstDroneByWaveFour,
            },
        };
    }
}

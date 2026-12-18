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

        // S5 M6: the Emberbats' own delay out of the channel. A nest's troop opens twelve seconds or more into the
        // front, and this level's fronts are files that are out in under four: at 8 s of their own the field stood
        // silent for over sixteen seconds on nine waves (WaveShape: a breather is 16 s at most).
        private const float StairBatsDelay = 3f;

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
        // Gravemaw's raid at 30 (ruling 196; the cameo at 29 it replaces is gone, ruling 198, its wave still the
        // Gravemaw's alone to surprise), a quake at 40, a pass under the road at 52, the fight at 60), the Crystal Warlord
        // of Hard and Psycho and the three waves behind it that Hard thins.
        public const int DrillWaves = 60;
        public const int DrillEarlyBossWave = 37;
        public const int DrillFirstQuake = 8;
        public const int DrillCrackQuake = 20;
        public const int DrillCameoWave = 29;
        public const int DrillRaidWave = 30;
        public const int DrillThirdQuake = 40;
        public const int DrillPassUnder = 52;
        public const float DrillPassUnderStrength = 1f;
        public const float DrillAfterWarlordCrowd = 0.8f;
        public const int DrillClimb = 10;

        // S5 M7b (Remco: big packs of Rollers): two stampedes. The level has no nest and no surprise path, so they are
        // troops of one wave each, in packs the composer deals over both roads. Weights and packs scanned with
        // rM6c_packs.cs: in packs of four the nine Rollers of Medium's wave 34 left the leaning road under half of the
        // wave (27 of 57 points); packs of two, three, five and six all deal it by its share.
        public const int DrillFirstStampede = 34;
        public const int DrillStampede = 47;
        private const float DrillFirstStampedeRollers = 16f;
        private const float DrillStampedeRollers = 11f;
        private const int DrillFirstStampedePack = 5;
        private const int DrillStampedePack = 4;

        // S5 M7b: the stampede of Kestrel Drop.
        public const int KestrelRollersWave = 33;

        // S5 M6c: weights that let every leaning wave of the two roads be dealt by its share (Round88mTests; scanned
        // with Tools/PlayTest/Scripts/rM6c_packs.cs). One Bulwark is a third to a half of a wave here: at 1.3 the third
        // climb's Medium wave 28 sent the heavy road one Bulwark against a Prowler pack and the Skitters, and the fifth
        // climb's Psycho waves dealt one Bulwark to each road (0.64 for 0.74).
        private const float DrillThirdClimbBulwarks = 1.5f;
        private const float DrillFifthClimbBulwarks = 1f;
        private const float DrillFifthClimbLarvae = 2.2f;

        /// <summary>DRAFT first values, as BasaltWalkers: the walkers of levels 18 to 20 per difficulty.</summary>
        // S5 M6 (sensible bot, seed 1): Molten Stair's Hard was won with the base whole at 1 (Hard earns twice Medium's
        // kill money on the files), Drillhead Prime's Hard lost its base to the Bulwarks of the third climb on wave 33.
        // S5 M6c (sensible bot, seed 1). Medium fell to the walkers of waves 39 and 40 at 1 (every gate down before the
        // Roller King reached the first; the King was not what beat it) and keeps its base whole at 0.95 and 0.9: a
        // cliff. Hard keeps its base whole at 1.35 and 1.55 and loses it on wave 36 at 1.6, wave 33 at 1.65, wave 31
        // at 1.75 and wave 30 at 2: a cliff too, held on the winning side (a step easy).
        public static readonly float[] StairWalkers = { 1f, 1.3f, 2.05f, 2.55f }; // Round rC1B, the pressure judge on the expected player (HumanPlans Average on Easy/Medium, Skilled on Hard/Psycho; were 1 / 0.95 / 1.55 / 1.4): see Docs/BALANCE_PLAYBOOK.md, rC1B.
        public static readonly float[] KestrelWalkers = { 1f, 1f, 0.75f, 1.95f }; // Round rC1B, the pressure judge on the expected player (HumanPlans Average on Easy/Medium, Skilled on Hard/Psycho; were 1 / 1 / 1 / 1.3): see Docs/BALANCE_PLAYBOOK.md, rC1B.
        // S5 M6c: Drillhead Prime's Hard keeps its base whole at 0.85, 0.92 and 0.97 (a step easy; it lost at 1 in M6).
        // S5 M7b-2 (first tries, written before any game on them): the length lift makes Hard's wave 33 x1.26 tougher,
        // where it lost at 1 in M6, so Hard 0.97 -> 0.8; Psycho 1.25 -> 1.1 keeps the level's total creature health.
        public static readonly float[] DrillWalkers = { 0.94f, 0.94f, 1.6f, 1.27f }; // Round rC1B, the pressure judge on the expected player (HumanPlans Average on Easy/Medium, Skilled on Hard/Psycho; were 1 / 1 / 0.8 / 1.1): see Docs/BALANCE_PLAYBOOK.md, rC1B.

        /// <summary>
        /// S5 M6: the last boss's share of its formula bar, the boss ladder's lever as on levels 11 to 17
        /// (WaveFormulaTests). Molten Stair's Roller King is raised to Ember Shelf's Sky Sovereign on Medium and
        /// Psycho (read as the walking boss she stands for); Kestrel Drop's Storm Matriarch follows the Roller King.
        /// </summary>
        public static readonly float[] StairLastBoss = { 1f, 1.68f, 1f, 1.86f }; // Round rC1B (were 1 / 1.345 / 1 / 1.86): the floors the last-boss ladder needs after the rC1B walkers (each level's last boss at least the one before on its difficulty, and above the difficulty below).
        // S5 M6c: Hard 1.07 -> 1.22, behind Molten Stair's Roller King (8982 on Hard, on its floor, now its walkers
        // stand at 1.55). Hard won with 820 of 900 at 1.22, 780 at 1.26, 608 at 1.3, 504 at 1.37 and 22 at 1.57.
        public static readonly float[] KestrelLastBoss = { 1f, 1.7f, 1.62f, 2.72f }; // Round rC1B (were 1 / 1.3 / 1.22 / 1.79): the floors the last-boss ladder needs after the rC1B walkers (each level's last boss at least the one before on its difficulty, and above the difficulty below).

        /// <summary>
        /// S5 M6c: the Gravemaw's own health multiplier at Drillhead Prime, per difficulty, in place of wave 60's
        /// (WaveScriptSpec.FinaleBossHealth). Wave 60's multiplier is the walkers' (1.23 / 1.63 / 1.11 / 1.72 at scalar
        /// 1.8): with it the bar was 65k on Medium and 141k on Psycho. On two roads round the pit only the north road's
        /// guns meet it, a few seconds each: the sensible bot (seed 1) takes 9k to 12k off it on Medium and about 25k
        /// on Hard before it has walked out of the first gate's kill zone, and nothing of the bot's stands beyond.
        /// Medium 0.25 is a bar of 9956 and Hard 0.4 one of 22899: both fell at the rock in front of the first gate
        /// (0.32 of the road, base whole); at 0.45 and 0.65 (17921 and 37211) both walked on to the base with half
        /// their bar. Easy and Psycho are not measured (Psycho's bot loses to the walkers before wave 60).
        /// S5 P2 (ruling 178): Medium 0.25 -> 0.40, a bar of 15930 (body 10620, armour 5310), set for a human on Remco's
        /// won game of 2026-12-02 (9956 died in 38 s on the road without a burrow or a blow); the others stay.
        /// Round B9 (ruling 193): all four x3.5 on Remco's word that the fight was far too easy. Ruling 205: x2.5 of the
        /// values before that (0.3 / 0.4 / 0.4 / 0.6), a Medium bar of 39825, after x3.5 walked through his row to the base.
        /// Ruling 236: Medium 1 -> 0.8, a bar of 31860 (x2 of 0.4 instead of x2.5) after Remco could not drive the raid off;
        /// the others stay.
        /// </summary>
        public static readonly float[] DrillFinaleBoss = { 0.75f, 0.8f, 1f, 1.5f };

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
                Briefing = "A stair of red rock, lava running down both sides. They come in files, nose to tail. Gates at the head of the Stair and at its foot, nothing to build on between: that stretch is the ball's.",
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
                        // S5 M6b (2026-11-29): the head pair one walk cell further from the turn (it was 0.3852 and
                        // 0.4296): the mirror walks the road's other row and put the first gate next to the turn
                        // (RoundATests). The gates keep six cells apart.
                        MainGateShares = new[] { 0.3926, 0.437, 0.6074, 0.6741 },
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
                        Join("Bulwark", 6, 1.3f, LooseBulwarks, loose: true), Join("Emberbat", 10, 1.2f, 1.3f, Nest, StairBatsDelay, nest: StairChannel),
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
                    LastBossShare = StairLastBoss,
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
                        // S5 M6 (the rules stand, the data bends, as Ember Shelf's files): the Stair is the level's one
                        // main road and a surprise comes out of a surprise point, so the Rollers break out of the
                        // lava channel beside the road.
                        Surprise(StairRollersWave, 0, Medium, FromNest(StairChannel, "Roller", 12, WavePattern.Swarm, interval: 0.5f, delay: 3f)),
                        Surprise(StairRollersWave, Hard, Psycho, FromNest(StairChannel, "Roller", 8, WavePattern.Swarm, interval: 0.5f, delay: 3f)),
                    },
                },
                Look = Dressed("C1_18", new LookSpec
                {
                    Background = "#0C0204", Ground = "#3A0C10", Rock = "#4A1A1C", Accent = "#FFD060", Liquid = "#FFD060", LiquidElement = "Fire", Rift = "#FF7A30",
                    Light = "#FFB090", LightIntensity = 1.5f, SunPitch = 38f, SunYaw = -90f, Sky = "#705650", Fog = "#200608", FogDensity = 0.009f,
                    // S5 M6: the first still was red on black and the road could not be told from the slag.
                    // S5 M8d (Remco: as bright as Kestrel Drop): the ground read 4 of 255 beside a road of 126. The ground is
                    // lifted, the road and the grading's contrast come down; the lava is its own light and keeps its look.
                    Bloom = 2f, Vein = 0.6f, GroundLift = 7f, Contrast = 6f,
                    // Specs v2: columns and amber crystal, no Spike, so the two lava levels differ in silhouette too.
                    Props = new[] { "Column", "Crystal", "Column", "Boulder", "Column", "Crystal" },
                    Ambience = "Lava", AmbientRate = 28f, AmbientRise = 0.8f,
                    MossCoverage = 0.9f, Mist = "#5A1A10", GroundLayer = "Ember", AltLayer = "Ember",
                    GroundTint = "#8A706A", GroundTintLift = 2.7f, RoadTint = "#C8B8AC", RoadLift = 1.42f, DecorGlow = "#FFB040",
                    // S5 M6: the lava fall built for this level (ArtSource/S5_model_inventory.md 8) stands in the north channel,
                    // its back to the shoulder and its basin in the lava, where it takes no build cell (at the head of the
                    // Stair it would have stood in the head pair's kill zone).
                    // S5 M6b (2026-11-29): the streams at gain 3 burnt out white and read as three pillars; at 1.5 their
                    // streaks and crust bands show, and a brighter, tighter pool of light is the splash at the foot.
                    // S5 M7a: the streams flow (they are painted in the lower left of the piece's sheet).
                    Landmark = new LandmarkSpec { Name = "Lava fall into the north channel", Mesh = "LavaFall", Cell = new Cell(27, 16), Scale = 1.2f, ClearCells = 2.5f, Glow = "#FFB040", GlowStrength = 1.4f, GlowRadius = 3.2f, EmissionGain = 1.5f, FlowAtlas = new[] { 0f, 0f, 0.45f, 0.38f }, FlowSpeed = 1.5f },
                }),
                RewardGadgets = new[] { "GroundDrone" },
                Source = "HomePlanetIntel",
                Credit = "Dropped from the mothership",
                RewardStory = "The mothership had one more crate for us: the R.A.T., a tracked gun that drives the road and shoots what gets through.",
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L18_Start" },
                    new StorySpec { Kind = "FirstUse", PathObject = "LavaBall", Dialogue = "Dlg_L18_Ball" },
                    new StorySpec { Kind = "WaveStart", Wave = StairRollersWave, Dialogue = "Dlg_L18_Rollers" },
                    new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_L18_Won" },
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
                Briefing = "Dusk over the ravine. Two roads cross it, each on its own span, and everything we have met comes down them. The north span is old. If it goes, all of it comes south.",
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
                        // S5 M6: the banks beside both crossings are bare ground (a liquid keeps off a road, so the
                        // ravine stopped short of it and a gun could stand under the span); the field draws them as
                        // ravine (ApplySpanShoulders), so each road crosses on a span.
                        BareGround = new[]
                        {
                            new Cell(7, 0), new Cell(9, 0), new Cell(7, 3), new Cell(9, 3),
                            new Cell(7, 22), new Cell(9, 22), new Cell(7, 25), new Cell(9, 25),
                        },
                        // S5 M6b (2026-11-29): the block stands over the last stretch, between the track's last
                        // column and the base (it stood west of the track, out of a gun's reach of the stretch).
                        SecondLine = new[] { new Cell(34, 16), new Cell(37, 17) },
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
                    // S5 M6b (2026-11-29): the kill zones as built (Round88mTests; they were LayoutLab's 57 and 27
                    // before rock was scattered). With the second line moved the rock falls elsewhere: the track's
                    // gates now have a little more ground than the long road's, so the long road is the small front.
                    FrontGround = new[] { 34f, 36f },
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
                    LastBossShare = KestrelLastBoss,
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
                        // S5 M7b: a stampede while the north span groans, twelve as played, down the long road. It is
                        // written to the ravine's nest, but it comes in at the road's start: this level has no spawn
                        // origins asset, so the game finds no nest for a creature without an element.
                        // Not on the raid of 31: a raid's creatures walk in at the raid's multiplier.
                        Surprise(KestrelRollersWave, 0, Medium, FromNest(KestrelRavine, "Roller", 12, WavePattern.Swarm, interval: 0.5f, delay: 3f)),
                        Surprise(KestrelRollersWave, Hard, Hard, FromNest(KestrelRavine, "Roller", 9, WavePattern.Swarm, interval: 0.5f, delay: 3f)),
                        Surprise(KestrelRollersWave, Psycho, Psycho, FromNest(KestrelRavine, "Roller", 7, WavePattern.Swarm, interval: 0.5f, delay: 3f)),
                        // S5 M6: Easy does not lean, so its surprise is the default flank down the second road; after
                        // the span has fallen that road is closed (RouteChecks named waves 37 and 42).
                        Surprise(37, 0, 0), Surprise(42, 0, 0),
                    },
                },
                // S5 M6: RouteSpanView cracks the north span from KestrelSpanGroans and drops it on RouteChanged.
                Spans = new[]
                {
                    new SpanSpec { Road = 0, From = new Cell(7, 2), To = new Cell(9, 2) },
                    // S5 M7a: its fall is a focus moment; nobody could tell what had happened.
                    new SpanSpec { Road = 1, From = new Cell(7, 24), To = new Cell(9, 24), Focus = true },
                },
                Routes = new[] { new RouteScheduleSpec { Road = 1, ClosesAtWave = new[] { KestrelSpanFalls }, WarnWaves = KestrelSpanFalls - KestrelSpanGroans, Colour = "#FFA040" } },
                Look = Dressed("C1_19", new LookSpec
                {
                    Background = "#140C1E", Ground = "#5C487E", Rock = "#5A4870", Accent = "#FFA040", Liquid = "#2A6A8A", LiquidElement = "Water", Rift = "#FF8A30",
                    Light = "#FFD6A8", LightIntensity = 1.85f, SunPitch = 40f, SunYaw = -72f, Sky = "#8C84B4", Rim = "#DCEBFF", Fog = "#4A4058", FogDensity = 0.006f,
                    // S5 M6: the first still was night, not dusk, and the ravine was lost in it.
                    // S5 M6b (2026-11-29): still the darkest level of the continent; light 1.9 -> 2.4, ground 2.8 -> 3.8.
                    // S5 M7a: Remco still could not see the creatures. The sun stood at 15 degrees, so flat ground took a
                    // quarter of it whatever its strength: it stands at 40 now, the sky fills the shadows with cool dusk
                    // light, the fog is thinner, and the road is pale under that light (a paler tint burnt out to white).
                    // S5 M8d: a touch darker on Remco's word, light 2.1 -> 1.85; 18 and 20 are matched to it.
                    Bloom = 1.3f, Vein = 0.9f, GroundLift = 6.5f, ShadowTint = "#D4C8FF", HighlightTint = "#FFDDB8", Contrast = 6f,
                    Props = new[] { "Boulder", "Frond", "Boulder", "Crystal", "Frond", "Rock" },
                    Ambience = "Wind", AmbientRate = 8f, AmbientRise = 0.1f,
                    Mist = "#6A4030",
                    GroundTint = "#BCA4D4", RoadTint = "#B4A8A4", RoadLift = 1.3f, DecorGlow = "#FFA040",
                    // S5 M6: the dusk sky; the two spans are what the level is known by (Spans above), no piece beside them.
                    SkyMap = "C1_Dusk", SkyExposure = 1.3f,
                }),
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L19_Start" },
                    new StorySpec { Kind = "WaveStart", Wave = KestrelSpanGroans, Dialogue = "Dlg_L19_Span" },
                    new StorySpec { Kind = "FirstUse", PathObject = "GroundDrone", Dialogue = "Dlg_L19_Rat" },
                    new StorySpec { Kind = "RouteChanged", Road = 1, Dialogue = "Dlg_L19_SpanFalls" },
                    new StorySpec { Kind = "BossSpawn", Enemy = "HiveQueen", Dialogue = "Dlg_L19_Boss" },
                    new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_L19_Won" },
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
                Briefing = "The main drill, at night, under our own floodlights. The pit lies in the middle, a road round each side. The rocks and cracks on the map are where the ground has already moved: build where it comes up, and keep a second line.",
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
                        // S5 M6c: packs of five (eight on the levels before): with eight a small leaning wave could only be
                        // dealt a pack too many or too few (Hard wave 4 stood at 0.78 for 0.70, Medium wave 14 sent the heavy
                        // road one Cragback against seventeen Skitters).
                        Join("Skitter", 1, 2.4f, 0.38f, pack: 5),
                        Join("Prowler", 2, 2f, 1f, pack: 4, lastWave: DrillClimb),
                        Join("Roller", DrillClimb + 1, 1.4f, 1.6f, lastWave: 2 * DrillClimb), Join("Cragback", DrillClimb + 1, 1.5f, 2.4f, lastWave: 2 * DrillClimb),
                        Join("Bulwark", 2 * DrillClimb + 1, DrillThirdClimbBulwarks, LooseBulwarks, loose: true, lastWave: 3 * DrillClimb), Join("Prowler", 2 * DrillClimb + 1, 1.8f, 1f, pack: 6, lastWave: 3 * DrillClimb),
                        Join("Lichenhide", 3 * DrillClimb + 1, 1.4f, 2.6f, pack: 2, loose: true, lastWave: 4 * DrillClimb), Join("Stinger", 3 * DrillClimb + 1, 1f, 2.6f, lastWave: 4 * DrillClimb),
                        Join("FireLarva", 4 * DrillClimb + 1, DrillFifthClimbLarvae, 0.25f, pack: 10, lastWave: 5 * DrillClimb), Join("Bulwark", 4 * DrillClimb + 1, DrillFifthClimbBulwarks, LooseBulwarks, loose: true, lastWave: 5 * DrillClimb),
                        Join("Prowler", 5 * DrillClimb + 1, 1.8f, 1f, pack: 6), Join("Bulwark", 5 * DrillClimb + 1, 1.3f, LooseBulwarks, loose: true),
                        Join("Lichenhide", 5 * DrillClimb + 1, 1.4f, 2.6f, loose: true), Join("Stinger", 5 * DrillClimb + 1, 1f, 2.6f),
                        Join("Roller", DrillFirstStampede, DrillFirstStampedeRollers, 1f, pack: DrillFirstStampedePack, lastWave: DrillFirstStampede),
                        Join("Roller", DrillStampede, DrillStampedeRollers, 1f, pack: DrillStampedePack, lastWave: DrillStampede),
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
                    FinaleBossHealth = DrillFinaleBoss,
                    EarlyBossShare = DraftEarlyBoss,
                    // Specs v2 (ruling 4): Hard's waves behind the Warlord.
                    Crowd = new[] { Crowd(DrillEarlyBossWave + 1, DrillEarlyBossWave + 3, Hard, Hard, DrillAfterWarlordCrowd) },
                    // The cameo's wave is the Gravemaw's alone to surprise.
                    Surprises = new[] { Surprise(DrillCameoWave, 0, Psycho) },
                },
                // S5 M6: the spots are written to the level (BurrowSignature reads them), the rocks on them and the
                // cameo's body are BurrowSpotView's, the weak-point window's glow and ring WeakPointView's. Specs v2: the tremor builds instead of one quake in thirty waves: a quake at 8, a
                // quake that opens a new crack at the pit's rim at 20, a quake at 40, a stronger one at 52 (the pass under the road), the fight.
                // Ruling 196: the Gravemaw raids the north road once, half-way, and comes back for its fight.
                BossRaid = new BossRaidSpot(DrillRaidWave, 0),
                Events = new[]
                {
                    LevelEvent.Quake(DrillFirstQuake),
                    LevelEvent.Quake(DrillCrackQuake, cells: new[] { new Vector2Int(22, 16) }),
                    LevelEvent.Quake(DrillThirdQuake),
                    LevelEvent.Quake(DrillPassUnder, DrillPassUnderStrength),
                },
                // Specs v2 (ruling 9, D6): only the last burrow may pass the gates. The first two spots lie on the
                // north road before its first gate (the west side, where the Gravemaw returns to the road, and in
                // front of gate 1 inside its kill zone), so no burrow between them carries it past a gate; the third
                // is the last burrow's, behind every gate at the head of the second line. S5 M7b: a spot on the
                // lead-in (3, 8) is gone, because it lay before its return and nothing could ever come up there.
                // S5 P2 (rulings 178, 179): a spot between gates 1 and 2 (road 33, among the guns that stand there at
                // wave 60), and the one past the last gate is gone: no gun reached it in either of Remco's games.
                BossSpots = new[] { new Cell(6, 15), new Cell(10, 22), new Cell(18, 20) },
                // S5 M7b: the rocks lie beside the road at their own spots: the Gravemaw comes up out of them and goes to
                // where the road passes the spot (BurrowLandings). Each way there crosses only the rock's own closed
                // ground and the road, so no gun can stand in it. In order: west of the west side,
                // north of the road past the field's edge (it closes two cells, outside the first gate's kill zone), and
                // the closed ground east of the last leg. S5 P2: the third now lies just past the field's north edge
                // outside the road's corner by (18, 20), closing cells (17, 23) and (18, 23) only.
                BossRocks = new[] { new[] { 4f, 14.5f }, new[] { 8.3f, 24.3f }, new[] { 17.5f, 24f } },
                Look = Dressed("C1_20", new LookSpec
                {
                    Background = "#020203", Ground = "#0C0C0E", Rock = "#1C1C20", Accent = "#FFD21E", Rift = "#FF6A1A",
                    Light = "#F4F8FF", LightIntensity = 0.9f, SunPitch = 75f, SunYaw = 0f, Sky = "#22283A", Rim = "#F4F8FF", Fog = "#040406", FogDensity = 0.006f,
                    // S5 M6: the first still was black; the floodlights are stronger and the pit glows.
                    // S5 M8d (Remco: as bright as Kestrel Drop): off the road it was black (2 of 255), mostly the contrast
                    // of 30 and a ground tint that is nearly black in linear light. Same charcoal, readable now.
                    Bloom = 1.7f, Vein = 1f, GroundLift = 8f, Contrast = 10f, Saturation = -5f,
                    Props = new[] { "Rock", "Scree", "Rock", "Scree", "Boulder", "Rock" },
                    Ambience = "Wind", AmbientRate = 10f, AmbientRise = 0.6f,
                    MossCoverage = 1f, Silhouettes = new string[0], Mist = "none",
                    GroundTint = "#2A2A2E", GroundTintLift = 7f, RoadLift = 0.8f, DecorGlow = "#FF6A1A",
                    // S5 M6: the night sky and the drill pan. The level is known by its pit, the surfacing rocks with
                    // their stakes and the beacons round the colony rig (BurrowSpotView): no piece beside them.
                    SkyMap = "C1_Night", SkyExposure = 1.5f, GroundLayer = "Drillpan", AltLayer = "Drillpan",
                }),
                Story = new[]
                {
                    // Dlg_L20_Boss is dropped (S5 decisions: Intro_Gravemaw already plays on the boss's entrance).
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L20_Start" },
                    new StorySpec { Kind = "WaveStart", Wave = DrillFirstQuake, Dialogue = "Dlg_L20_Tremor" },
                    new StorySpec { Kind = "WaveStart", Wave = DrillCrackQuake, Dialogue = "Dlg_L20_Quake2" },
                    // Right after the cameo's moment (S5 M7a: it was the wave after, with nothing left to see).
                    new StorySpec { Kind = "BossCameo", Dialogue = "Dlg_L20_Cameo" },
                    new StorySpec { Kind = "BossDefeated", Enemy = "Gravemaw", Dialogue = "Dlg_L20_Down" },
                    new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_L20_Won" },
                },
                Money = 200 + CrystalMoneyStep * 19,
                StartEnergy = FirstDroneByWaveFour,
            },
        };
    }
}

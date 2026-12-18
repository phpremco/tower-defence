using Game.Balance;
using Game.Levels;
using UnityEngine;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Crystal Plains, levels 11 to 14 (S5; Tools/PlayTest/S5_spec.md): the block of heavy plate. Level 11 is a fortress
    /// of five gates in series with one Bulwark as a teaser, 12 is the wall of plate without the Railgun, 13 hands the
    /// Railgun over on a mesa of long sight lines and 14 opens three fronts, one per element, with the first Stingers.
    /// DRAFT (2026-11-27, written outside Unity): the maps pass LayoutChecks in the LayoutLab tool; every wave number is
    /// a first value, nothing here was played by a bot. Lines marked TODO(unity) wait for runtime code.
    /// SPECS V2 (2026-11-28, after the design critique; Tools/PlayTest/S5_specs_v2_report.md): bare ground on Basalt
    /// Gate's lead-in, the bosses spread over the roster, no second boss on the exact half, Hard's walkers at 1,
    /// the plate procession, the authored plug on the mesa and the rotating fronts of Hollow Strata.
    /// </summary>
    public static partial class LevelSpecs
    {
        // The path index of a level's second road as the level asset numbers it (LevelShape: RoadInput.PathIndex 3).
        // TODO(unity): verify against the generated asset's surprise paths before a DownPath(...) below is trusted.
        private const int SecondRoadPath = 3;

        // Ironback Pass wears the Northern Crown's snow (ArtSource/S5_model_inventory.md 9: no set of its own was built).
        private const string SnowLayer = "Env/NorthernCrown/Tiling/North_Snow";
        private const int MainRoadPath = 0;

        /// <summary>Curator's ruling on specs v2: an authored group takes at most this share of its wave's budget; the rest walks as escort.</summary>
        public const float AuthoredEscortShare = 0.6f;

        // Basalt Gate: the plate procession (specs v2: one Bulwark, then two, then three, each a wave of its own
        // kind of trouble for the gates) and the Brood Mother of Hard and Psycho, a wave past the half.
        public const int BasaltWaves = 24;
        public const int BasaltEarlyBossWave = 13;
        public const int BasaltLoneBulwarkWave = 10;
        public const int BasaltBulwarkPairWave = 16;
        public const int BasaltBulwarkTrioWave = 21;

        // The rift in the bare lead-in, counted from 1 in the level's nests: the procession comes out of it.
        private const int BasaltRift = 1;

        // The rift west of Longshot Mesa's first column (S5 M4b): the plug and the two-leg wave come out of it.
        private const int MesaRift = 1;

        // Seconds between two Bulwarks of the procession: 8.4 cells at their pace, so each one meets a gate alone.
        private const float ProcessionGap = 12f;

        // Ironback Pass: the squall that blanks the preview, and the Bulwarks on the quiet front inside it.
        public const int IronbackWaves = 30;
        public const int IronbackEarlyBossWave = 17;
        public const int IronbackWhiteoutFrom = 19;
        public const int IronbackWhiteoutTo = 20;

        // Longshot Mesa: the plug (three plates nose to tail, the swarm stacked behind them) and the wave that walks
        // two legs at once (Rollers down the east column while Bulwarks are still on the west one).
        public const int MesaWaves = 28;
        public const int MesaEarlyBossWave = 12;
        public const int MesaPlugWave = 16;
        public const int MesaTwoLegsWave = 24;
        // S5 M7b (Remco: more Rollers in a pack): the stampede of wave 24 as written on Medium and on Hard.
        public const int MesaStampede = 10;
        public const int MesaStampedeHard = 8;
        public const float MesaPlugCrowd = 0.6f;

        // Hollow Strata: the nests in the order of the level's fronts (rift, sand, pool), the wave they all open,
        // and the last wave on which a plain wave walks two of the three roads (specs v2: never three fronts at once
        // before wave 26 but on a heavy wave).
        public const int StrataWaves = 34;
        public const int StrataEarlyBossWave = 20;
        public const int StrataAllNestsWave = 25;
        public const int StrataLastRotatingWave = 25;
        public const int StrataThirdFrontFrom = 5;
        public const int StrataFirstBulwark = 9;
        public const int StrataFirstStinger = 13;
        public const float StrataAllNestsCrowd = 0.6f;
        // rRED: on Easy (the slowest spawn tempo) the loose Skitters walk a little closer: wave 27's ground stream ran
        // 60.8 s, past the Chrono Field (ProjectGenerator.ChronoFieldSeconds, Round88aFeelTests). Medium to Psycho keep LooseRunners.
        private const float StrataEasyRunners = 0.95f;
        private const int StrataRift = 1;
        private const int StrataSand = 2;
        private const int StrataPool = 3;

        // Seconds between two Bulwarks that walk "a blast apart": 2.1 cells at their pace of 0.7, wider than a Cannon
        // shell's splash (1.2), so the slug that ignores plate is the answer and the shell is not (S5 3.1).
        private const float LooseBulwarks = 3f;

        /// <summary>
        /// DRAFT first values (S5 1.2; the curator's ruling after C4: Hard is set on the sensible bot, 2.3 proved too
        /// hard): the walkers of levels 11 to 14 per difficulty. One-road maps whose defence can stand before the first
        /// gate (11, 13) start a step above the maps of fronts (12, 14), where Hard is carried by the gates.
        /// </summary>
        // Specs v2 (critique, ruling 4): every Hard starts at 1 and the ladder raises it; Psycho keeps its first value.
        // S5 M4e: Basalt Gate's Hard one notch up (it was a step easy at 1). 1.2 and 1.4 were tried too: the sensible bot
        // keeps the base whole on seeds 1-3 at each, so the walkers' share is not the lever that makes this Hard bite.
        public static readonly float[] BasaltWalkers = { 1f, 1.8f, 2.3f, 2.97f }; // Round rC1B, the pressure judge on the expected player (HumanPlans Average on Easy/Medium, Skilled on Hard/Psycho; were 1 / 1 / 1.1 / 2.05): see Docs/BALANCE_PLAYBOOK.md, rC1B.
        // S5 M4c (curator, 2026-11-28): Hard on 12, 13 and 14 was lost by the sensible bot in the middle of the level
        // at 1; lowered until it wins seeds 1 to 3 (the rungs are in Tools/PlayTest/rM4c_status_section.md). Basalt
        // Gate's Psycho went 1.4 to 2.05: the sensible bot won it with the base untouched, and 2.05 is the most its
        // floor allows under the last boss's bar.
        // S5 M4d (curator, 2026-11-28): Longshot Mesa's scalar went 1.7 to 1.3 (wave_tuning.txt), so its Hard walkers
        // are back at 0.7 (were 0.45) and its early boss at 0.8 (was 0.65): the sensible bot wins seeds 1 to 3 with
        // the base hurt on two. Basalt Gate's scalar went 1.2 to 1.3.
        public static readonly float[] IronbackWalkers = { 0.65f, 0.65f, 0.53f, 1.75f }; // Round rC1B, the pressure judge on the expected player (HumanPlans Average on Easy/Medium, Skilled on Hard/Psycho; were 1 / 1 / 0.7 / 1.25): see Docs/BALANCE_PLAYBOOK.md, rC1B.
        public static readonly float[] MesaWalkers = { 1f, 1.45f, 1.15f, 1.8f }; // Round rC1B, the pressure judge on the expected player (HumanPlans Average on Easy/Medium, Skilled on Hard/Psycho; were 1 / 1 / 0.7 / 1.4): see Docs/BALANCE_PLAYBOOK.md, rC1B.
        public static readonly float[] StrataWalkers = { 1f, 1f, 0.45f, 1.08f }; // Round rC1B, the pressure judge on the expected player (HumanPlans Average on Easy/Medium, Skilled on Hard/Psycho; were 1 / 1 / 0.56 / 1.25): see Docs/BALANCE_PLAYBOOK.md, rC1B.

        /// <summary>
        /// S5 M4c (curator, 2026-11-28): the last boss's share of its formula bar (WaveScriptSpec.LastBossShare), the
        /// boss ladder's lever on these four levels (WaveFormulaTests: a last boss is never under the level before
        /// it, nor Hard's under Medium's). The plated walkers put the floors of Thousand Steps (Psycho) and Longshot
        /// Mesa above the formula bars of the levels after them; the bosses are raised, not the walkers.
        /// </summary>
        /// <summary>
        /// S5 M4d (curator, 2026-11-28): Ironback Pass's track has 26 cells of ground against the long road's 69, so a
        /// Medium wave leaning on it leaned 53.8 %: one plated body filled that alone and the preview named a road
        /// whose row was the shorter one (three waves). On Medium the track takes the whole lean (60 %), so loose
        /// bodies are dealt to it beside the plate. Hard and Psycho (57.5 % and 61.3 %) held the rule and are left.
        /// </summary>
        public static readonly float[] IronbackLeanGroundFloor = { 0f, 1f, 0f, 0f };

        // S5 M4d: with Longshot Mesa's floors down, Hollow Strata's shares came down (were 1.23 / 1.68 / 1.37 / 1.81)
        // and the Mesa's own Hard (was 1.45). Basalt Gate's scalar of 1.3 lifts its Medium and Psycho floors, so its
        // Hard (1.07) and the Psycho of Ironback (1.94) and the Mesa (1.83) follow it up the ladder.
        // S5 M4f: Hard has no room here: at 1.45 its last boss (7130) stood over Ironback Pass's (5375,
        // WaveFormulaTests.TheLastBoss_GrowsWithTheLevel); 1.09 is the most the ladder allows without raising 12 to 14.
        public static readonly float[] BasaltLastBoss = { 1f, 1f, 1.96f, 1.92f }; // Round rC1B (were 1 / 1 / 1.07 / 1.92): the floors the last-boss ladder needs after the rC1B walkers (each level's last boss at least the one before on its difficulty, and above the difficulty below).
        public static readonly float[] IronbackLastBoss = { 1f, 1.15f, 1.36f, 1.94f }; // Round rC1B (were 1 / 1 / 1.03 / 1.94): the floors the last-boss ladder needs after the rC1B walkers (Thousand Steps, level 10, is the step before: Basalt Gate is flagged).
        public static readonly float[] MesaLastBoss = { 1f, 1f, 1.65f, 1.92f }; // Round rC1B (were 1 / 1 / 1.12 / 1.83): the floors the last-boss ladder needs after the rC1B walkers (each level's last boss at least the one before on its difficulty, and above the difficulty below).
        public static readonly float[] StrataLastBoss = { 1f, 1.91f, 1.6f, 1.86f }; // Round rC1B (were 1 / 1.29 / 1.07 / 1.74): the floors the last-boss ladder needs after the rC1B walkers (each level's last boss at least the one before on its difficulty, and above the difficulty below).

        /// <summary>DRAFT first values: the second boss of Hard and Psycho walks in a little under its bar on Hard (rounds B to C4: the cell is lost on it first).</summary>
        public static readonly float[] DraftEarlyBoss = { 1f, 1f, 0.9f, 1.1f };

        /// <summary>
        /// S5 M4f: Basalt Gate's Hard was a step easy and the walkers' share did not make it bite (M4e), nor did a
        /// start of 400 for 470 alone: its early boss walks in well over its bar on Hard.
        /// </summary>
        public static readonly float[] BasaltEarlyBoss = { 1f, 1f, 1.4f, 1.1f };

        /// <summary>
        /// S5 M4c: Longshot Mesa's own early boss on Hard. The Core Wisp of wave 12 outlived six waves behind the crowd at
        /// the gates on seeds 2 and 3 of the sensible bot and was hitting the base on wave 18 (the Glass Meadows pattern
        /// of round B).
        /// </summary>
        public static readonly float[] MesaEarlyBoss = { 1f, 1f, 0.8f, 1.1f };

        // S5 1.3: levels 14 to 19 can pay for their first repair drone by wave 3 on Medium, before the first Stingers.
        // TODO(unity): hold the wave with WaveTiming.FirstDroneWave as RoundATests does for 50; 70 is arithmetic, not measured.
        private static readonly int[] FirstDroneByWaveThree = { 70, 70, 70, 70 };

        // Hollow Strata, specs v2: until wave 25 a plain wave walks two of the three roads and the pair changes wave
        // by wave, so the preview asks one question (which hole is quiet); a heavy wave walks all three, as every
        // wave does from 26 on (SplitFronts). The first four waves keep the rock's and the sand's road (start money
        // opens two fronts). Each pair that names the Hard boss's wave holds the first road: the boss walks it.
        private static RoadSpec[] StrataRotation(string rhythm)
        {
            MainRoads[] pairs = { MainRoads.First | MainRoads.Third, MainRoads.Second | MainRoads.Third, MainRoads.Both };
            var plan = new System.Collections.Generic.List<RoadSpec>();
            int turn = 0;
            for (int wave = 1; wave <= StrataLastRotatingWave; wave++)
            {
                if (wave < StrataThirdFrontFrom)
                {
                    plan.Add(OnRoads(wave, MainRoads.Both));
                    continue;
                }

                bool everyRoad = rhythm[wave - 1] == 'H' || wave == StrataAllNestsWave;
                if (everyRoad)
                {
                    continue;
                }

                MainRoads pair = pairs[turn++ % pairs.Length];
                if (wave == StrataEarlyBossWave && (pair & MainRoads.First) == 0)
                {
                    pair = pairs[turn++ % pairs.Length];
                }

                plan.Add(OnRoads(wave, pair));
            }

            return plan.ToArray();
        }

        private const string StrataRhythm = "PPRPPH" + "PRPPHP" + "PRPPHP" + "RPPHPP" + "PPRPHP" + "PRPP";

        private static CampaignLevelSpec[] Crystal11To14 => new[]
        {
            // A fortress road: five single gates in series, each with a kill zone of its own between blocks of basalt.
            new CampaignLevelSpec
            {
                Key = "C1_11",
                Name = "Basalt Gate",
                LastBossRaisedOnPurpose = true,
                LastBossRaisedReason = "Round rC1B: the walkers are raised for the expected player (the defence of this one-road map stands before the first gate and the judge left the gates whole), and the boss stays the toughest thing its level sends, so its floor follows them.",
                Area = "Basalt gate",
                Briefing = "Black basalt columns and five gates in a row, one behind the other. No gate's guns reach the next: hold them in depth. Something heavy is far back in the column.",
                Tint = "Basalt",
                Layout = new LayoutSpec
                {
                    // S5 draft, the series map: one road that winds in from the south-west (two short columns), runs east
                    // along the north wall, turns down the east side, comes back west through the middle and leaves
                    // east along the south edge to the base. Five single gates stand on the north run, the east side
                    // and the middle run, thirteen walk cells apart and more than a ground gun's double reach from
                    // each other: five kill zones (MinGateGroups 5), none of which reaches the next gate. Blocks of
                    // basalt (raised ground) stand between the gates. One rift in the lead-in.
                    // S5 M4b (2026-11-28): the middle run lies on row 8 (it was 12) and the second line east of it, so the
                    // drawn south flight route passes within a screen of the fifth gate, as written and mirrored; that
                    // gate's zone is the smallest of the five (13 cells: the strip south of the run is closed ground).
                    // Specs v2: the lead-in (both columns, the pocket between them and the ground east of the second
                    // column up to the first gate's zone) is bare ground, so the first gun stands at gate 1 and the
                    // depth of the fortress is not optional. The east side stands two cells further east (the road is
                    // 141 cells, the longest the checks take), which is what lets five gates stay five zones: they stand
                    // nine, nine, twelve and twenty-two walk cells apart. The forward window (35 to 75 % of the walk)
                    // holds no five gates eighteen apart, so the last two, which shared a zone at nine cells, are the
                    // ones set wide (ruling 8).
                    Key = "C1_11", Template = RoadTemplate.Hook, Seed = 111, Width = 44, Height = 24, Legs = 5, Gates = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 21), new Cell(5, 21), new Cell(5, 3), new Cell(12, 3), new Cell(12, 21), new Cell(42, 21),
                            new Cell(42, 8), new Cell(20, 8), new Cell(20, 3), new Cell(43, 3),
                        },
                        MainGateShares = new[] { 0.3688, 0.4326, 0.4965, 0.5816, 0.7376 },
                        BareGround = new[]
                        {
                            new Cell(0, 0), new Cell(11, 23),
                            new Cell(12, 0), new Cell(17, 15),
                        },
                        Plateaus = new[]
                        {
                            new Cell(20, 15), new Cell(25, 18),
                            new Cell(33, 15), new Cell(36, 18),
                            new Cell(26, 12), new Cell(29, 14),
                        },
                        SecondLine = new[] { new Cell(33, 5), new Cell(38, 6) },
                        Nests = new[] { new Cell(8, 12) },
                        ApproachFlats = string.Empty,
                        // S5 M4b (2026-11-28): no written flight routes. Positional raids belong to a map of fronts
                        // (Round88nTests: a script's route fronts follow the map's written routes) and this map has one
                        // road. The spots before the base lie two cells further back than usual, out of a sky gun's
                        // reach of the east edge.
                        EmergencyBack = 6,
                        MinGateGroups = 5,
                    },
                    Terrain = new[] { new TerrainShare("Stone", 0.03f) },
                    Nests = new[] { new NestCount("Stone", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_11",
                    Waves = BasaltWaves,
                    Budget = 11f, FinalBudget = 200f,
                    // A breather after Thousand Steps: Cragbacks three abreast and the soft packs of the plains, Shalebats
                    // out of the rift in the lead-in. Five kinds with the Skyray, so the Bulwark's waves list six.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 8), Join("Cragback", 2, 1.5f, 2.2f, pack: 3), Join("Prowler", 3, 2f, 1f, pack: 5),
                        Join("Skitter", 4, 1.4f, LooseRunners, loose: true), Join("Shalebat", 6, 1.3f, 1.4f, Nest, 8f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    // No raid before wave 17 on Easy to Hard (the spec's "none before wave 10" of 14 on the long level):
                    // the depth of the fortress is learnt on the ground first. Specs v2: the second raid is wave 20,
                    // four waves clear of the Pack Alpha (it was 23, one wave before a boss at speed 1.3); Psycho's
                    // third is wave 14, the wave after its Brood Mother.
                    AirWaves = new[] { 17, 20, 14 },
                    // rTUN: the lost Medium run kept its gates whole and lost the base to Skyrays alone (waves 21-24): lighter raids on Medium.
                    AirRaidScale = new[] { 1f, 0.6f, 1f },
                    AirWavesPerDifficulty = new[] { 1, 2, 2, 3 },
                    AirSprinkleFrom = Hard,
                    // Build-up to a heavy wave at 6, the first Bulwark at 10, a peak at 11, the Brood Mother at 13
                    // (Hard and Psycho: a ground boss, no air boss before the level's first raid), the pair at 16, a
                    // heavy wave at 18, the three at 21, a last heavy wave and the Pack Alpha on a plain one.
                    Rhythm = "PPRPPH" + "PRPPHP" + "PRPPPH" + "RPPHPP",
                    Bosses = new[] { Boss(BasaltWaves, "PackAlpha"), Boss(BasaltEarlyBossWave, "BroodMother", Hard) },
                    WalkerShare = BasaltWalkers,
                    LastBossShare = BasaltLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = BasaltEarlyBoss,
                    // The level's surprise (S5 1.5; specs v2, ruling 8): the plate procession. One Bulwark walks in
                    // as wave 10, two as wave 16 and three as wave 21, twelve seconds apart, so each meets the gates
                    // alone. An authored group is paid from its wave's budget and a Bulwark costs more than wave 10
                    // holds (composed with Tools/WaveHash), so the procession is the wave: the road is the plate's,
                    // as the spec's lone creature was, and it grows. The lead-in is bare, so it reaches the gates.
                    // S5 M4b (2026-11-28, the curator's ruling: the rules stand, the data bends): a surprise is a group
                    // of three out of a surprise point, never a stray down the main road. The lone Bulwark of wave 10 is
                    // a teaser behind its wave (outside the budget, as Hollow Strata's debuts are); the procession is
                    // three Bulwarks out of the rift in the bare lead-in, twelve seconds apart, on waves 16 and 21 (two
                    // as written on Hard and Psycho, where the count multiplier makes three of them).
                    Teasers = new[] { Teaser("Bulwark", BasaltLoneBulwarkWave, 1) },
                    Surprises = new[]
                    {
                        Surprise(BasaltBulwarkPairWave, 0, Medium, FromNest(BasaltRift, "Bulwark", 3, interval: ProcessionGap, delay: 2f)),
                        Surprise(BasaltBulwarkPairWave, Hard, Psycho, FromNest(BasaltRift, "Bulwark", 2, interval: ProcessionGap, delay: 2f)),
                        Surprise(BasaltBulwarkTrioWave, 0, Medium, FromNest(BasaltRift, "Bulwark", 3, interval: ProcessionGap, delay: 2f)),
                        Surprise(BasaltBulwarkTrioWave, Hard, Psycho, FromNest(BasaltRift, "Bulwark", 2, interval: ProcessionGap, delay: 2f)),
                    },
                },
                Look = Dressed("C1_11", new LookSpec
                {
                    // S5 M4e: warm charcoal under a warm white light (it was blue-grey under a cold one): the frame stood too
                    // close to Thousand Steps, the blue level before it.
                    Background = "#0E0C0B", Ground = "#2E2B28", Rock = "#44403C", Accent = "#9FB4D0", Rift = "#FFB04A",
                    Light = "#F0DCC4", LightIntensity = 1.45f, SunPitch = 60f, SunYaw = 0f, Sky = "#4E453C", Fog = "#181512", FogDensity = 0.008f,
                    Bloom = 1.2f, Vein = 0.3f, GroundLift = 1.3f,
                    Props = new[] { "Column", "Boulder", "Column", "Scree", "Column", "Boulder" },
                    Ambience = "None", AmbientRate = 5f,
                    MossCoverage = 0.9f, Silhouettes = new[] { "Ridge" }, GroundLayer = "Basalt", AltLayer = "Basalt",
                    GroundTint = "#968E86", DecorGlow = "#FFB04A",
                    // S5 M4e: the road is basalt flagstone, not the continent's lilac cobble; the layer is as dark as the
                    // ground's, so it is lifted to read.
                    RoadLayer = "Basalt", RoadTint = "#DCD6CC", RoadLift = 2.4f, PlainProps = new[] { "Boulder" },
                    // Specs v2: the colonnade stands in the gap between the lead-in's U-turn and the foot of the last
                    // column, so the two bottom roads read as two roads.
                    Landmark = new LandmarkSpec { Name = "Colonnade between the lead-in and the last leg", Mesh = "Landmark_Colonnade", Cell = new Cell(16, 7), Scale = 0.9f, Glow = "#FFB04A", GlowStrength = 0.6f, GlowRadius = 3.5f, EmissionGain = 1.6f },
                }),
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L11_Start" },
                    new StorySpec { Kind = "FirstSighting", Enemy = "Bulwark", Dialogue = "Dlg_L11_Armour" },
                    new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_L11_Won" },
                },
                Money = 200 + CrystalMoneyStep * 10,
                StartEnergy = FirstDroneByWaveFour,
            },

            // The wall: heavy plate on two fronts and no Railgun yet. The base stands on the west edge.
            new CampaignLevelSpec
            {
                Key = "C1_12",
                Name = "Ironback Pass",
                Area = "Ironback pass",
                Briefing = "A pass between two rock walls, snow on the wind. They have grown plate and they come down both roads. Shells strip it, mines crack it. Hold until Voss has an answer.",
                Tint = "Pass",
                Layout = new LayoutSpec
                {
                    // S5 draft: two fronts written with the base in the east and mirrored (Flip). The long road winds
                    // down from the north wall over three legs, three gates on its middle leg; the track runs along
                    // the south wall, two gates on it, and joins eleven cells before the base. Two sheets of ice: one
                    // between the first two legs of the long road and one south of the middle leg, west of the gates,
                    // so the ground between the fronts is not one field. The pass walls are ridges of raised ground
                    // along the north and the south edge.
                    Key = "C1_12", Template = RoadTemplate.LateJoin, Seed = 112, Width = 42, Height = 24, Legs = 3, Gates = 5, Plazas = 1,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[] { new Cell(0, 21), new Cell(36, 21), new Cell(36, 15), new Cell(8, 15), new Cell(8, 10), new Cell(41, 10) },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(30, 2), new Cell(30, 10) },
                        MainGateShares = new[] { 0.5, 0.555, 0.61 },
                        SecondGateShares = new[] { 0.41, 0.53 },
                        Liquids = new[]
                        {
                            // S5 M4f: to x 10, not 12: the lake's shore reached into the footprint of the gate at (29, 16)
                            // of the flipped map (DecorClearanceTests). No further: the two cells it gives up are ground
                            // of the long road's kill zone (69 in the script, 71 as built, within Round88mTests' slack).
                            new LiquidRect("Ice", new Cell(4, 17), new Cell(10, 19)),
                            new LiquidRect("Ice", new Cell(2, 5), new Cell(12, 8)),
                        },
                        SecondLine = new[] { new Cell(33, 6), new Cell(36, 7), new Cell(31, 12), new Cell(32, 12) },
                        ApproachFlats = string.Empty,
                        NorthAirVia = new[] { new Cell(20, 17), new Cell(41, 19) },
                        SouthAirVia = new[] { new Cell(21, 3), new Cell(41, 3) },
                        Flip = true,
                    },
                    Terrain = new[] { new TerrainShare(LayoutTerrain.RaisedName, 0.04f) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_12",
                    Waves = IronbackWaves,
                    SplitFronts = true,
                    // TODO(unity): the kill zones as built (Round88mTests holds them); LayoutLab's count before rock is scattered.
                    FrontGround = new[] { 69f, 26f },
                    LeanGroundFloor = IronbackLeanGroundFloor,
                    AirRouteFronts = new[] { 0, 1 },
                    Budget = 12f, FinalBudget = 210f,
                    // Heavy plate in earnest: Bulwarks a blast apart, from wave 11 on Easy and Medium (after the model's
                    // player can afford the second Cannon: CounterAffordability) and from wave 8 on Hard and Psycho,
                    // with a Skitter escort heavy enough that Cannons alone drown. Specs v2: Prowler packs join, so
                    // thirty waves are not walked by three kinds: five kinds with the Skyray.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.8f, 0.36f, pack: 8), Join("Cragback", 2, 1.4f, 2.4f), Join("Skitter", 3, 1.6f, LooseRunners, loose: true),
                        Join("Prowler", 3, 1.8f, 1f, pack: 5),
                        Join("Bulwark", 11, 1.3f, LooseBulwarks, maxDifficulty: Medium, loose: true), Join("Bulwark", 8, 1.3f, LooseBulwarks, minDifficulty: Hard, loose: true),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    // Raids at 9 and 22 to 27, three waves or more clear of the Roller King of wave 17 and off the squall.
                    AirWaves = new[] { 9, 24, 27, 6, 22 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up, the first plate at 8 or 11, one heavy wave at 11, plain waves, the Roller King at 17
                    // (Hard and Psycho: a fast boss tests a defence of Cannons), the squall at 19 and 20, a late climb
                    // to the Crystal Warlord. Specs v2 (ruling 4): Hard's run of raid, plain, heavy, rush, plain, heavy,
                    // boss over waves 9 to 15 is broken up: wave 14 is plain and the boss walks in two waves later.
                    Rhythm = "PRPPHP" + "RPPPHR" + "PPPRPP" + "PPHRPP" + "HPRPHP",
                    // CrystalWarlord's plate regrowth is kept small here (S5 2): TODO(unity) a per-level share of the
                    // boss's regrowth does not exist; BOSSES.md and BossDefinition carry it for now.
                    Bosses = new[] { Boss(IronbackWaves, "CrystalWarlord"), Boss(IronbackEarlyBossWave, "RollerKing", Hard) },
                    WalkerShare = IronbackWalkers,
                    LastBossShare = IronbackLastBoss,
                    EarlyBossShare = DraftEarlyBoss,
                    // The level's surprise (S5 1.5, weather): during the squall the preview is blank and wave 20 walks
                    // the long road alone. S5 M4b (2026-11-28, the curator's ruling: the rules stand, the data bends):
                    // the plate that walked the quiet track is gone; the track is a main road and a surprise comes out
                    // of a surprise point, which this map does not have. The squall is the level's event.
                    RoadPlan = new[] { OnRoads(IronbackWhiteoutTo, MainRoads.First) },
                },
                // The squall: the preview, the split per road and the lean call are blank for the span (WhiteoutView draws it).
                Events = new[] { LevelEvent.Whiteout(IronbackWhiteoutFrom, IronbackWhiteoutTo) },
                Look = Dressed("C1_12", new LookSpec
                {
                    Background = "#1A1E24", Ground = "#8E98A6", Rock = "#4A505A", Accent = "#CFE8FF", Liquid = "#CFE8FF", LiquidElement = "Ice",
                    Light = "#E6F0FF", LightIntensity = 1.5f, SunPitch = 30f, SunYaw = 150f, Sky = "#6A7686", Rim = "#E6F2FF", Fog = "#5A6878", FogDensity = 0.02f,
                    Bloom = 1.3f, Vein = 0.2f, GroundLift = 2f, Saturation = -10f,
                    Props = new[] { "Snowdrift", "IceShard", "Boulder", "Snowdrift", "IceShard", "Boulder" },
                    Ambience = "Blizzard", AmbientRate = 30f, AmbientRise = -0.3f, AmbientDriftX = 0.6f,
                    Silhouettes = new[] { "Ridge" }, Mist = "#FFFFFF", GroundLayer = SnowLayer, AltLayer = SnowLayer,
                    // Specs v2: a darker snow (it was #DCE6F0), so white and blue units do not stand white on white.
                    // TODO(unity): a still with a Gun Turret and Spencer at a gate before the look is called done.
                    GroundTint = "#AEB8C4", RoadTint = "#4A4F5A", DecorGlow = "#CFE8FF", MistStrength = 0.3f,
                    Landmark = new LandmarkSpec { Name = "Frozen fall on the north wall", Mesh = "FrozenFall", Cell = new Cell(22, 25), Scale = 1.4f, Glow = "#CFE8FF", GlowStrength = 0.35f, GlowRadius = 3.5f, EmissionGain = 1.5f },
                }),
                RewardTower = "Railgun",
                Source = "HomePlanetIntel",
                Credit = "Dr. Voss's answer to the plate",
                RewardStory = "Dr. Voss found the answer to the plate: a slug at a fraction of light speed. Armour or not, it goes through.",
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L12_Start" },
                    // One wave ahead of the span: the squall closes in over the wave before the first one it hides
                    // (LevelEventSchedule.WhiteoutOver), and unannounced it read as a fault (Remco 2026-11-28).
                    new StorySpec { Kind = "WaveStart", Wave = IronbackWhiteoutFrom - 1, Dialogue = "Dlg_L12_Whiteout" },
                    new StorySpec { Kind = "BossSpawn", Enemy = "CrystalWarlord", Dialogue = "Dlg_L12_Boss" },
                    new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_L12_Won" },
                },
                Money = 200 + CrystalMoneyStep * 11,
                StartEnergy = FirstDroneByWaveFour,
            },

            // The Railgun's first field: two mesas between three long columns of road, sight lines only a slug can use.
            new CampaignLevelSpec
            {
                Key = "C1_13",
                Name = "Longshot Mesa",
                Area = "Longshot mesa",
                Briefing = "Two mesas and a road in long straight legs round them. The Railgun is yours: from a mesa it sees a leg on either side. They walk apart now, so every slug has to count.",
                Tint = "Mesa",
                Layout = new LayoutSpec
                {
                    // S5 draft: one road in three long columns (up the west, down the middle, up the east) with the
                    // two mesas between them, eleven cells of ground from leg to leg: a ground gun on a mesa's rim
                    // reaches the leg beside it and no further, a Railgun in the middle of a mesa (reach 6, 6.6 on
                    // the high ground) sees the leg on either side. A pair of gates on
                    // the middle column and a pair on the south run between the middle and the east column, more
                    // than a ground gun's double reach apart: two kill zones (D1).
                    // TODO(unity): LongGunPerches + LayoutChecks.LongGunReach (S5 3.1) are round D's; the mesas are
                    // written as plain raised blocks (Plateaus), which the terrace checks do not read.
                    Key = "C1_13", Template = RoadTemplate.Hook, Seed = 113, Width = 44, Height = 24, Legs = 3, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 2), new Cell(6, 2), new Cell(6, 21), new Cell(20, 21), new Cell(20, 3), new Cell(34, 3),
                            new Cell(34, 21), new Cell(43, 21),
                        },
                        MainGateShares = new[] { 0.4388, 0.5, 0.6327, 0.6939 },
                        Plateaus = new[]
                        {
                            new Cell(10, 6), new Cell(16, 17),
                            new Cell(24, 8), new Cell(30, 18),
                        },
                        SecondLine = new[] { new Cell(38, 12), new Cell(40, 14), new Cell(28, 22), new Cell(31, 23) },
                        Nests = new[] { new Cell(2, 11) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Stone", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_13",
                    Waves = MesaWaves,
                    Budget = 12f, FinalBudget = 205f,
                    // The Railgun's fight: Bulwarks loose and in pairs, a blast apart. Skitter packs and Rollers keep the
                    // stream guns in the plan, Cragbacks are the light plate between. Five kinds with the Skyray.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 8), Join("Cragback", 2, 1.3f, 2.4f), Join("Skitter", 3, 1.4f, LooseRunners, loose: true),
                        Join("Bulwark", 4, 1.6f, LooseBulwarks, loose: true), Join("Roller", 6, 1.2f, 1.6f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 9, 20, 26, 7, 18 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up, a heavy wave at 11, the Core Wisp at 12 (Hard and Psycho: a Laser's target, so the
                    // Railgun's level keeps a mix of guns), the plug at 16, a heavy wave at 17, the two-leg wave at 24,
                    // a last heavy wave and the Crystal Warlord on a plain one.
                    Rhythm = "PPRPHP" + "RPPPHP" + "RPPPHP" + "RPPPRP" + "HPRP",
                    Bosses = new[] { Boss(MesaWaves, "CrystalWarlord"), Boss(MesaEarlyBossWave, "CoreWisp", Hard) },
                    WalkerShare = MesaWalkers,
                    LastBossShare = MesaLastBoss,
                    AuthoredShare = AuthoredEscortShare,
                    EarlyBossShare = MesaEarlyBoss,
                    // The plug's wave is thin, so the plug is the wave.
                    Crowd = new[] { Crowd(MesaPlugWave, MesaPlugWave, 0, Psycho, MesaPlugCrowd) },
                    // The level's surprises, authored (specs v2, ruling 6: a plain heavy wave is no surprise).
                    // Wave 16, the plug: three Bulwarks nose to tail, a shell's splash apart, and thirty Skitters
                    // stacked behind them six seconds later. Break the plug late and the swarm arrives whole. Two and
                    // twenty as written on Hard and Psycho (the count multiplier makes three and thirty of them).
                    // Wave 24, two legs at once: Rollers go first and are on the east column while loose Bulwarks are
                    // still on the west one, which a Railgun in the middle of a mesa sees and a gun on a rim does not.
                    Surprises = new[]
                    {
                        // S5 M4b (2026-11-28, the curator's ruling: a surprise comes out of a surprise point): both
                        // come out of the rift west of the first column, a few cells into the walk.
                        Surprise(MesaPlugWave, 0, Medium, FromNest(MesaRift, "Bulwark", 3, interval: 1f), FromNest(MesaRift, "Skitter", 30, interval: 0.25f, delay: 6f)),
                        Surprise(MesaPlugWave, Hard, Psycho, FromNest(MesaRift, "Bulwark", 2, interval: 1f), FromNest(MesaRift, "Skitter", 20, interval: 0.25f, delay: 6f)),
                        // S5 M7b (Remco: more Rollers in a pack): ten as played on Medium and Hard (eight times
                        // Hard's count multiplier), six as written on Easy and Psycho, as it was.
                        Surprise(MesaTwoLegsWave, 0, 0, FromNest(MesaRift, "Roller", 6, WavePattern.Swarm, interval: 0.5f), FromNest(MesaRift, "Bulwark", 3, interval: LooseBulwarks, delay: 8f)),
                        Surprise(MesaTwoLegsWave, Medium, Medium, FromNest(MesaRift, "Roller", MesaStampede, WavePattern.Swarm, interval: 0.5f), FromNest(MesaRift, "Bulwark", 3, interval: LooseBulwarks, delay: 8f)),
                        Surprise(MesaTwoLegsWave, Hard, Hard, FromNest(MesaRift, "Roller", MesaStampedeHard, WavePattern.Swarm, interval: 0.5f), FromNest(MesaRift, "Bulwark", 3, interval: LooseBulwarks, delay: 8f)),
                        Surprise(MesaTwoLegsWave, Psycho, Psycho, FromNest(MesaRift, "Roller", 6, WavePattern.Swarm, interval: 0.5f), FromNest(MesaRift, "Bulwark", 3, interval: LooseBulwarks, delay: 8f)),
                    },
                },
                Look = Dressed("C1_13", new LookSpec
                {
                    Background = "#2A1820", Ground = "#B07A78", Rock = "#8A5A5E", Accent = "#FFF4E0", Rift = "#FF9060",
                    Light = "#FFD8B8", LightIntensity = 3.2f, SunPitch = 20f, SunYaw = 80f, Sky = "#D09088", Fog = "#2A1C2C", FogDensity = 0.006f,
                    Bloom = 1.3f, Vein = 0.25f, GroundLift = 3.6f, ShadowTint = "#C4B0F0", Saturation = -15f,
                    Props = new[] { "Boulder", "Scree", "Boulder", "Spire", "Scree", "Rock" },
                    Ambience = "Wind", AmbientRate = 4f, AmbientRise = 0.05f,
                    MossCoverage = 0.8f, Silhouettes = new[] { "Mesa" }, Mist = "none", GroundLayer = "Mesa", AltLayer = "Mesa",
                    // Specs v2: a neutral grey road and a ground a step darker and less rose (it was #D8A098), so warm
                    // creatures do not walk a warm road. TODO(unity): a creature still before the look is called done.
                    GroundTint = "#F2CFC4", RoadTint = "#D0CCC8", DecorGlow = "#FFF4E0", PlainProps = new[] { "Boulder" },
                    // S5 M4: at the mesa's south end, so the middle of the mesa stays the Railgun's.
                    Landmark = new LandmarkSpec { Name = "Needle rock on the west mesa", Mesh = "Landmark_NeedleRock", Cell = new Cell(13, 8), Scale = 1.1f, Glow = "#FFF4E0", ClearCells = 2.5f, GlowStrength = 0.3f, GlowRadius = 2.5f, EmissionGain = 1.5f },
                }),
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L13_Start" },
                    new StorySpec { Kind = "WaveStart", Wave = MesaPlugWave, Dialogue = "Dlg_L13_Plug" },
                    new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_L13_Won" },
                },
                Money = 200 + CrystalMoneyStep * 12,
                StartEnergy = FirstDroneByWaveFour,
            },

            // The story's turn: they live in the elements. Three short fronts, one per element, and the first Stingers.
            new CampaignLevelSpec
            {
                Key = "C1_14",
                Name = "Hollow Strata",
                Area = "Hollow strata",
                Briefing = "A cave-plain with a hole in every wall. Three roads: out of the rock, the sand and the pool. Our money opens two fronts; hold the third yourself. The ones with the sting shoot back.",
                Tint = "Hollow",
                Layout = new LayoutSpec
                {
                    // S5 draft, the map of three fronts (ForwardDefenceSpec.ThirdRoad). The rock's road winds through
                    // the middle band in four short columns, two gates round its second bend; the sand's road runs
                    // along the north wall, two gates on it; the pool's road along the south wall with one gate. The
                    // three meet only on the last stretch before the base (90 % and 95 % of the long road). The three
                    // gate groups lie more than a ground gun's double reach apart. A nest per element, each beside its
                    // own road: rift, quicksand, pool.
                    // Specs v2 (ruling 3): the sand road's pair stands seven cells further west and the quicksand nest
                    // lies east of it, so what comes out of the sand surfaces behind a gate pair, three cells past
                    // the second gate. The nest check measures a nest against the main road (60 % of its walk at
                    // most), which is why it lies at x 27 and no further east.
                    Key = "C1_14", Template = RoadTemplate.LateJoin, Seed = 114, Width = 44, Height = 24, Legs = 5, Gates = 5, MaxFronts = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 8), new Cell(5, 8), new Cell(5, 16), new Cell(11, 16), new Cell(11, 8), new Cell(17, 8),
                            new Cell(17, 16), new Cell(23, 16), new Cell(23, 8), new Cell(29, 8), new Cell(29, 12), new Cell(43, 12),
                        },
                        SecondRoad = new[] { new Cell(0, 21), new Cell(35, 21), new Cell(35, 12) },
                        ThirdRoad = new[] { new Cell(0, 3), new Cell(39, 3), new Cell(39, 12) },
                        MainGateShares = new[] { 0.3797, 0.4684 },
                        SecondGateShares = new[] { 0.41, 0.53 },
                        ThirdGateShares = new[] { 0.5769 },
                        // S5 M4b (2026-11-28): the second line is a block north of the last stretch, behind the sand
                        // road's join, and a pair south of it: eight cells and more reach the stretch (Round88lTests).
                        SecondLine = new[] { new Cell(37, 15), new Cell(39, 16), new Cell(31, 7), new Cell(32, 8) },
                        Nests = new[] { new Cell(8, 12), new Cell(27, 17), new Cell(12, 5) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Stone", 1), new NestCount("Sand", 1), new NestCount("Water", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_14",
                    Waves = StrataWaves,
                    SplitFronts = true,
                    // Three fronts: the third road is the level's path 4 (the generator writes it after the second
                    // road; a test holds the index to the level as built), and a wave on every road walks all three.
                    // The grounds are LayoutLab's zones before rock.
                    ExtraRoads = new[] { LayoutChecks.ThirdRoadPath },
                    FrontGround = new[] { 49f, 33f, 31f },
                    Budget = 13f, FinalBudget = 220f,
                    // Four kinds walk the roads: Skitter packs, Prowler packs (specs v2: restored, the preview holds
                    // eight), Bulwarks a blast apart from wave 9 and the Stinger, which strikes a gun from the road,
                    // from wave 13: the debuts are spread (they were waves 5 and 8, on top of the third front and the
                    // first heavy wave) and the Stinger's first wave is a plain one clear of every raid. The bats of
                    // the three elements come out of their nests as the level's own surprises, one or two kinds a
                    // wave; no plain wave carries Skyrays (AirSprinkleFrom is off), so the wave of every nest lists
                    // eight kinds and no wave more.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.6f, 0.38f, pack: 8), Join("Skitter", 2, 1.4f, StrataEasyRunners, loose: true, maxDifficulty: 0), Join("Skitter", 2, 1.4f, LooseRunners, loose: true, minDifficulty: Medium),
                        Join("Prowler", 3, 1.8f, 1f, pack: 5),
                        Join("Bulwark", StrataFirstBulwark, 1.4f, LooseBulwarks, loose: true), Join("Stinger", StrataFirstStinger, 1.1f, 2.6f),
                    },
                    // A kind debuts when its share of the budget buys a head, which on three thin fronts is wave 15
                    // to 18 whatever wave it joins on (composed with Tools/WaveHash). So the two debuts are pinned:
                    // one Bulwark walks the rock's road behind wave 9 and one Stinger behind wave 13, on every
                    // difficulty, outside the wave's budget. Both waves walk the first road in the rotation.
                    Teasers = new[] { Teaser("Bulwark", StrataFirstBulwark, 1), Teaser("Stinger", StrataFirstStinger, 1) },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    // The wear rule (S5 1.2): a raid never rides on a heavy wave (the Stinger column) or a boss wave.
                    // Hard's raid of wave 9 comes four waves before the first Stinger: one wear source a wave.
                    AirWaves = new[] { 16, 24, 31, 9, 28 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 4,
                    // Build-up on two fronts, the third joins at 5 in rotation, the first plate at 9, the first Stingers
                    // at 13, the Pack Alpha at 20 (Hard and Psycho), every nest at 25, all three fronts from 26 and a
                    // late climb to the Hive Queen on a plain wave.
                    Rhythm = StrataRhythm,
                    Bosses = new[] { Boss(StrataWaves, "HiveQueen"), Boss(StrataEarlyBossWave, "PackAlpha", Hard) },
                    WalkerShare = StrataWalkers,
                    LastBossShare = StrataLastBoss,
                    EarlyBossShare = DraftEarlyBoss,
                    // The wave of every nest is the nests' own: the roads send a thin wave.
                    Crowd = new[] { Crowd(StrataAllNestsWave, StrataAllNestsWave, 0, Psycho, StrataAllNestsCrowd) },
                    // Specs v2 (ruling 3): see StrataRotation. Never three fronts at once before wave 26 but on a heavy
                    // wave and on the wave of every nest.
                    RoadPlan = StrataRotation(StrataRhythm),
                    // The bats, a kind or two a wave, and the level's surprise (S5 1.5, the second and last "nest behind
                    // the gates" of the continent): in wave 25 every nest opens at once, and each sends its walkers
                    // with its bats. The sand's come up behind the sand road's gate pair.
                    Surprises = new[]
                    {
                        Surprise(6, FromNest(StrataRift, "Shalebat", 3, interval: 1.4f, delay: 4f)),
                        Surprise(10, FromNest(StrataSand, "Dustbat", 4, interval: 1.2f, delay: 4f)),
                        Surprise(15, FromNest(StrataPool, "Tidebat", 4, interval: 1.2f, delay: 4f)),
                        Surprise(21, FromNest(StrataRift, "Shalebat", 4, interval: 1.4f, delay: 3f), FromNest(StrataSand, "Dustbat", 4, interval: 1.2f, delay: 6f)),
                        Surprise(StrataAllNestsWave,
                            FromNest(StrataRift, "Cragback", 4, interval: 2.2f, delay: 2f), FromNest(StrataRift, "Shalebat", 4, interval: 1.2f, delay: 5f),
                            FromNest(StrataSand, "Skitter", 10, WavePattern.Swarm, interval: 0.4f, delay: 3f), FromNest(StrataSand, "Dustbat", 4, interval: 1.2f, delay: 6f),
                            FromNest(StrataPool, "Prowler", 6, interval: 1f, delay: 4f), FromNest(StrataPool, "Tidebat", 4, interval: 1.2f, delay: 7f)),
                        Surprise(30, FromNest(StrataPool, "Tidebat", 5, interval: 1.2f, delay: 4f), FromNest(StrataRift, "Shalebat", 4, interval: 1.4f, delay: 7f)),
                    },
                },
                Look = Dressed("C1_14", new LookSpec
                {
                    Background = "#040C0E", Ground = "#0E2A2E", Rock = "#1C4046", Accent = "#A66BFF", Liquid = "#1E5A66", LiquidElement = "Water", Rift = "#A66BFF",
                    Light = "#9AD8D0", LightIntensity = 2.3f, SunPitch = 72f, SunYaw = -35f, Sky = "#24484E", Fog = "#0A2024", FogDensity = 0.022f,
                    Bloom = 1.6f, Vein = 0.5f, GroundLift = 2.3f,
                    Props = new[] { "Mushroom", "Tendril", "Egg", "Mushroom", "Tendril", "Rock" },
                    Ambience = "Hive", AmbientRate = 22f, AmbientRise = 0.25f,
                    MossCoverage = 0.3f, Mist = "#1A6A70", MistStrength = 0.5f, GroundLayer = "Hollow",
                    GroundTint = "#9ADADA", DecorGlow = "#A66BFF",
                    Landmark = new LandmarkSpec { Name = "Sinkhole with burrows", Mesh = "Landmark_Sinkhole", Cell = new Cell(40, 19), Scale = 1f, Glow = "#A66BFF", GlowStrength = 2.4f, GlowRing = 2.2f, GlowRadius = 4.6f, EmissionGain = 3f },
                }),
                RewardHeroPerk = "Perk_FieldRepair",
                Credit = "Field kit from engineering",
                RewardStory = "Engineering packed Spencer a field kit: one press mends his gate and every turret within reach.",
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L14_Between" },
                    new StorySpec { Kind = "FirstSighting", Enemy = "Stinger", Dialogue = "Dlg_L14_Stinger" },
                    new StorySpec { Kind = "WaveStart", Wave = StrataAllNestsWave, Dialogue = "Dlg_L14_Nests" },
                    new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_L14_Won" },
                },
                Money = 200 + CrystalMoneyStep * 13,
                StartEnergy = FirstDroneByWaveThree,
            },
        };
    }
}

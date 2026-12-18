using Game.Balance;
using Game.Levels;
using UnityEngine;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Crystal Plains, levels 15 to 17 (S5; Tools/PlayTest/S5_spec.md): the block of regrowth. Level 15 brings Field
    /// Repair and shows the first Lichenhides on a long bare stretch between two gate pairs, 16 puts the base in the
    /// middle of a crater and hands over the Acid Sprayer, 17 opens a second road out of a lava crust mid-level.
    /// DRAFT (2026-11-27, written outside Unity): the maps pass LayoutChecks in the LayoutLab tool; every wave number is
    /// a first value, nothing here was played by a bot. Lines marked TODO(unity) wait for runtime code.
    /// SPECS V2 (2026-11-28, after the design critique; Tools/PlayTest/S5_specs_v2_report.md): the bare road of Lichen
    /// Terraces is bare, its pod comes early and by difficulty; Corroded Basin's surprise is a surge; Ember Shelf thins
    /// its crowd, counts down and speaks when the crust breaks; the bosses are spread and Hard's walkers start at 1.
    /// </summary>
    public static partial class LevelSpecs
    {
        // Lichen Terraces: the pod, the wear wave and the two glimpses of the Lichenhide. Specs v2 (ruling 6): the
        // pod lands after wave 13 of 32 (it was 19, when the money no longer mattered), it is larger and it is
        // sized by difficulty; its energy is gone (nothing is left to buy with it by then: a question for Remco).
        public const int LichenWaves = 32;
        public const int LichenEarlyBossWave = 18;
        public const int LichenSupplyWave = 13;
        public const int LichenWearWave = 20;
        public const int LichenFirstTeaser = 23;
        public const int LichenSecondTeaser = 28;
        public static readonly int[] LichenSupplyCoins = { 300, 250, 200, 150 };
        public const int LichenSupplyEnergy = 0;
        private const int LichenGrove = 1;

        // Corroded Basin: the herds of four, and the surge (specs v2, ruling 6: three waves without a pause, where
        // what is not finished heals while the next wave is already in; the feint of wave 25 was level 12's trick).
        public const int BasinWaves = 38;
        public const int BasinEarlyBossWave = 22;
        public const int BasinHerdsFrom = 23;
        public const int BasinSurgeFrom = 30;
        public const int BasinSurgeTo = 32;

        // Ember Shelf: the wave the crust breaks on (per difficulty), the files of Fire Larvae and the quake.
        public const int EmberWaves = 34;
        public const int EmberEarlyBossWave = 20;
        public const int EmberCrustBreaks = 17;
        public const int EmberCrustBreaksHard = 13;

        // Specs v2 (ruling 7): the crowd of the three waves from the break on, while the new front is manned, and
        // the waves ahead of the break the HUD counts down.
        public const int EmberReliefWaves = 3;
        public const float EmberReliefCrowd = 0.75f;
        public const float EmberReliefCrowdHard = 0.7f;
        public const int EmberCountdownWaves = 2;
        public const int EmberFirstFile = 26;
        public const int EmberSecondFile = 32;
        public const int EmberQuakeWave = 30;
        private const int EmberVent = 1;

        // S5 M5: the seam in the lava channel beside the crust road (the level's second nest): the files come out of it.
        private const int EmberSeam = 2;

        /// <summary>DRAFT first values, as BasaltWalkers: the walkers of levels 15 to 17 per difficulty.</summary>
        // S5 M5: Lichen Terraces at 1 / 1 / 1 / 1.4 was lost on Hard on waves 20 to 23 (seeds 1 to 3, sensible bot) and
        // won on Psycho with the base whole; the rungs are in Tools/PlayTest/rM5_status_section.md.
        // S5 M5b (sensible bot, x1, Tools/PlayTest/rM5b_status_section.md): Hard is a cliff, won whole on seeds 1 to 3
        // at 0.75 and lost on seed 1 (wave 23) at 0.82 and 0.88. Psycho is still swept at 1.45 with a start of 550,
        // 800 or 1000; more walkers lift the Empress's floor over Corroded Basin's (the boss ladder), so 1.45 is the cap.
        // S5 M5c (curator: raise the Psycho last bosses of 16 and 17 so the ladder opens, then the walkers): Psycho seed 1
        // is swept at 1.7 and 1.8 too, lost on wave 30 of 32 at 1.85 and on wave 27 at 1.9. Another cliff; 1.85 is the
        // rung that dies latest (Tools/PlayTest/rM5c_status_section.md).
        public static readonly float[] LichenWalkers = { 1f, 1f, 2.1f, 2.35f }; // Round rC1B, the pressure judge on the expected player (HumanPlans Average on Easy/Medium, Skilled on Hard/Psycho; were 1 / 1 / 0.75 / 1.85): see Docs/BALANCE_PLAYBOOK.md, rC1B.
        // S5 M5: Corroded Basin's Hard was won with the base whole on seeds 1 to 3 at 1.
        // S5 M5b: and lost on seeds 1 and 2 (waves 28, 29) at 1.15, on seed 1 at 1.07: back to 1.
        public static readonly float[] BasinWalkers = { 0.9f, 0.95f, 1f, 1.12f }; // Round rC1B, the pressure judge on the expected player (HumanPlans Average on Easy/Medium, Skilled on Hard/Psycho; were 1 / 1 / 1 / 1.25): see Docs/BALANCE_PLAYBOOK.md, rC1B.
        // S5 M5b: Ember Shelf's Hard is decided at the Sky Sovereign (one seed of three lost there at 1, 0.93 and
        // 0.85); at 0.93 with a Hard start of 600 (Level_C1_17.asset, r88e_start_money_arg.txt) all three are won.
        public static readonly float[] EmberWalkers = { 0.8f, 0.8f, 0.93f, 2.2f }; // Round rC1B, the pressure judge on the expected player (HumanPlans Average on Easy/Medium, Skilled on Hard/Psycho; were 1 / 1 / 0.93 / 1.3): see Docs/BALANCE_PLAYBOOK.md, rC1B.

        /// <summary>
        /// S5 M5, as Ironback Pass's (IronbackLeanGroundFloor): the least share of the difficulty's lean a front takes.
        /// Ember Shelf's crust road has 36 cells of ground against 78, and on Medium four leaning waves showed the
        /// shorter row on the road the preview named; Corroded Basin's one such wave was on Psycho (wave 16).
        /// </summary>
        public static readonly float[] BasinLeanGroundFloor = { 0f, 0f, 0f, 1f };
        public static readonly float[] EmberLeanGroundFloor = { 0f, 1f, 0f, 0f };

        /// <summary>
        /// S5 M5: the last boss's share of its formula bar (WaveScriptSpec.LastBossShare), the boss ladder's lever as on
        /// levels 11 to 14 (WaveFormulaTests: a last boss is never under the level before it, nor Hard's under Medium's).
        /// Lichen Terraces' plated walkers put its Medium floor (7637) above every formula bar round it, so its Hard and
        /// the two levels after it are raised to it; Psycho follows Hollow Strata's 14955.
        /// S5 M5c: the Psycho shares of Corroded Basin and Ember Shelf follow Lichen Terraces' Psycho floor (19046 at
        /// walkers 1.85), which they were 1.59 and 1.53 under.
        /// </summary>
        public static readonly float[] LichenLastBoss = { 1f, 1.86f, 1.25f, 1.66f }; // Round rC1B (were 1 / 1 / 1.25 / 1.66): the floors the last-boss ladder needs after the rC1B walkers (each level's last boss at least the one before on its difficulty, and above the difficulty below).
        public static readonly float[] BasinLastBoss = { 1.07f, 1.77f, 1.6f, 2.02f }; // Round rC1B (were 1.07 / 1.46 / 1.2 / 2.02): the floors the last-boss ladder needs after the rC1B walkers (each level's last boss at least the one before on its difficulty, and above the difficulty below).
        public static readonly float[] EmberLastBoss = { 1.03f, 1.72f, 1.56f, 1.94f }; // Round rC1B (were 1.03 / 1.4 / 1.15 / 1.94): the floors the last-boss ladder needs after the rC1B walkers (each level's last boss at least the one before on its difficulty, and above the difficulty below).

        /// <summary>Ember Shelf: air heavy (S5 2), a step per difficulty; raids never ride on a heavy wave.</summary>
        public static readonly float[] EmberRaids = { 1f, 1.2f, 1.3f, 1.3f };

        // The same roads on every wave of a stretch, for a range of difficulties: how a level keeps its waves off a road
        // that is not open (yet, or any more) until RouteSchedule exists at runtime.
        private static RoadSpec[] RoadsOver(int fromWave, int toWave, int minDifficulty, int maxDifficulty, MainRoads roads)
        {
            var plan = new RoadSpec[System.Math.Max(0, toWave - fromWave + 1)];
            for (int i = 0; i < plan.Length; i++)
            {
                plan[i] = OnRoads(fromWave + i, minDifficulty, maxDifficulty, roads);
            }

            return plan;
        }

        private static RoadSpec[] RoadPlans(RoadSpec[] first, RoadSpec[] second)
        {
            var all = new RoadSpec[first.Length + second.Length];
            first.CopyTo(all, 0);
            second.CopyTo(all, first.Length);
            return all;
        }

        private static CampaignLevelSpec[] Crystal15To17 => new[]
        {
            // Terraces under lichen and warm fog: two gate pairs far apart, and between them a bare road where wounds knit.
            new CampaignLevelSpec
            {
                Key = "C1_15",
                Name = "Lichen Terraces",
                LastBossRaisedOnPurpose = true,
                LastBossRaisedReason = "Round rC1B: the walkers are raised for the expected player (the defence of this map stands before the first gate and the judge left the gates whole), and the boss stays the toughest thing its level sends, so its floor follows them.",
                Area = "Lichen terraces",
                Briefing = "Old steps under gold lichen, bog in every hollow. Two pairs of gates with a long bare road between. The stingers will hurt our guns here: Field Repair is yours, use it where you stand.",
                Tint = "Lichen",
                Layout = new LayoutSpec
                {
                    // S5 draft: one road climbing from the south-west to the base in the north-east over three legs.
                    // A pair of gates round the first stair (on the east stair and just past it), a pair round the
                    // second (on the west stair and just past it), thirty walk cells of bare road between them: bog
                    // lies on both sides of the middle leg there, so nothing is built along it and what leaves the
                    // first kill zone wounded is seen arriving whole at the second. A terrace overlooks each pair
                    // (the upper one is Spencer's post, ten cells and more within 3.5 of the pair).
                    // Specs v2 (ruling 2): bog keeps the road's shoulder dry, so a build row survived on each side of
                    // the whole stretch. The shoulders are bare ground now, as are the flanks of the first leg west
                    // of the east stair's zone: the fight is at the two pairs, the wear happens where Spencer and
                    // Field Repair are, and what leaves the first zone wounded walks thirty cells no gun reaches.
                    // The second bog (it never poured: the closed approach covers its ground) is gone.
                    Key = "C1_15", Template = RoadTemplate.Hook, Seed = 115, Width = 42, Height = 24, Legs = 3, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[] { new Cell(0, 3), new Cell(36, 3), new Cell(36, 12), new Cell(6, 12), new Cell(6, 20), new Cell(41, 20) },
                        MainGateShares = new[] { 0.3559, 0.4153, 0.6695, 0.7373 },
                        Terraces = new[]
                        {
                            new Cell(28, 8), new Cell(33, 9),
                            new Cell(9, 16), new Cell(15, 17),
                        },
                        Liquids = new[] { new LiquidRect("Bog", new Cell(8, 6), new Cell(26, 10)) },
                        BareGround = new[]
                        {
                            // The first leg's flanks, west of the east stair's zone.
                            new Cell(0, 0), new Cell(26, 1),
                            new Cell(0, 4), new Cell(26, 5),
                            new Cell(0, 6), new Cell(7, 7),
                            // The shoulders of the bare stretch of the middle leg.
                            new Cell(8, 10), new Cell(27, 11),
                            new Cell(11, 14), new Cell(27, 15),
                        },
                        SecondLine = new[] { new Cell(30, 22), new Cell(34, 23), new Cell(34, 16), new Cell(36, 17) },
                        Nests = new[] { new Cell(30, 6) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 2,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Wood", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_15",
                    Waves = LichenWaves,
                    Budget = 12f, FinalBudget = 215f,
                    // Keep the guns alive: Stingers on the road and Skyrays that strike guns, Bulwarks a blast apart,
                    // Skitter packs for the stream guns and Mossbats out of the grove. Five kinds with the Skyray, so a
                    // Lichenhide's wave lists six.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 8), Join("Skitter", 2, 1.4f, LooseRunners, loose: true), Join("Bulwark", 3, 1.4f, LooseBulwarks, loose: true),
                        Join("Stinger", 5, 1.2f, 2.6f), Join("Mossbat", 7, 1.2f, 1.4f, Nest, 8f, nest: LichenGrove),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    // The wear rule (S5 1.2): no raid on a heavy wave (the Stinger column) or a boss wave, and none on
                    // the wear wave itself.
                    AirWaves = new[] { 11, 22, 29, 8, 26 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = Hard,
                    // Build-up, a first peak at 12 and 13 and the pod behind it, the Brood Mother at 18 (Hard and
                    // Psycho: a ground boss on the wear level, past the half), a plain wave, the wear wave at 20 (a
                    // heavy wave of Stingers, two waves clear of the boss), the Lichenhides at 23 and 28, the Acid
                    // Empress on a plain wave.
                    Rhythm = "PPRPHP" + "PRPPPH" + "RPPPRP" + "PHPRPP" + "RPHPPR" + "PP",
                    Bosses = new[] { Boss(LichenWaves, "AcidEmpress"), Boss(LichenEarlyBossWave, "BroodMother", Hard) },
                    WalkerShare = LichenWalkers,
                    LastBossShare = LichenLastBoss,
                    EarlyBossShare = DraftEarlyBoss,
                    // TODO(unity): Lichenhide (S5 3.3) does not exist yet; these teasers fail the generator until round F builds it.
                    Teasers = new[] { Teaser("Lichenhide", LichenFirstTeaser, 2), Teaser("Lichenhide", LichenSecondTeaser, 3) },
                },
                // The level's surprise (S5 1.5, supply): when wave 13 is cleared a colony pod lands at Spencer's post
                // beside the upper pair, with coins by difficulty (specs v2). The one good surprise of the continent.
                // TODO(unity): the pod's coins per difficulty are a new field of LevelEvent (CoinsFor); the payout
                // and the generator's writer read it in the import round.
                Events = new[] { LevelEvent.SupplyDrop(LichenSupplyWave, new Vector2Int(10, 18), LichenSupplyCoins, LichenSupplyEnergy) },
                Look = Dressed("C1_15", new LookSpec
                {
                    Background = "#14140C", Ground = "#5F6B4E", Rock = "#6E7460", Accent = "#FFC84A", Plant = "#8A9A40", Liquid = "#4A5A2A", LiquidElement = "Bog",
                    Light = "#F2F0B4", LightIntensity = 1.5f, SunPitch = 34f, SunYaw = -120f, Sky = "#6A6040", Fog = "#3A3020", FogDensity = 0.018f,
                    // S5 M5c: the first still read amber brown, 10.8 from Basalt Gate; lichen is yellow green, so the light and the
                    // mist lose their orange and the ground is lifted a step.
                    Bloom = 1.5f, Vein = 0.3f, GroundLift = 1.9f,
                    Props = new[] { "GlowTree", "Frond", "Reed", "GlowTree", "Frond", "Rock" },
                    Ambience = "Marsh", AmbientRate = 16f, AmbientRise = 0.05f, AmbientDriftX = 0.3f,
                    MossCoverage = 0.35f, Mist = "#C4D04A", GroundLayer = "Lichen", AltLayer = "Lichen",
                    GroundTint = "#A8B070", DecorGlow = "#FFC84A",
                    // S5 M5: the elder tree built for this level (ArtSource/S5_model_inventory.md 13) replaces the enlarged decor trees.
                    Landmark = new LandmarkSpec { Name = "Elder tree on the top step", Mesh = "Landmark_ElderTree", Cell = new Cell(3, 22), Scale = 1.2f, Glow = "#FFC84A", GlowStrength = 0.7f, GlowRadius = 3.5f, EmissionGain = 2f },
                }),
                RewardTower = "AcidSprayer",
                Source = "HomePlanetIntel",
                Credit = "Mixed in Dr. Voss's crystal lab",
                RewardStory = "If they keep healing, the damage has to stay. Dr. Voss mixed an acid that keeps eating, all the way down the road.",
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L15_Start" },
                    new StorySpec { Kind = "FirstSighting", Enemy = "Lichenhide", Dialogue = "Dlg_L15_Regrow" },
                    // The pod lands when the wave before this one is cleared.
                    new StorySpec { Kind = "WaveStart", Wave = LichenSupplyWave + 1, Dialogue = "Dlg_L15_Supply" },
                    new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_L15_Won" },
                },
                Money = 200 + CrystalMoneyStep * 14,
                StartEnergy = FirstDroneByWaveThree,
            },

            // The base in the middle of a crater: two roads spiral in from opposite rims, the second line is a ring.
            new CampaignLevelSpec
            {
                Key = "C1_16",
                Name = "Corroded Basin",
                Area = "Corroded basin",
                Briefing = "A crater of pale crust and steaming pools, our base in the middle. One road winds in from each rim. The walk is long and they heal on it: the Acid Sprayer makes the damage stay.",
                Tint = "Verdigris",
                Layout = new LayoutSpec
                {
                    // S5 draft, the centre map (ForwardDefenceSpec.CentreBase, BaseEdge.Centre). The west road enters in
                    // the south-west, climbs the west rim, runs along the north rim (three gates on it), comes back
                    // west through the basin and turns in to the base; the east road enters in the north-east, drops
                    // down the east rim, runs along the south rim (two gates), climbs the basin's west side, comes
                    // back east under the base and turns north onto the west road five cells before the base: the
                    // spirals wind the same way and share one doorstep, so the base has one front like every other
                    // (review ruling 1; LayoutChecks.CheckCentre holds the shared cells). The gates stand on the rim
                    // walls; the floor of the basin is the closed approach with the second line's two pockets on
                    // opposite sides. Pools of cyan bog lie in the free corners of the rim.
                    Key = "C1_16", Template = RoadTemplate.LateJoin, Seed = 116, Width = 44, Height = 24, Legs = 5, Gates = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 3), new Cell(6, 3), new Cell(6, 21), new Cell(30, 21), new Cell(30, 16), new Cell(12, 16),
                            new Cell(12, 11), new Cell(22, 11),
                        },
                        SecondRoad = new[]
                        {
                            new Cell(43, 20), new Cell(37, 20), new Cell(37, 2), new Cell(10, 2), new Cell(10, 7), new Cell(17, 7),
                            new Cell(17, 11),
                        },
                        MainGateShares = new[] { 0.3837, 0.4535, 0.5233 },
                        SecondGateShares = new[] { 0.381, 0.4524 },
                        CentreBase = true,
                        Liquids = new[]
                        {
                            new LiquidRect("Bog", new Cell(33, 14), new Cell(34, 18)),
                            // S5 M5: a cell further from the base (it was x 27): the pool's shore reached into the base's footprint.
                            new LiquidRect("Bog", new Cell(28, 9), new Cell(31, 13)),
                            new LiquidRect("Bog", new Cell(40, 4), new Cell(42, 12)),
                            new LiquidRect("Bog", new Cell(1, 8), new Cell(3, 18)),
                        },
                        SecondLine = new[] { new Cell(15, 13), new Cell(17, 14), new Cell(13, 8), new Cell(15, 9) },
                        ApproachFlats = string.Empty,
                        // S5 M5 (Round88nTests: a map of two fronts writes its flight routes): north over the west road's
                        // gates on the north rim, south over the east road's on the south rim; they reach the base from opposite sides.
                        NorthAirVia = new[] { new Cell(22, 19) },
                        SouthAirVia = new[] { new Cell(29, 4), new Cell(22, 4) },
                    },
                    Terrain = new TerrainShare[0],
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_16",
                    Waves = BasinWaves,
                    SplitFronts = true,
                    // TODO(unity): the kill zones as built; LayoutLab's count before rock is scattered.
                    FrontGround = new[] { 61f, 49f },
                    AirRouteFronts = new[] { 0, 1 },
                    LeanGroundFloor = BasinLeanGroundFloor,
                    Budget = 13f, FinalBudget = 225f,
                    // S5 M5: the herd troop (packs of four from wave 23) is out. The budget bought one herd in the whole
                    // level (wave 37), and on that wave the ledger's ground pressure fell as the creatures grew tougher
                    // (Round83Tests). The herds come back when the ledger prices a pack of regrowers.
                    // Regrowth: Lichenhides loose from wave 6 and in herds of four from wave 23 (specs v2: a wave behind
                    // the second boss, not on top of it), Bulwarks a blast apart, Stingers, and Skitter packs so a
                    // sprayer alone holds nothing. Five kinds with the Skyray.
                    // TODO(unity): Lichenhide; its grace window is a row in CombatRules' GraceWindows (S5 3.3).
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 8), Join("Skitter", 2, 1.4f, LooseRunners, loose: true), Join("Bulwark", 4, 1.3f, LooseBulwarks, loose: true),
                        Join("Lichenhide", 6, 1.6f, 2.8f, loose: true), Join("Stinger", 9, 1f, 2.6f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    // No raid in the surge, on a heavy wave or in the two waves before the Crystal Warlord.
                    AirWaves = new[] { 13, 26, 35, 10, 18, 33 },
                    AirWavesPerDifficulty = new[] { 3, 4, 5, 6 },
                    AirSprinkleFrom = Hard,
                    // Three climbs: to a heavy wave at 12, to the Crystal Warlord at 22 (Hard and Psycho) with plain
                    // waves on either side of it, the herds from 23, through the surge of 30 to 32 to a last heavy
                    // wave and the Acid Empress on a plain one. Specs v2 (ruling 4): Hard's heavy, rush, boss, heavy
                    // with the herds' debut over waves 17 to 20 is gone.
                    Rhythm = "PPRPPH" + "PRPPPH" + "PRPPHP" + "RPPPPR" + "PPHPRP" + "PPPRPH" + "PP",
                    // The two bosses a sprayer's film stops from healing, one down each rim: the Warlord walks the
                    // west road, the Empress the east, so with the base in the middle each rim meets one.
                    Bosses = new[]
                    {
                        // S5 M5: the Empress walks the main road too (WorldContentTests: a first-world boss takes the main road).
                        Boss(BasinWaves, "AcidEmpress"),
                        Boss(BasinEarlyBossWave, "CrystalWarlord", Hard),
                    },
                    WalkerShare = BasinWalkers,
                    LastBossShare = BasinLastBoss,
                    EarlyBossShare = DraftEarlyBoss,
                },
                // The level's surprise (S5 1.5; specs v2): the surge. Waves 30 to 32 run as one, each starting the
                // moment the one before has sent its last creature out.
                Events = new[] { new LevelEvent(LevelEventKind.Surge, BasinSurgeFrom, BasinSurgeTo) },
                Look = Dressed("C1_16", new LookSpec
                {
                    Background = "#0E1614", Ground = "#7FB5A6", Rock = "#5E8A80", Accent = "#35E0D0", Liquid = "#35E0D0", LiquidElement = "Bog",
                    Light = "#E4F0EA", LightIntensity = 1.3f, SunPitch = 64f, SunYaw = 40f, Sky = "#5A7A72", Fog = "#2A3A36", FogDensity = 0.016f,
                    Bloom = 1.5f, Vein = 0.2f, GroundLift = 2f,
                    Props = new[] { "DeadTree", "Reed", "DeadTree", "Rock", "Reed", "DeadTree" },
                    Ambience = "Marsh", AmbientRate = 12f, AmbientRise = 0.6f,
                    MossCoverage = 0.5f, Mist = "#F0FFFA", GroundLayer = "Verdigris", AltLayer = "Verdigris",
                    // Specs v2: a neutral road and a ground a step darker (it was #9AD0C4): cyan units on cyan ground.
                    // TODO(unity): a still at a gate before the look is called done.
                    GroundTint = "#7FB0A6", RoadTint = "#8A8E8C", DecorGlow = "#35E0D0",
                    // S5 M5: the salt trees built for this level replace the enlarged dead trees.
                    Landmark = new LandmarkSpec { Name = "Salt trees on the crater rim", Mesh = "Landmark_SaltTree", Cell = new Cell(41, 22), Scale = 1.2f, Glow = "#35E0D0", GlowStrength = 0.5f, GlowRadius = 3.5f, EmissionGain = 2f },
                }),
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L16_Start" },
                    new StorySpec { Kind = "WaveStart", Wave = BasinSurgeFrom, Dialogue = "Dlg_L16_Surge" },
                    new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_L16_Won" },
                },
                Money = 200 + CrystalMoneyStep * 15,
                StartEnergy = FirstDroneByWaveThree,
            },

            // A black shelf over lava: one road in the open, and one sealed under a crust that breaks mid-level.
            new CampaignLevelSpec
            {
                Key = "C1_17",
                Name = "Ember Shelf",
                Area = "Ember shelf",
                Briefing = "Black rock with fire under it. One road is open. The other lies under a crust of cooled lava, and its cracks glow brighter every wave: it will break. And watch the sky.",
                Tint = "Ember",
                Layout = new LayoutSpec
                {
                    // S5 draft: the open road winds through the north-west in two tall columns (a pair of gates on
                    // the second), runs east along the north edge and drops down a third column (one gate: 2 + 1)
                    // to the last leg. The sealed road runs along the south edge under the crust, two gates on it,
                    // and joins six cells before the base. Three gate groups. Lava lies inside the first column's
                    // bend (the vent the Emberbats rise from) and in a channel between the crust road and the shelf.
                    // The layout is a plain map of two roads: what seals the second one is the level's RouteSchedule.
                    Key = "C1_17", Template = RoadTemplate.LateJoin, Seed = 117, Width = 42, Height = 22, Legs = 3, Gates = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 20), new Cell(6, 20), new Cell(6, 7), new Cell(17, 7), new Cell(17, 20), new Cell(28, 20),
                            new Cell(28, 10), new Cell(41, 10),
                        },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(35, 2), new Cell(35, 10) },
                        MainGateShares = new[] { 0.4416, 0.5195, 0.7403 },
                        SecondGateShares = new[] { 0.4898, 0.6122 },
                        Liquids = new[]
                        {
                            new LiquidRect("Fire", new Cell(9, 10), new Cell(13, 18)),
                            new LiquidRect("Fire", new Cell(2, 4), new Cell(14, 4)),
                            new LiquidRect("Fire", new Cell(20, 10), new Cell(24, 14)),
                        },
                        SecondLine = new[] { new Cell(31, 13), new Cell(34, 14), new Cell(38, 5), new Cell(40, 6) },
                        // S5 M5 (Round88nTests): north over the shelf road's first gates, south over the crust road's.
                        NorthAirVia = new[] { new Cell(19, 14), new Cell(41, 19) },
                        SouthAirVia = new[] { new Cell(27, 4), new Cell(41, 2) },
                        // S5 M5b: (9, 4), the lava cell the builder snapped the nest of (10, 4) to (Round88lTests reads the level).
                        Nests = new[] { new Cell(11, 14), new Cell(9, 4) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Nests = new[] { new NestCount("Fire", 2) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_17",
                    Waves = EmberWaves,
                    SplitFronts = true,
                    // TODO(unity): the kill zones as built; LayoutLab's count before rock is scattered.
                    FrontGround = new[] { 78f, 36f },
                    AirRouteFronts = new[] { 0, 1 },
                    LeanGroundFloor = EmberLeanGroundFloor,
                    Budget = 13f, FinalBudget = 220f,
                    // Lichenhides and Bulwarks on the ground, Skitter packs, Emberbats out of the vent; the sky is heavy
                    // (EmberRaids). Six kinds with the Skyray, so a wave with a file of Fire Larvae lists seven; specs
                    // v2: the Prowler of the spec's roster is back (the preview holds eight). No Stinger: a raid here
                    // is the only wear source.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 8), Join("Skitter", 2, 1.4f, LooseRunners, loose: true), Join("Prowler", 3, 1.8f, 1f, pack: 5),
                        Join("Bulwark", 4, 1.3f, LooseBulwarks, loose: true),
                        Join("Lichenhide", 6, 1.5f, 2.6f, loose: true), Join("Emberbat", 8, 1.3f, 1.3f, Nest, 8f, nest: EmberVent),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    // Specs v2: the first raid is wave 10 (it was 9, the first wave the Emberbats of wave 8 fly on: two
                    // new things in the sky at once).
                    AirWaves = new[] { 10, 21, 28, 6, 24, 31 },
                    AirWavesPerDifficulty = new[] { 3, 4, 5, 6 },
                    AirRaidScale = EmberRaids,
                    AirSprinkleFrom = 1,
                    // Build-up on the shelf, a peak at 11 and 12, the crust breaks at 17 (13 on Hard and Psycho) and
                    // the three waves from the break on are thinned while the new front is manned, the Roller King at
                    // 20 (Hard and Psycho: a fast boss down the road that just opened or the one that was held), the
                    // files at 26 and 32, the quake at 30, a last heavy wave and the Sky Sovereign on a plain one: the
                    // air level's own air boss (the Storm Matriarch was level 4's).
                    Rhythm = "PPRPHP" + "PRPPHR" + "PPPHPP" + "RPPHPR" + "PPHPRP" + "PPHP",
                    Bosses = new[] { Boss(EmberWaves, "SkySovereign"), Boss(EmberEarlyBossWave, "RollerKing", Hard) },
                    WalkerShare = EmberWalkers,
                    LastBossShare = EmberLastBoss,
                    EarlyBossShare = DraftEarlyBoss,
                    // Relief when the crust breaks (specs v2, ruling 7; Kestrel Drop has it for its span).
                    Crowd = new[]
                    {
                        Crowd(EmberCrustBreaks, EmberCrustBreaks + EmberReliefWaves - 1, 0, Medium, EmberReliefCrowd),
                        Crowd(EmberCrustBreaksHard, EmberCrustBreaksHard + EmberReliefWaves - 1, Hard, Psycho, EmberReliefCrowdHard),
                    },
                    // Until the crust breaks every wave comes down the shelf road alone; from then on both (SplitFronts).
                    RoadPlan = RoadPlans(
                        RoadsOver(1, EmberCrustBreaks - 1, 0, Medium, MainRoads.First),
                        RoadsOver(1, EmberCrustBreaksHard - 1, Hard, Psycho, MainRoads.First)),
                    // The level's surprise is the crust (S5 1.5, a route opens). The files of Fire Larvae, thirty nose to
                    // tail down the new road, are the teaser of the Lava Ball. Twenty as written on Hard and Psycho (the
                    // count multiplier makes thirty of them).
                    Surprises = new[]
                    {
                        // S5 M5 (the rules stand, the data bends): the crust road is a main road and a surprise comes out
                        // of a surprise point, so the files crawl out of the seam beside the crust road and walk it.
                        Surprise(EmberFirstFile, 0, Medium, FromNest(EmberSeam, "FireLarva", 30, interval: 0.3f, delay: 3f)),
                        Surprise(EmberFirstFile, Hard, Psycho, FromNest(EmberSeam, "FireLarva", 20, interval: 0.3f, delay: 3f)),
                        Surprise(EmberSecondFile, 0, Medium, FromNest(EmberSeam, "FireLarva", 30, interval: 0.3f, delay: 3f)),
                        Surprise(EmberSecondFile, Hard, Psycho, FromNest(EmberSeam, "FireLarva", 20, interval: 0.3f, delay: 3f)),
                        // The relief waves carry no surprise: thinned, the vent's share bought two bats, a stray (WaveGrammarTests).
                        Surprise(EmberCrustBreaks, 0, Medium), Surprise(EmberCrustBreaks + 1, 0, Medium), Surprise(EmberCrustBreaks + 2, 0, Medium),
                        Surprise(EmberCrustBreaksHard, Hard, Psycho), Surprise(EmberCrustBreaksHard + 1, Hard, Psycho), Surprise(EmberCrustBreaksHard + 2, Hard, Psycho),
                    },
                },
                // S5 M5: the crust is laid along the sealed road by RouteCrustView (the route's two pieces below).
                // The crust's cracks glow brighter every wave from the first (the warning spans the whole wait), which
                // tells nobody when: the last two waves before the break the HUD says it in words (specs v2).
                Routes = new[]
                {
                    new RouteScheduleSpec
                    {
                        Road = 1, OpensAtWave = new[] { EmberCrustBreaks, EmberCrustBreaks, EmberCrustBreaksHard, EmberCrustBreaksHard },
                        WarnWaves = EmberCrustBreaks, CountdownWaves = EmberCountdownWaves, Colour = "#FF7A1E",
                        SealedPiece = "LavaCrust_Sealed", OpenedPiece = "LavaCrust_Broken",
                    },
                },
                // A quake (camera shake, a rumble; no damage): the finale's foreshadowing.
                Events = new[] { LevelEvent.Quake(EmberQuakeWave) },
                Look = Dressed("C1_17", new LookSpec
                {
                    Background = "#060405", Ground = "#40282A", Rock = "#2A2426", Accent = "#FF7A1E", Liquid = "#FF7A1E", LiquidElement = "Fire", Rift = "#FF7A1E",
                    Light = "#E8C0A0", LightIntensity = 1.5f, SunPitch = 50f, SunYaw = -35f, Sky = "#80581E", Rim = "#FF8A3A", Fog = "#2A140A", FogDensity = 0.008f,
                    // S5 M5c: the first still was black on black: the open road could not be told from the shelf. The ground is lifted
                    // to dark red slag and the road is pale ash, so the only bright things are still the lava and the crust.
                    Bloom = 1.8f, Vein = 0.85f, GroundLift = 3f, Saturation = 15f, ShadowTint = "#FFC060",
                    Props = new[] { "Spike", "Scree", "Spike", "Boulder", "Spike", "Scree" },
                    Ambience = "Lava", AmbientRate = 20f, AmbientRise = -0.15f,
                    MossCoverage = 0.95f, Mist = "#E0901C", MistStrength = 0.8f, GroundLayer = "Ember", AltLayer = "Ember",
                    GroundTint = "#E0C040", RoadTint = "#C4B4A8", RoadLift = 2.2f, DecorGlow = "#FF7A1E",
                    // S5 M5: the level's landmark is the crust over its second road (Routes below), not a piece beside it.
                }),
                RewardGadgets = new[] { "LavaBall" },
                Source = "StolenAlienTech",
                Credit = "Drawn from the shelf's own vents",
                RewardStory = "If they use lava, so do we. Dr. Voss bottled the shelf's fire in a ball that rolls down the road with them.",
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L17_Between" },
                    // Specs v2 (ruling 7): on the route's change, so the line is spoken on wave 13 on Hard and Psycho.
                    new StorySpec { Kind = "RouteChanged", Road = 1, Dialogue = "Dlg_L17_Crust" },
                    new StorySpec { Kind = "FirstSighting", Enemy = "FireLarva", Dialogue = "Dlg_L17_Larva" },
                    new StorySpec { Kind = "WaveStart", Wave = EmberQuakeWave, Dialogue = "Dlg_L17_Quake" },
                },
                Money = 200 + CrystalMoneyStep * 16,
                StartEnergy = FirstDroneByWaveThree,
            },
        };
    }
}

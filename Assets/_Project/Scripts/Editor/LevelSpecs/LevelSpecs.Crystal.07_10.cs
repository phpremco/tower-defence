using Game.Balance;
using Game.Levels;
using UnityEngine;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Crystal Plains, levels 7 to 10 (S5; Tools/PlayTest/S5_spec.md): the block of speed and numbers. Level 7 tests the
    /// Chrono Field with fast creatures in a canyon, level 8 asks for two fronts on little ground, 9 brings the Tesla and
    /// 10 the continent's largest crowds. Round A wrote 7 and 8, round C 9 and 10. Every number here is a first value
    /// for the ledger and the bots, not a verdict; what the bots measured is in the comments beside it.
    /// </summary>
    public static partial class LevelSpecs
    {
        // Whistling Narrows: the rift south of the first leg and the one behind the first pair of gates (the stampede's way in).
        private const int NarrowsRearRift = 2;

        // Prism Causeway: the lake's nest in the north-west, where the Tidebats of the ordinary waves rise, and the one
        // between the causeways beside the south bridgehead, which stays quiet until the surprise.
        private const int CausewayNorthLake = 1;
        private const int CausewaySouthLake = 2;

        /// <summary>Round B: the share of its formula bar the early boss of levels 7 and 8 walks in with on Hard (WaveScriptSpec.EarlyBossShare).</summary>
        public const float NarrowsHardEarlyBoss = 0.8f;
        public const float CausewayHardEarlyBoss = 0.8f;

        /// <summary>
        /// S5 round C4 (2026-11-27, Remco: longer levels): Whistling Narrows has 24 waves (was 15) and Prism Causeway 28
        /// (was 17). The second boss of Hard and Psycho stands at the half, the level's surprise opens the second half.
        /// RoundATests and RoundBTests read these.
        /// </summary>
        public const int NarrowsWaves = 24;
        public const int NarrowsEarlyBossWave = 12;
        public const int NarrowsStampedeWave = 15;
        public const int CausewayWaves = 28;
        public const int CausewayEarlyBossWave = 14;
        public const int CausewayRiseWave = 18;

        /// <summary>
        /// S5 round C4 (2026-11-27, Remco played Sparkfield Hard and fell in wave 21 "almost every time": more bodies
        /// than the guns he could afford): the share of the budget a thinned stretch of Hard keeps (WaveScriptSpec.Crowd).
        /// Sparkfield waves 19 to 22 (the raid, the swarm of 21 and the Cragbacks of 22 in a row). Prism Causeway waves
        /// 13 to 18 at 0.6: the Roller King's own wave and the waves behind it. Every lost bot run of Hard there had
        /// the King through the north bridgeheads behind its crowd and fell four waves later; with the stretch at
        /// 15 to 18 and 0.7 the sensible bot still lost a seed of three, with 13 to 18 at 0.6 it wins all (94-100 %).
        /// </summary>
        public const float HardThinnedCrowd = 0.7f;
        public const float CausewayHardCrowd = 0.6f;

        /// <summary>
        /// S5 round C4: the raids of Whistling Narrows on Medium and Hard, a pressure that costs some of the base
        /// without ending a run. The level is held whole or lost whole on its walkers (Medium: whole at scalar 1.47,
        /// a seed lost at 1.5); with the raids half as large again the sensible bot wins Hard with 96 to 98 % of the base.
        /// </summary>
        public static readonly float[] NarrowsRaids = { 1f, 1.5f, 1.5f, 1f };
        private const int CausewayFirstPeakHeavy = 11;

        /// <summary>
        /// S5 round C4 (measured: bot 5, x1, seeds 1-3, sensible bot and searched plans; scalars 1.47 and 1.85): the
        /// walkers of the long levels 7 and 8 per difficulty (WaveScriptSpec.WalkerShare). Hard is set on the sensible
        /// bot, the human's stand-in (the curator's ruling of 2026-11-27 after Remco's Sparkfield Hard).
        /// Whistling Narrows Hard: at 1.25 (scalar 1.5) everything whole, at 1.4 (scalar 1.45) the sensible bot lost a
        /// seed, at 1.4 (scalar 1.55, the Pack Alpha on its whole bar) every seed; Psycho 1.38 with the Pack Alpha on
        /// 1.25: the sensible bot no seed, the plans two or three of three.
        /// Prism Causeway Hard 0.85: lighter than Medium's, because Hard there is carried by the Roller King and the
        /// gates; Psycho 1.25: the sensible bot every seed with 65 to 89 % of the base, two plans every seed.
        /// S5 round C5 (2026-11-28): those Psycho runs built the Tesla, the level's own reward, which a first-time
        /// player does not own there (Progression.OwnsRewardOf). Without it 1.25 lost every seed for the sensible bot
        /// in wave 17 (the Roller King at the base behind its crowd) and one plan of four won two seeds; the King on
        /// 0.85 or 0.7 of its bar and waves 13-18 at 0.7 of their crowd changed nothing. Psycho 1.1: the sensible bot
        /// still wins no seed (waves 17-21), one searched plan every seed with 89 to 95 % of the base.
        /// </summary>
        public static readonly float[] NarrowsWalkers = { 1.13f, 1.13f, 1.78f, 1.5f }; // Round rC1A, the expected player (were 1 / 1 / 1.33 / 1.38): see NarrowsMediumCrowd.
        public static readonly float[] CausewayWalkers = { 1f, 1f, 0.65f, 0.78f }; // Round rC1B, the pressure judge on the expected player (HumanPlans Average on Easy/Medium, Skilled on Hard/Psycho; were 1 / 1 / 0.85 / 1.1): see Docs/BALANCE_PLAYBOOK.md, rC1B.

        /// <summary>
        /// Round rC1A (2026-12-16, the expected player, measured by the planner window): Whistling Narrows' Medium gets more
        /// bodies on top of its walkers. Psycho's walkers stop at 1.5, where the Roller King's floor (it follows the walkers)
        /// still stands under Prism Causeway's Pack Alpha (WaveFormulaTests.TheLastBoss_GrowsWithTheLevel; levels before
        /// Basalt Gate write no last-boss share), and the rest comes as bodies. Medium's walkers stop at 1.13, so Hard's
        /// Roller King stays a plain difficulty step over Medium's (RoundBTests).
        /// </summary>
        public const float NarrowsMediumCrowd = 1.8f;
        public const float NarrowsPsychoCrowd = 1.8f;

        /// <summary>
        /// S5 round C4: the early boss of the long levels 7 and 8 per difficulty (WaveScriptSpec.EarlyBossShare).
        /// Prism Causeway Hard 0.7 (round B: 0.8): the King's bar is what a lost run is lost on.
        /// </summary>
        public static readonly float[] NarrowsEarlyBoss = { 1f, 1f, NarrowsHardEarlyBoss, 1.25f };
        public static readonly float[] CausewayEarlyBoss = { 1f, 1f, 0.7f, 1f };

        // Thousand Steps: the rift in the corner of the top step, where the Shalebats climb out.
        private const int StepsRift = 1;

        // Sparkfield: lightning strikes from this wave on, one marked cell a wave (S5 2, level 9).
        private const int SparkfieldFirstStrike = 12;

        // Thousand Steps: these waves run as one unbroken surge (S5 2, level 10).
        private const int StepsSurgeFrom = 28;
        private const int StepsSurgeTo = 30;

        /// <summary>
        /// S5 round C2 (2026-11-27, measured: bot 5, x1 and health multiples, seeds 1-3): the walkers of Sparkfield and
        /// Thousand Steps per difficulty (WaveScriptSpec.WalkerShare). On both maps every gun stands on the long first
        /// leg, nothing reaches a gate and Hard's second boss dies in front of the first one, so Hard and Psycho, whose
        /// formula walkers are softer than Medium's and pay more, played lighter than Medium: the sensible bot held
        /// Sparkfield to x1.25 on Medium and Hard alike and to x1.5 on Psycho, and Thousand Steps to x1 on Medium
        /// against x1.75 on Hard and x2 on Psycho. RoundC2Tests holds the stored waves to these.
        /// S5 round C3 (2026-11-27, the long levels: 26 and 36 waves, scalars 0.8 -> 1.5 and 1.25 -> 2.1 because a long
        /// level pays more in total): the shares are measured again at those scalars, sensible bot and searched plans,
        /// x1, seeds 1-3. Sparkfield Hard is a cliff: at 1.25 the best plan keeps the base whole on every seed, at 1.35
        /// nothing wins; Psycho 1.6 (was 2.4 at scalar 0.8). Thousand Steps Hard 2.3 (at 2.4 and 2.6 the sensible bot
        /// wins no seed while the plans stay whole), Psycho 2.6 (at 2.8 with the Roller King on 2.0 every plan lost in
        /// wave 22).
        /// S5 round C4 (2026-11-27, the curator's ruling after Remco played both levels): Hard is set on the sensible
        /// bot, the human's stand-in. Remco fell on Sparkfield Hard in wave 21 "almost every time" (walkers 1.3, the
        /// Core Wisp on 1.12 still alive seven waves after it came, which is why the HUD read BOSS): walkers back to 1,
        /// the Core Wisp on its bar, waves 19 to 22 thinned (HardThinnedCrowd): the sensible bot keeps the base whole on
        /// every seed. Thousand Steps Hard 2.3 -> 1.5 with the Roller King on 1.6: the sensible bot wins every seed
        /// with 90 to 98 % of the base. Thousand Steps Medium 1.08 (StepsMediumNudge): 95, 100, 96 %.
        /// </summary>        /// <summary>
        /// S5 round C4 (2026-11-27, Remco played Thousand Steps Medium: "pretty easy, the enemies don't do much damage;
        /// don't increase a lot, a small fraction"): Medium's walkers a small step above the level's scalar.
        /// </summary>
        public const float StepsMediumNudge = 1.3f; // Round rC1B (was 1.08): Medium in the band for the expected player (3 waves with a gate low, base 94 %).

        public static readonly float[] SparkfieldWalkers = { 1f, 1f, 1.3f, 1.49f }; // Round rC1B, the pressure judge on the expected player (HumanPlans Average on Easy/Medium, Skilled on Hard/Psycho; were 1 / 1 / 1 / 1.6): see Docs/BALANCE_PLAYBOOK.md, rC1B.
        public static readonly float[] StepsWalkers = { 1f, StepsMediumNudge, 2.4f, 2.4f }; // Round rC1B, the pressure judge on the expected player (HumanPlans Average on Easy/Medium, Skilled on Hard/Psycho; were 1 / nudge / 1.5 / 2.6): see Docs/BALANCE_PLAYBOOK.md, rC1B.

        /// <summary>
        /// S5 round C2: the Roller King of wave 11 on Thousand Steps, Hard and Psycho, above its formula bar
        /// (WaveScriptSpec.EarlyBossShare). At its bar it died in front of the first gate in 44 s; walkers alone did not
        /// move Hard (the sensible bot kept the base at 98 to 100 % with them at x2 and at x2.3), while every health
        /// multiple that lost the cell also carried a bigger boss into the surge.
        /// S5 round C3: wave 18 on the long level. Hard 1.6 -> 2.0 (the cap; with it the sensible bot loses a seed and
        /// some of the base), Psycho 1.7 -> 1.85 (2.0 with walkers 2.8 lost every plan).
        /// </summary>
        public static readonly float[] StepsEarlyBoss = { 1f, 1f, 1.6f, 1.85f };

        /// <summary>
        /// S5 round C2: Sparkfield's Core Wisp (wave 9 when measured, 14 since the level has 26 waves) on Psycho, above its formula bar. Walkers alone left the
        /// sensible bot two seeds of three there (x2 and x2.2) while Hard gave it one; Hard's own Core Wisp keeps its bar.
        /// S5 round C3: Hard 1.12 on the long level. At its bar (walkers 1.3) the sensible bot and the best plan won
        /// every seed; at 1.25 and 1.5 the best plan won one seed of three; at 1.12 both win two of three.
        /// </summary>
        public static readonly float[] SparkfieldEarlyBoss = { 1f, 1f, 1f, 1.5f };

        // S5 1.3: levels 7 to 13 can pay for their first repair drone by wave 4 on Medium (levels 1 to 6 start on nothing
        // and get there in wave 5 or 6). The same store on every difficulty; RoundATests holds the wave.
        private static readonly int[] FirstDroneByWaveFour = { 50, 50, 50, 50 };

        private static CampaignLevelSpec[] Crystal07To10 => new[]
        {
            // The canyon funnels the fast ones: Rollers from the first wave, Prowler packs, two hairpins with a pair of
            // gates each, and the base on the west edge for the first time.
            new CampaignLevelSpec
            {
                Key = "C1_07",
                Name = "Whistling Narrows",
                Area = "Whistling narrows",
                Briefing = "A canyon the wind sings through. Everything on the scans is fast, and the walls funnel it straight at us. Slow them at the bends.",
                Tint = "Canyon",
                Look = CrystalLook("C1_07"),
                Layout = new LayoutSpec
                {
                    // S5 round A: one road in an S, written with the base in the east and mirrored (Flip), so the
                    // creatures come from the east and the base stands on the west edge. Two gates just past the first
                    // hairpin (38 % and 44 % of the walk as played), so the ground inside that bend is their kill zone,
                    // and two round the second hairpin (59 % and 66 %); the pairs lie more than a ground gun's reach
                    // apart, so no single kill zone holds the level (D1). Two rifts: one south of the first leg and
                    // one beside the middle leg, behind the first pair. Second line: two pockets south of the last leg (the first
                    // hairpin lies above the approach, so the ground north of it belongs to the first pair).
                    Key = "C1_07", Template = RoadTemplate.Hook, Seed = 4107, Width = 42, Height = 22, Legs = 3, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[] { new Cell(0, 20), new Cell(37, 20), new Cell(37, 12), new Cell(6, 12), new Cell(6, 6), new Cell(41, 6) },
                        MainGateShares = new[] { 0.419, 0.47, 0.624, 0.675 },
                        SecondLine = new[] { new Cell(22, 2), new Cell(25, 3), new Cell(33, 3), new Cell(37, 3) },
                        Nests = new[] { new Cell(15, 17), new Cell(20, 10) },
                        ApproachFlats = "Stone",
                        MinGateGroups = 2,
                        Flip = true,
                    },
                    Terrain = new[] { new TerrainShare("Stone", 0.07f), new TerrainShare(LayoutTerrain.RaisedName, 0.04f) },
                    Nests = new[] { new NestCount("Stone", 2) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_07",
                    // S5 round C4 (2026-11-27, Remco: longer levels): 24 waves (was 15), with the Pack Alpha, the stampede
                    // out of the rift and the raids moved later with it.
                    Waves = NarrowsWaves,
                    Budget = 10f, FinalBudget = 190f,
                    // Fast from the first wave: Rollers and Prowler packs outrun a gun's turn, so the Chrono Field and the
                    // bends are the answer. Skitters keep the swarm guns busy, Cragbacks and the rifts' bats are the
                    // slow weight between.
                    Troops = new[]
                    {
                        Join("Roller", 1, 1.6f, 1.6f), Join("Skitter", 1, 2.2f, 0.42f, pack: 6), Join("Prowler", 3, 2.2f, 1.1f, pack: 4),
                        Join("Skitter", 4, 1.4f, LooseRunners, loose: true), Join("Shalebat", 5, 1.3f, 1.4f, Nest, 8f), Join("Cragback", 6, 1.2f, 2.5f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 9, 18, 22, 6, 14 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirRaidScale = NarrowsRaids,
                    AirSprinkleFrom = 1,
                    // Build-up, a first peak at 10 and 11, the Pack Alpha at 12 (Hard and Psycho) and plain waves to
                    // rebuild in, the stampede at 15 to open the second half, a late climb to the Roller King.
                    Rhythm = "RPPHRPPRPHRPPPPRHPRHRPHP",
                    // The spec's bosses: the Roller King closes the level of the fast ones (its rolling slam reaches a
                    // gun since round B, so it may be a level's boss: Round88bThreatTests) and the Pack Alpha is Hard's
                    // second boss.
                    Bosses = new[] { Boss(NarrowsWaves, "RollerKing"), Boss(NarrowsEarlyBossWave, "PackAlpha", Hard) },
                    // Round B, measured (x1, seeds 1-3): Hard's Pack Alpha of wave 8 outlived three waves behind the
                    // packs it walked in with; on this share of its bar it falls inside the first pair's kill zone.
                    // S5 round C4: wave 12 on the long level; the shares of the long level are NarrowsEarlyBoss.
                    WalkerShare = NarrowsWalkers,
                    Crowd = new[] { Crowd(1, NarrowsWaves, Medium, Medium, NarrowsMediumCrowd), Crowd(1, NarrowsWaves, Psycho, Psycho, NarrowsPsychoCrowd) },
                    EarlyBossShare = NarrowsEarlyBoss,
                    // The level's surprise (S5 1.5, the first of the continent's two "a nest opens behind the gates"):
                    // in wave 15 (9 on the short level) the rift behind the first pair of gates opens and Rollers pour out of it, past the
                    // first kill zone. Six as played on every difficulty (the count multiplier makes six of four on
                    // Hard and Psycho), not the spec's eight: a surprise is paid out of its wave's budget, and eight
                    // left the road itself one Skitter. Rollers have no element; the level names the rift for them
                    // (NestAssignment.MaySend).
                    Surprises = new[]
                    {
                        Surprise(NarrowsStampedeWave, 0, Medium, FromNest(NarrowsRearRift, "Roller", 6, interval: 0.6f, delay: 3f)),
                        Surprise(NarrowsStampedeWave, Hard, Psycho, FromNest(NarrowsRearRift, "Roller", 4, interval: 0.6f, delay: 3f)),
                    },
                },
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L07_Start" },
                },
                Money = 200 + CrystalMoneyStep * 6,
                StartEnergy = FirstDroneByWaveFour,
            },

            // Two causeways over a lake of black water, hopping from island to island: build ground only on the islands.
            new CampaignLevelSpec
            {
                Key = "C1_08",
                Name = "Prism Causeway",
                Area = "Prism lake",
                Briefing = "Black water and islands of glass. Two causeways cross the lake and there is little ground to build on: every island counts, and each one holds only its own bridge.",
                Tint = "Prism",
                Layout = new LayoutSpec
                {
                    // S5 round A, the first island map: two authored causeways, the north one winding over four
                    // bends, the south one over three, meeting four cells before the base. Everything off the road
                    // that is no island is lake. Gates on the bridgeheads: three round the third bend of the north
                    // causeway, two round the second bend of the south one. The islands of one causeway lie out of a
                    // ground gun's reach of the other (LayoutChecks holds it).
                    Key = "C1_08", Template = RoadTemplate.LateJoin, Seed = 108, Width = 42, Height = 24, Legs = 5, Gates = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 22), new Cell(6, 22), new Cell(6, 14), new Cell(13, 14), new Cell(13, 22), new Cell(20, 22),
                            new Cell(20, 14), new Cell(27, 14), new Cell(27, 22), new Cell(33, 22), new Cell(33, 12), new Cell(41, 12),
                        },
                        SecondRoad = new[]
                        {
                            new Cell(0, 2), new Cell(8, 2), new Cell(8, 8), new Cell(17, 8), new Cell(17, 2), new Cell(27, 2),
                            new Cell(27, 7), new Cell(37, 7), new Cell(37, 12),
                        },
                        MainGateShares = new[] { 0.482, 0.578, 0.663 },
                        SecondGateShares = new[] { 0.413, 0.54 },
                        Islands = new[]
                        {
                            // North causeway: a forward island in the first bend, the kill zone's three round the third.
                            new Cell(8, 17), new Cell(10, 19),
                            new Cell(16, 16), new Cell(18, 19),
                            new Cell(21, 15), new Cell(25, 19),
                            new Cell(29, 16), new Cell(31, 19),
                            // South causeway: a forward island in the first bend, the kill zone's two round the second.
                            new Cell(10, 4), new Cell(12, 6),
                            new Cell(13, 3), new Cell(15, 5),
                            new Cell(18, 3), new Cell(24, 5),
                            new Cell(29, 3), new Cell(31, 5),
                        },
                        SecondLine = new[] { new Cell(34, 9), new Cell(36, 10) },
                        Nests = new[] { new Cell(2, 17), new Cell(21, 11) },
                        ApproachFlats = string.Empty,
                        NorthAirVia = new[] { new Cell(23, 17), new Cell(41, 21) },
                        SouthAirVia = new[] { new Cell(20, 3), new Cell(41, 2) },
                    },
                    Nests = new[] { new NestCount("Water", 2) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_08",
                    // S5 round C4 (2026-11-27, Remco: longer levels): 28 waves (was 17), with the Roller King, the rise
                    // of the Tidebats and the raids moved later with it.
                    Waves = CausewayWaves,
                    SplitFronts = true,
                    // The kill zones as built (build cells within four of each gate group): the north causeway's
                    // three islands, the south one's two.
                    FrontGround = new[] { 43f, 28f },
                    AirRouteFronts = new[] { 0, 1 },
                    Budget = 14f, FinalBudget = 200f,
                    // Two fronts on little ground: Prowler packs and Rollers test each bridge, Skitter packs fill them,
                    // Wisps drift over the gates and Tidebats rise from the lake in the north-west.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.42f, pack: 6), Join("Roller", 5, 1.3f, 1.6f), Join("Prowler", 3, 2.2f, 1.1f, pack: 5),
                        Join("Wisp", 5, 1.3f, 1.3f), Join("Tidebat", 6, 1.3f, 1.3f, Nest, 8f, nest: CausewayNorthLake),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    // The first raid at 9, before the first peak: with it at 12 the sky gun it asks for was paid in
                    // wave 13 by selling a ground gun, one wave before Hard's Roller King.
                    AirWaves = new[] { 9, 22, 26, 6, 20 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up, a first peak at 10 and 11, plain waves to rebuild in, the Roller King at 14 (Hard and
                    // Psycho), the rise of the Tidebats at 18, a late climb to the Pack Alpha.
                    Rhythm = "PRPPHRPPPRHPPPPRPPHRPPHRPPHP",
                    // The spec's bosses: the Pack Alpha closes the level and the Roller King is Hard's second boss
                    // (round A's stand-ins, the Storm Matriarch and the Pack Alpha, are gone since the Roller King's
                    // slam reaches a gun).
                    Bosses = new[] { Boss(CausewayWaves, "PackAlpha"), Boss(CausewayEarlyBossWave, "RollerKing", Hard) },
                    // Round B, measured (x1, seeds 1-3): Hard's Roller King of wave 10 crossed the north bridgeheads
                    // with most of its bar while its pack rolled on to the base; no bot run won.
                    // S5 round C4: wave 14 on the long level; the shares of the long level are CausewayEarlyBoss.
                    WalkerShare = CausewayWalkers,
                    Crowd = new[] { Crowd(13, 18, Hard, Hard, CausewayHardCrowd) },
                    EarlyBossShare = CausewayEarlyBoss,
                    // The level's surprise (S5 1.5: flyers from a new direction): wave 18 (11 on the short level) comes down the north causeway
                    // alone, and Tidebats rise from the lake beside the south bridgehead, between the causeways, where
                    // no raid has flown. Seven as played on every difficulty (five times the count multiplier on Hard
                    // and Psycho).
                    RoadPlan = new[] { OnRoads(CausewayRiseWave, MainRoads.First) },
                    Surprises = new[]
                    {
                        Surprise(CausewayRiseWave, 0, Medium, FromNest(CausewaySouthLake, "Tidebat", 7, interval: 0.7f, delay: 9f)),
                        Surprise(CausewayRiseWave, Hard, Psycho, FromNest(CausewaySouthLake, "Tidebat", 5, interval: 0.7f, delay: 9f)),
                        // S5 round C4: the heavy wave of the first peak is over in three seconds this early in a long level;
                        // the lake's default group twenty seconds in would stand alone after a silence the grammar forbids.
                        Surprise(CausewayFirstPeakHeavy, 0, Psycho),
                    },
                },
                // S5 M2: the islands are fused glass (the continent's violet ground stays everywhere else).
                Look = Dressed("C1_08", new LookSpec { GroundLayer = "Glass" }),
                RewardTower = "Tesla",
                // Remco, 2026-11-28: it runs on the planet's own crystal.
                Source = "StolenAlienTech",
                Credit = "Built in Dr. Voss's crystal lab",
                RewardStory = "Dr. Voss found what the crystals can power: a coil that throws lightning from one creature to the next.",
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L08_Start" },
                },
                Money = 200 + CrystalMoneyStep * 7,
                StartEnergy = FirstDroneByWaveFour,
            },

            // A plain under a standing storm: tight packs that run, two tight hairpins, and the Tesla's first field.
            new CampaignLevelSpec
            {
                Key = "C1_09",
                Name = "Sparkfield",
                Area = "Spark field",
                Briefing = "A plain under a storm that never moves on. They come in tight packs and they come running. The Tesla is yours: put it where they bunch. And watch the sky, it strikes down here too.",
                Tint = "Storm",
                Look = CrystalLook("C1_09"),
                Layout = new LayoutSpec
                {
                    // S5 round C: one road from the south-west to the base in the north-east over two tight hairpins
                    // (five and four rows of ground inside them). Two gates on the middle leg just past the first
                    // hairpin, two round the second: one before the bend and one after it, so the ground inside that
                    // bend sees both. The pairs lie fourteen cells apart: two kill zones (D1). Second line: a pocket
                    // north of the last leg and one south of it, east of the first pair's reach.
                    Key = "C1_09", Template = RoadTemplate.Hook, Seed = 109, Width = 40, Height = 22, Legs = 3, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[] { new Cell(0, 3), new Cell(33, 3), new Cell(33, 9), new Cell(7, 9), new Cell(7, 16), new Cell(39, 16) },
                        MainGateShares = new[] { 0.404, 0.462, 0.577, 0.74 },
                        SecondLine = new[] { new Cell(24, 18), new Cell(27, 19), new Cell(33, 12), new Cell(35, 13) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 2,
                    },
                    Terrain = new[] { new TerrainShare(LayoutTerrain.RaisedName, 0.04f) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_09",
                    // 2026-11-27, Remco: waves up to 60 are fine. 26 (was 16), with the Core Wisp, the lightning and the raids moved
                    // later with it.
                    Waves = 26,
                    Budget = 11f, FinalBudget = 195f,
                    // Bunched and running: Skitters twelve to a pack a third of a second apart and Prowlers six to a
                    // pack are the Tesla's fight (a capped Cannon misses runners); Wisps keep a Laser in the mix and
                    // Cragbacks are the slow weight between.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.6f, 0.3f, pack: 12), Join("Prowler", 2, 2.4f, 1f, pack: 6), Join("Wisp", 4, 1.3f, 1.3f), Join("Cragback", 6, 1.2f, 2.5f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 10, 19, 24, 7, 16 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                    AirSprinkleFrom = 1,
                    // Build-up, a first peak round wave 11, a breather, the Core Wisp at 14, a late climb to the Brood Mother.
                    Rhythm = "PRPPHRPPRPHPRPPHPRPPRHPPHP",
                    Bosses = new[] { Boss(26, "BroodMother"), Boss(14, "CoreWisp", Hard) },
                    WalkerShare = SparkfieldWalkers,
                    Crowd = new[] { Crowd(19, 22, Hard, Hard, HardThinnedCrowd) },
                    EarlyBossShare = SparkfieldEarlyBoss,
                },
                // The level's surprise (S5 1.5): from wave 12 the storm strikes a marked cell every wave. The cells are
                // where a player builds: inside the first hairpin beside the first pair, inside the second beside the
                // second pair, and south of the middle leg between them. A gun in the ring falls silent for three
                // seconds; a Tesla there is fed and fires half as fast again for six.
                Events = new[]
                {
                    new LevelEvent(LevelEventKind.Lightning, SparkfieldFirstStrike, 0, new[] { new Vector2Int(29, 7), new Vector2Int(11, 12), new Vector2Int(23, 7), new Vector2Int(12, 7) }),
                },
                RewardHeroPerk = "Perk_WideSlash",
                Credit = "Spencer's own blade drill",
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L09_Start" },
                },
                Money = 200 + CrystalMoneyStep * 8,
                StartEnergy = FirstDroneByWaveFour,
            },

            // The continent's largest crowds come down three steps of a mountainside: reach is bought with height.
            new CampaignLevelSpec
            {
                Key = "C1_10",
                // S5 M2: the tops of the terraces are blue-black slate (the second layer lies on raised ground).
                Look = Dressed("C1_10", new LookSpec { AltLayer = "Slate" }),
                Name = "Thousand Steps",
                Area = "Thousand steps",
                Briefing = "Terraces cut into the mountain, and more contacts than we have ever counted. The road comes down three steps. A gun on a terrace's edge sees the step above and the step below: take the high ground.",
                Tint = "Terrace",
                Layout = new LayoutSpec
                {
                    // S5 round C, the terrace map: one road zigzagging down three steps (legs at rows 21, 12 and 5, six
                    // rows of ground between them). A gate group on each step down: two on the east stair between the
                    // top step and the middle one, two in the middle of the middle step, one on the bottom step past
                    // the west stair; each more than a ground gun's reach from the next (three kill zones). Between
                    // the legs lie the terraces: strips of high ground two cells deep whose guns reach the leg above
                    // and the leg below (ForwardDefenceSpec.Terraces). The rift lies in the west corner of the top step.
                    Key = "C1_10", Template = RoadTemplate.Hook, Seed = 110, Width = 44, Height = 24, Legs = 3, Gates = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[] { new Cell(0, 21), new Cell(38, 21), new Cell(38, 12), new Cell(5, 12), new Cell(5, 5), new Cell(43, 5) },
                        MainGateShares = new[] { 0.352, 0.408, 0.496, 0.544, 0.744 },
                        Terraces = new[]
                        {
                            new Cell(9, 16), new Cell(20, 17),
                            new Cell(24, 16), new Cell(33, 17),
                            new Cell(8, 8), new Cell(15, 9),
                        },
                        SecondLine = new[] { new Cell(26, 7), new Cell(28, 8), new Cell(32, 1), new Cell(34, 2) },
                        Nests = new[] { new Cell(2, 17) },
                        ApproachFlats = string.Empty,
                        MinGateGroups = 3,
                    },
                    Terrain = new[] { new TerrainShare("Stone", 0.03f) },
                    Nests = new[] { new NestCount("Stone", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_10",
                    // 2026-11-27, Remco: longer levels (up to 60 is fine). 36 waves (was 20), the Roller King at 18 and the surge at 28 to 30.
                    Waves = 36,
                    Budget = 12f, FinalBudget = 215f,
                    // Numbers: the soft walkers of the plains in their largest packs, Cragbacks three abreast, and
                    // Shalebats out of the rift on the top step. No Wisp: with the Skyray that is six kinds, all the
                    // wave preview has places for (WavePreviewTests).
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.6f, 0.36f, pack: 8), Join("Prowler", 2, 2.2f, 1f, pack: 6), Join("Skitter", 3, 1.5f, LooseRunners, loose: true), Join("Roller", 4, 1.3f, 1.6f),
                        Join("Cragback", 5, 1.3f, 2.2f, pack: 3), Join("Shalebat", 7, 1.3f, 1.4f, Nest, 8f, nest: StepsRift),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 12, 21, 33, 8, 16, 25 },
                    AirWavesPerDifficulty = new[] { 3, 4, 5, 6 },
                    AirSprinkleFrom = 1,
                    // Three climbs: to a heavy wave at 11, to the Roller King at 18 and its aftermath, and through the surge
                    // (28 to 30) to the Brood Mother, with plain waves between them to rebuild in.
                    Rhythm = "PRPPHRPPRPHPRPPHPPRPRHPPRPHPRRPRHPPH",
                    Bosses = new[] { Boss(36, "BroodMother"), Boss(18, "RollerKing", Hard) },
                    WalkerShare = StepsWalkers,
                    EarlyBossShare = StepsEarlyBoss,
                },
                // The level's surprise (S5 1.5): waves 28 to 30 run as one unbroken surge. No countdown between them,
                // the HUD counts the contacts on the field and the music stays on its heavy loop.
                Events = new[] { new LevelEvent(LevelEventKind.Surge, StepsSurgeFrom, StepsSurgeTo) },
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L10_Start" },
                },
                Money = 200 + CrystalMoneyStep * 9,
                StartEnergy = FirstDroneByWaveFour,
            },
        };
    }
}

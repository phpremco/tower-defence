using Game.Balance;
using Game.Levels;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Northern Crown's finale, Warden's Lake (PLAN_C3 section 3; draft C3-P4). A frozen lake fills the north, and the Frost
    /// Warden lies under its ice from the first wave, where the player can see him. Two roads reach the base in the middle,
    /// one at each door; the third starts on the lake, sealed by ice, and joins the west road's last leg. On
    /// <see cref="WardenRaidWave"/> he breaks out there, the seal goes with him and the third road is open from then on; he
    /// raids down it and, driven off, goes back down the hole. On the last wave he comes for the base.
    /// </summary>
    public static partial class LevelSpecs
    {
        public const int WardenLakeWaves = 60;

        /// <summary>Half-way, as the Gravemaw's raid on wave 30 of 60 (ruling 196): he breaks out of the lake once and goes back down when driven off.</summary>
        public const int WardenRaidWave = 30;

        public const int WardenFirstRaid = 8;
        public const int WardenFirstBurrow = 13;
        public const int WardenSecondBurrow = 41;
        public const int WardenEarlyBossWave = 21;

        /// <summary>The Frost Warden's book bar (body 6950 + armour 1200, his data since round 29), the unit of his multipliers.</summary>
        public const float WardenBookBar = 8150f;

        // The climbs of the finale: ten waves each, so sixty waves are not one climb.
        private const int WardenClimb = 10;

        /// <summary>
        /// His bar over the Cinder Matriarch's per difficulty (PLAN_C3 section 3): one continent step higher (x1.15) in
        /// effective health, and his ice armour lets only half of each hit through over the first half of his bar, so each
        /// point shown is worth about 1.6 of hers. Shown bar = hers x 1.15 / 1.6 = x0.72, on every difficulty.
        /// </summary>
        public const float WardenOverMatriarch = 1.15f / 1.6f;

        /// <summary>
        /// rC3T: his Easy finale bar on top of the rule above. On Easy the expected player won the 59 waves before him
        /// with the base whole and then lost the base to him alone (at 0.6 and 0.7 of the bar he still broke it, at 0.6 with 434 health left; at 0.5 he fell after 25 s).
        /// </summary>
        private const float WardenEasyFinale = 0.5f;

        /// <summary>
        /// The walkers per difficulty (Easy to Psycho). The draft was a step above C2_20's (1.3 / 1.64 / 2.5 / 3); rC3T calibrated
        /// them on the pressure judge, where the draft lost every cell (Hard and Psycho at his raid, Medium late).
        /// </summary>
        public static readonly float[] WardenWalkers = { 1.05f, 1.15f, 1.6f, 2.4f };

        /// <summary>The raids' crowd against the walkers' health, as C2_20 (a flyer is as tough as a walker; only the sky guns meet it).</summary>
        public static readonly float[] WardenRaids = { 0.7f, 0.65f, 0.6f, 0.6f };

        /// <summary>
        /// The bar rule (as <see cref="AshenFinaleBoss"/>, Docs/COMBAT_RULES.md): his bar on each difficulty is the
        /// Matriarch's times <see cref="WardenOverMatriarch"/>, written in the Gravemaw's form (book bars). Easy 11.7k (times
        /// <see cref="WardenEasyFinale"/>: 5.9k), Medium 25.2k, Hard 49.4k, Psycho 124k shown (calculated). A fresh array each read, for the same reason as hers.
        /// </summary>
        public static float[] WardenFinaleBoss
        {
            get
            {
                float[] hers = AshenFinaleBoss;
                var bar = new float[hers.Length];
                for (int i = 0; i < bar.Length; i++)
                {
                    bar[i] = hers[i] * MatriarchBookBar / WardenBookBar * WardenOverMatriarch * (i < Medium ? WardenEasyFinale : 1f);
                }

                return bar;
            }
        }

        // Build-up; plain waves round his raid (29 to 31), so every gun can turn on him; climbs of rushes and heavy waves to the
        // fight on a plain last wave.
        private const string WardenRhythm = "PPRPHP" + "PRPRHP" + "RPRPHP" + "PRPRHP" + "PPPPPP" + "RPRPHP" + "PRPRHP" + "RPRPHP" + "PRPRHP" + "RPRPPP";

        // The west road: from the west shore down through the south-west and in at the west door; the lake road joins its last leg.
        private static readonly Cell[] WardenWest =
        {
            new Cell(0, 16), new Cell(4, 16), new Cell(4, 1), new Cell(17, 1), new Cell(17, 8), new Cell(10, 8), new Cell(10, 13), new Cell(21, 13),
        };

        private static CampaignLevelSpec[] North20 => new[]
        {
            new CampaignLevelSpec
            {
                Key = "C3_20", Name = "Warden's Lake", Area = "Warden's lake",
                Briefing = "The great lake, frozen to the bottom, and our base on its south shore. Two roads come round the shore to our doors. Something enormous lies under the ice and does not move. There is a third road along the shore, and the ice still holds it shut.",
                Tint = "Ice",
                Layout = new LayoutSpec
                {
                    Key = "C3_20", Template = RoadTemplate.LateJoin, Seed = 320, Width = 44, Height = 26, Legs = 5, Gates = 5, MaxFronts = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = WardenWest,
                        // The east road folds down and up the east shore twice before it reaches the east door.
                        SecondRoad = SplitBaseRoad(WardenWest, 2, new Cell(43, 24), new Cell(40, 24), new Cell(40, 1), new Cell(34, 1), new Cell(34, 23), new Cell(28, 23), new Cell(28, 12)),
                        // The lake road: across the ice from the west shore, past the hole, down to the west door's last leg; sealed until he breaks out.
                        ThirdRoad = new[] { new Cell(0, 24), new Cell(4, 24), new Cell(4, 20), new Cell(18, 20), new Cell(18, 13) },
                        SplitBase = true,
                        MainGateShares = new[] { 0.4, 0.57 },
                        SecondGateShares = new[] { 0.38, 0.66 },
                        // rF9: the shore gate a step west (0.4 -> 0.37), and the lake moved west (x 6 to 21 with a small west arm instead of
                        // x 10 to 25), so its west end lies further from its middle than its east end. The Warden comes up at the pool cell
                        // furthest from the middle (ContinentBossBrain.TryExit), so he now lands on the shore road before its gate. With the lake from x 10 he
                        // landed past the gate at (9,20) and walked to the west door unopposed; a gate nearer the base is not allowed (closed
                        // approach).
                        ThirdGateShares = new[] { 0.37 },
                        // The lake: the north-west and the middle of the north shore, the lake road a span across it.
                        Liquids = new[] { new LiquidRect("Ice", new Cell(7, 22), new Cell(21, 25)), new LiquidRect("Ice", new Cell(5, 23), new Cell(6, 24)) },
                        SecondLine = new[] { new Cell(12, 10), new Cell(15, 11), new Cell(6, 11), new Cell(7, 12), new Cell(29, 12), new Cell(31, 15), new Cell(19, 17), new Cell(19, 19) },
                        ApproachFlats = string.Empty, MinGateGroups = 3,
                    },
                    Terrain = new TerrainShare[0],
                    Sinkholes = new[] { new LayoutSinkhole(new Cell(1, 8), "Ice", WardenFirstBurrow), new LayoutSinkhole(new Cell(10, 4), "Ice", WardenSecondBurrow) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C3_20", Waves = WardenLakeWaves, SplitFronts = true, ExtraRoads = new[] { LayoutChecks.ThirdRoadPath }, FrontGround = new[] { 51f, 39f, 25f },
                    Budget = 18f, FinalBudget = 360f,
                    // Everything the continent taught, climb by climb beside the Prowler packs: plate, then huddles behind weavers,
                    // glass (Thermal Shock) from the third climb, fire walkers, diggers, stampedes for the last climb to him.
                    Troops = new[]
                    {
                        Join("Prowler", 1, 2f, 0.9f, pack: 5, lastWave: 3 * WardenClimb), Join("Skitter", 4, 0.6f, LooseRunners, loose: true, lastWave: 3 * WardenClimb),
                        Join(ProjectGenerator.ShardbackId, 2, 3.5f, 2.4f, pack: 2, lastWave: 4 * WardenClimb),
                        Join(ProjectGenerator.ShiverlingId, WardenClimb + 1, 3f, 0.2f, pack: 10), Join(ProjectGenerator.HoarweaverId, WardenClimb + 1, 2f, 1.6f, pack: 2),
                        Join(ProjectGenerator.GlazebackId, 2 * WardenClimb + 2, GlazeWeight, 2.6f, minDifficulty: Hard, pack: 1),
                        Join(ProjectGenerator.GlazebackId, 2 * WardenClimb + 2, GlazeLightWeight, 2.6f, maxDifficulty: Medium, pack: 1),
                        Join("Slagstrider", 3 * WardenClimb + 2, 2.2f, 1.1f, pack: 3, lastWave: 5 * WardenClimb),
                        Join(ProjectGenerator.SiftjawId, 3 * WardenClimb + 2, 1.6f, 1f, pack: 2),
                        Join("Roller", 4 * WardenClimb + 1, 2.4f, 0.9f, pack: 5), Join(ProjectGenerator.ShardbackId, 5 * WardenClimb + 1, 4f, 2.2f, pack: 2),
                        Join("Frostbat", 2 * WardenClimb + 1, 1.2f, DenseFlock, Nest, 5f, pack: 5, nest: 1, lastWave: 5 * WardenClimb),
                    },
                    Flyer = "Skyray", FlyerInterval = LooseFlyers,
                    // Raids keep three waves clear of his raid (30) and of the early boss (21).
                    AirWaves = new[] { WardenFirstRaid, 16, 25, 37, 52, 12, 42, 56 }, AirWavesPerDifficulty = new[] { 3, 4, 6, 7 }, AirSprinkleFrom = 1, AirRaidScale = WardenRaids,
                    Rhythm = WardenRhythm,
                    RoadPlan = WardenRoads(),
                    Bosses = new[]
                    {
                        Boss(WardenLakeWaves, "FrostWarden", 0, new[] { BossRoute.ThirdRoad }),
                        Boss(WardenEarlyBossWave, ProjectGenerator.FloebreakerId, Hard, new[] { BossRoute.SecondRoad }),
                    },
                    WalkerShare = WardenWalkers,
                    FinaleBossHealth = WardenFinaleBoss,
                    EarlyBossShare = DraftEarlyBoss,
                    Surprises = new[]
                    {
                        Surprise(WardenFirstBurrow, FromNest(1, ProjectGenerator.SiftjawId, 6, interval: 0.9f, delay: 4f)),
                        Surprise(24, FromNest(1, ProjectGenerator.HoarweaverId, 4, interval: 0.9f, delay: 4f)),
                        Surprise(WardenSecondBurrow, FromNest(2, ProjectGenerator.GlazebackId, 3, interval: 2f, delay: 4f), FromNest(1, "Roller", 6, interval: 0.8f, delay: 8f)),
                        Surprise(53, FromNest(1, ProjectGenerator.ShardbackId, 4, interval: 2f, delay: 4f), FromNest(2, ProjectGenerator.SiftjawId, 6, interval: 0.9f, delay: 8f)),
                    },
                },
                // The lake road is sealed by ice until he breaks out (his raid wave); it never closes again.
                Routes = new[] { new RouteScheduleSpec { Road = 2, OpensAtWave = new[] { WardenRaidWave }, WarnWaves = 3, CountdownWaves = 0, Colour = "#52F0CF" } },
                // Ruling 196 for him: he breaks out of the lake at the head of the lake road and raids down it (C3-F9).
                BossRaid = new BossRaidSpot(WardenRaidWave, LayoutChecks.ThirdRoadPath),
                Look = Dressed("C3_20", NorthLook("C3_20", new Cell(24, 18))),
                Story = NorthStory("C3_20"),
                Money = NorthMoney + CrystalMoneyStep * 19, StartEnergy = FirstDroneByWaveThree,
            },
        };

        // West and east doors in turns; the lake road joins on the raid and stays: from then on all three in turns, all three
        // on the heavy waves of the last climb, and the two doors on his wave while he takes the lake road.
        private static RoadSpec[] WardenRoads()
        {
            MainRoads[] before = { MainRoads.First, MainRoads.Second, MainRoads.Both, MainRoads.Second, MainRoads.First, MainRoads.Both };
            MainRoads[] after = { MainRoads.Third, MainRoads.All, MainRoads.First | MainRoads.Third, MainRoads.Second, MainRoads.All, MainRoads.Second | MainRoads.Third };
            var plan = new RoadSpec[WardenLakeWaves];
            for (int wave = 1; wave <= WardenLakeWaves; wave++)
            {
                MainRoads roads = wave == WardenLakeWaves ? MainRoads.Both
                    : wave <= WardenRaidWave ? before[(wave - 1) % before.Length]
                    : after[(wave - WardenRaidWave - 1) % after.Length];
                plan[wave - 1] = OnRoads(wave, roads);
            }

            return plan;
        }
    }
}

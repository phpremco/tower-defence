using Game.Balance;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// Crystal Plains, levels 1 to 6 (S4): the specs as they were in <c>LevelSpecs.Crystal.cs</c> until S5 round A split
    /// the continent into one file per block. Nothing in them changed with the move.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>
        /// Round rC1A (2026-12-16, the expected player: the upgrades a player has after every earlier level of the difficulty,
        /// as dev mode plays them): the planner window (wins x1.25 / x1.12 / x1.0 on Medium / Hard / Psycho, first loss near
        /// x1.4 / x1.4 / x1.25) measured these levels soft on some difficulties. Levels 1 to 6 keep one scalar and the
        /// formula's last boss (RoundC2Tests, RoundM4cTests), so the lever is the crowd (WaveScriptSpec.Crowd): more bodies,
        /// one difficulty at a time. Easy keeps its crowd. Cells the planner already held inside the window, or lost below it
        /// (Glass Meadows Medium and Hard, Shard Ridge Hard, Landing Site Psycho), keep their old numbers. Glass Meadows
        /// Psycho keeps its old crowd too: more bodies there paid more bounty than they cost (crowd 1.55 to 2.8 left the
        /// planner's gates whole at x1.25), and a Psycho-only health lever needs a walker share this level may not write.
        /// </summary>
        public const float ShardRidgeMediumCrowd = 1.2f;
        public const float FaultLineMediumCrowd = 1.6f;
        public const float FaultLinePsychoCrowd = 1.75f;
        public const float QuartzFlatsMediumCrowd = 2.3f;
        public const float QuartzFlatsHardCrowd = 1.34f;
        public const float QuartzFlatsPsychoCrowd = 2.1f;
        public const float CrysiumVeinPsychoCrowd = 2.15f;

        private static CampaignLevelSpec[] Crystal01To06 => new[]
        {
            // The first attack: ant crowds up the road and stone crawlers climbing out of the rifts. No sky at all.
            new CampaignLevelSpec
            {
                Key = "C1_01",
                Name = "Landing Site",
                Area = "South-west coast",
                Briefing = "The landing site on the south-west coast. Something is climbing out of the cracks in the plain and coming up the road. Hold the gates.",
                Tint = "Crystal",
                Look = CrystalLook("C1_01"),
                Layout = new LayoutSpec
                {
                    Key = "C1_01", Template = RoadTemplate.Serpentine, Seed = 101, Width = 36, Height = 20, Legs = 3, Gates = 3,
                    Terrain = new[] { new TerrainShare("Stone", 0.06f), new TerrainShare(LayoutTerrain.RaisedName, 0.03f) },
                    Nests = new[] { new NestCount("Stone", 2) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_01",
                    Waves = 12,
                    Budget = 7f, FinalBudget = 95f,
                    // Roles from the first level (round 21a): ant packs that bunch for the Cannon, loose runners for the Gun
                    // Turret's rate of fire, and plated Cragbacks (road and rifts) that shrug off fresh light guns.
                    // Round 74: the rift Cragbacks come in ones and twos, so their rift is authored, not drawn: the rear rift
                    // (the level's first nest, behind the first gate), the lesson Remco kept on 2026-11-10, now on every run.
                    // Round 79: the rift troop joins in wave 7, where the lesson always was; the grammar repeats it later.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2f, 0.45f, pack: 6), Join("Skitter", 3, 2f, LooseRunners, loose: true), Join("Cragback", 7, 1.4f, 2.6f, Nest, 7f, nest: LandingSiteRearRift),
                        Join("Cragback", 6, 1f, 2.6f),
                    },
                    Rhythm = "PPRHPRPHRPHP",
                    AirSprinkleFrom = 4,
                    Bosses = new[] { Boss(12, "BroodMother"), Boss(8, "BroodMother", Hard), Boss(5, "BroodMother", Psycho) },
                    // Round 81: the lesson of the rear rift is the level's own surprise. No wave's share buys a group of
                    // Cragbacks, and the grammar's default never sends a stray, so the level writes it: one Cragback out of
                    // the rear rift in the middle of wave 7 and once more late, on the waves the lesson had in round 80 (the
                    // count multiplier makes it two on Hard and Psycho).
                    Surprises = new[]
                    {
                        Surprise(7, FromNest(LandingSiteRearRift, "Cragback", 1, delay: 7f)),
                        Surprise(11, 0, 0, FromNest(LandingSiteRearRift, "Cragback", 1, delay: 7f)),
                        Surprise(10, Medium, Psycho, FromNest(LandingSiteRearRift, "Cragback", 1, delay: 7f)),
                    },
                },
                RewardTower = "Laser",
                Source = "HomePlanetIntel",
                Credit = "Rebuilt by Dr. Voss's lab",
                RewardStory = "Dr. Voss rebuilt a mining laser into a turret: it fires fast but light, made for swarms.",
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L01_Start" },
                    new StorySpec { Kind = "WaveStart", Wave = 2, Dialogue = "Dlg_L01_Wave2" },
                    new StorySpec { Kind = "FirstSighting", Enemy = "Cragback", Dialogue = "Dlg_L01_Stone" },
                    new StorySpec { Kind = "BossSpawn", Dialogue = "Dlg_L01_Boss" },
                    new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_L01_Won" },
                },
                Money = 200,
            },

            // Big, weak swarms for the new laser, wisps that both kinds of gun can hit, crawlers behind them.
            new CampaignLevelSpec
            {
                Key = "C1_02",
                Name = "Glass Meadows",
                Area = "Glass meadows",
                Briefing = "Crystal grass to the horizon. The swarms come in numbers now, many and weak: fast guns will count more than heavy ones.",
                Tint = "Wood",
                Look = CrystalLook("C1_02"),
                Layout = new LayoutSpec
                {
                    // Round 88l: forward defence on one road (Docs/LEVEL_GUIDE.md). The road is the hook the seed drew.
                    // The gates left the spawn (11 %) and the last leg for the block between the second and the third
                    // column: one on the second column, two on the third and one just past its turn, at 36 % to 71 % of
                    // the walk. Second line: a pocket west of the last column and a block south of the stretch to the
                    // base. The meadow's one rift is authored inside the block, behind the first gate.
                    Key = "C1_02", Template = RoadTemplate.Hook, Seed = 102, Width = 38, Height = 22, Legs = 4, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 18), new Cell(3, 18), new Cell(3, 4), new Cell(10, 4), new Cell(10, 19), new Cell(19, 19),
                            new Cell(19, 4), new Cell(28, 4), new Cell(28, 18), new Cell(37, 18),
                        },
                        MainGateShares = new[] { 0.358, 0.558, 0.621, 0.705 },
                        SecondLine = new[] { new Cell(25, 12), new Cell(26, 15), new Cell(31, 14), new Cell(33, 16) },
                        Nests = new[] { new Cell(14, 15) },
                        ApproachFlats = "Water",
                    },
                    Terrain = new[] { new TerrainShare("Water", 0.06f), new TerrainShare("Stone", 0.03f), new TerrainShare(LayoutTerrain.RaisedName, 0.03f) },
                    Nests = new[] { new NestCount("Stone", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_02",
                    Waves = 12,
                    Budget = 8f, FinalBudget = 115f,
                    // The swarm level: most ants come loose (rate of fire, the new Laser), a few packs bunch for the Cannon,
                    // and plated Cragbacks from wave 5 stop a row of light guns (round 21a).
                    Troops = new[]
                    {
                        Join("Skitter", 1, 4f, LooseRunners, loose: true), Join("Skitter", 4, 1.5f, 0.35f, pack: 8), Join("Cragback", 5, 1.5f, 2.6f),
                        Join("Wisp", 6, 1.5f, 1.3f),
                        // Round 34b (Remco): from Hard on, a tight pack of three plated Cragbacks walks in from wave 3, so a row of light guns
                        // (Gun, Laser) breaks before the last third and anti-armour (Cannon, Railgun) is needed.
                        Join("Cragback", 3, 2.5f, 2f, minDifficulty: Hard, pack: 3),
                        // Round 79: the meadow's one rift lies behind the first gate; its crawlers are the level's surprise,
                        // two waves after the first Cragbacks have come up the road.
                        Join("Cragback", 7, 1.5f, 2.6f, Nest, 7f, nest: GlassMeadowsRearRift),
                    },
                    Rhythm = "PRPHRPHRPHRP",
                    AirSprinkleFrom = 4,
                    Bosses = new[] { Boss(12, "BroodMother"), Boss(9, "CoreWisp", Hard), Boss(5, "BroodMother", Psycho) },
                    // S5 round B, Hard only (start money back on the 220 Remco played): with the drone energy no bot
                    // run killed Hard's Core Wisp of wave 9; it was still on the road, behind the swarm, when the
                    // level fell in wave 12. It walks in on this share of its formula bar (measured, x1, seeds 1-3); the Brood Mother of the last wave keeps hers.
                    EarlyBossShare = new[] { 1f, 1f, GlassMeadowsHardEarlyBoss, 1f },
                    // Round 82 (Remco): the meadow's rift opens once, late and small, from Medium on: two Cragbacks out of
                    // the rear rift in the middle of wave 10. Two as played on every difficulty that has it: the count
                    // multiplier makes two of one on Hard and Psycho, so those write one. Easy keeps its rift quiet.
                    Surprises = new[]
                    {
                        Surprise(10, Medium, Medium, FromNest(GlassMeadowsRearRift, "Cragback", 2, delay: 7f)),
                        Surprise(10, Hard, Psycho, FromNest(GlassMeadowsRearRift, "Cragback", 1, delay: 7f)),
                    },
                },
                RewardTower = "Rocket",
                Source = "HomePlanetIntel",
                Credit = "Built on Dr. Voss's orders",
                RewardStory = "Dr. Voss had anti-air guns built. Just in case, she says.",
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L02_Start" },
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L02_RepairDrone" },
                    new StorySpec { Kind = "WaveStart", Wave = 6, Dialogue = "Dlg_L02_Swarm" },
                },
                // Drones one kind a level, where the balance model first finds them worth their price (Docs/BALANCE.md, "Drones,
                // one at a time"): the gates lose 500 to 1000 health here, more than a repair drone costs to mend by hand.
                IntroduceDrones = new[] { "RepairDrone" },
                Money = 200 + CrystalMoneyStep,
            },

            // A second track out of the south; the first flyers come late, packed, over the ridge.
            new CampaignLevelSpec
            {
                Key = "C1_03",
                Name = "Shard Ridge",
                Area = "Shard ridge",
                Briefing = "A ridge of crystal shards, and a second track comes up out of the south. Keep an eye on the sky.",
                Tint = "Sand",
                Look = CrystalLook("C1_03"),
                Layout = new LayoutSpec
                {
                    // Round 88i, experimental (Remco: the gates here were decoys and every gun stood in one block before
                    // the base): forward defence. The same three legs two rows up, the south track joins ten cells before
                    // the base instead of at the start of the last leg, a gate on each road in the middle of its walk
                    // (two on the long one), none near the base, and the last stretch closed for guns but four spots.
                    // The sand flats of the closed approach count in the sand share.
                    Key = "C1_03", Template = RoadTemplate.LateJoin, Seed = 103, Width = 40, Height = 22, Legs = 3, Gates = 5, Plazas = 1,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[] { new Cell(0, 20), new Cell(35, 20), new Cell(35, 14), new Cell(5, 14), new Cell(5, 11), new Cell(39, 11) },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(29, 2), new Cell(29, 11) },
                        MainGateShares = new[] { 0.52, 0.574, 0.63 },
                        SecondGateShares = new[] { 0.375, 0.5 },
                        // Round 88j (Remco: "once they are through the gates I can do nothing"): a second line. A pocket of
                        // ten cells south of the last leg, just before the plaza where the roads meet, out of reach of the
                        // gates' leg, plus the four spots before the base.
                        // Round 88l (Remco: "from the plaza they go straight right, and one of the four spots is the
                        // air defence anyway"): the pocket is eight cells and a block of nine lies south of the stretch
                        // from the plaza to the base, out of reach of the middle leg, so the stretch has guns of its own
                        // and a sky gun or two there do not empty the ground fallback.
                        SecondLine = new[] { new Cell(23, 8), new Cell(26, 9), new Cell(33, 7), new Cell(35, 9) },
                        // Round 88n (Remco: "once you know where the air raids are you can't lose"; both routes ended over
                        // the block south of the stretch): the north route flies the length of the long road's front,
                        // over its gates, and comes down on the base along the east edge; the south route follows the
                        // track over its gates and comes up the east edge. No gun reaches both before the base.
                        NorthAirVia = new[] { new Cell(14, 16), new Cell(39, 19) },
                        SouthAirVia = new[] { new Cell(21, 3), new Cell(39, 3) },
                    },
                    Terrain = new[] { new TerrainShare("Sand", 0.09f), new TerrainShare("Stone", 0.03f), new TerrainShare(LayoutTerrain.RaisedName, 0.03f) },
                    Nests = new[] { new NestCount("Stone", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_03",
                    Waves = 16,
                    // Round 88j: two fronts (the map's forward defence), so every wave comes down both roads.
                    SplitFronts = true,
                    // Round 88m: the kill zones as built (build cells within four of each gate group): a lean on the
                    // south track is 38 / 53 of a lean on the long road.
                    FrontGround = new[] { 53f, 38f },
                    // Round 88n: the north flight route crosses the long road's gates, the south route the track's.
                    AirRouteFronts = new[] { 0, 1 },
                    Budget = 9f, FinalBudget = 150f,
                    // Roles (round 21a): packs for the Cannon, loose runners for rate of fire, plated Cragbacks, raids for the Flak.
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.42f, pack: 6), Join("Skitter", 2, 2f, LooseRunners, loose: true),
                        // Round 68 (the grace window): on Easy and Medium the Cragbacks walk in from wave 8, so the window opens
                        // where the waves are big enough to end a row of light guns within it; Hard and Psycho keep wave 4.
                        Join("Cragback", 8, 1.3f, 2.5f, maxDifficulty: Medium), Join("Cragback", 4, 1.3f, 2.5f, minDifficulty: Hard),
                        Join("Wisp", 8, 1.4f, 1.3f),
                        // Round 34b (Remco): the plated pack from wave 3 on Hard and Psycho, as on Glass Meadows.
                        Join("Cragback", 3, 1.5f, 2f, minDifficulty: Hard, pack: 3),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = PackedFlyers,
                    AirRaidScale = RisingRaids,
                    AirWaves = new[] { 12, 15, 11, 14 },
                    AirWavesPerDifficulty = new[] { 2, 3, 4, 4 },
                    AirSprinkleFrom = 2,
                    Rhythm = "PRPHPRPPHRPPHRPH",
                    Bosses = new[] { Boss(16, "BroodMother"), Boss(10, "CoreWisp", Hard) },
                    Crowd = new[] { Crowd(1, 16, Medium, Medium, ShardRidgeMediumCrowd) },
                },
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L03_Start" },
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L03_HarvestDrone" },
                    new StorySpec { Kind = "FirstSighting", Enemy = "Skyray", Dialogue = "Dlg_L03_Air" },
                    new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_L03_Won" },
                },
                // The ore nodes lie closest to the base here and the level is long: one harvester earns its price back and more
                // (at Glass Meadows it would not).
                IntroduceDrones = new[] { "HarvestDrone" },
                Money = 200 + CrystalMoneyStep * 2,
            },

            // The plain splits open: rifts everywhere, stone bats rising from them, rays overhead. Ground and air mixed.
            new CampaignLevelSpec
            {
                Key = "C1_04",
                Name = "Fault Line",
                Area = "Fault line",
                Briefing = "The plain splits open here. Rifts run beside the road and things climb out of them, on foot and on wings.",
                Tint = "Stone",
                Look = CrystalLook("C1_04"),
                Layout = new LayoutSpec
                {
                    // Round 88l: forward defence (Docs/LEVEL_GUIDE.md). The gates left the spawn (a decoy at 10 %) and the
                    // last leg (three before the base) for the bend where the north road turns back east: two on the
                    // middle leg and one on the last leg just past the bend, so the ground inside the bend is that
                    // front's kill zone (the column between is too short for a gate clear of both turns). The south track has its own two gates and joins nine cells before the base.
                    // The last leg moved two rows north so the track's gates keep open ground on their north side; the
                    // first leg stays on row 19 (the ruin gate of the arena that borrows this map stands north of it). Second
                    // line: a pocket south of the last leg before the roads meet and a block south of the stretch to
                    // the base. The three rifts are authored: one east of the first turn, two between the middle and
                    // the last leg, where they always lay; the closed ground south of the last leg is rift too.
                    Key = "C1_04", Template = RoadTemplate.LateJoin, Seed = 104, Width = 40, Height = 22, Legs = 3, Gates = 5,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[] { new Cell(0, 19), new Cell(34, 19), new Cell(34, 14), new Cell(6, 14), new Cell(6, 10), new Cell(39, 10) },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(30, 2), new Cell(30, 10) },
                        MainGateShares = new[] { 0.51, 0.567, 0.731 },
                        SecondGateShares = new[] { 0.362, 0.489 },
                        SecondLine = new[] { new Cell(25, 7), new Cell(26, 8), new Cell(33, 6), new Cell(35, 8) },
                        Nests = new[] { new Cell(37, 16), new Cell(31, 12), new Cell(25, 12) },
                        ApproachFlats = "Stone",
                        // Round 88n, as on Shard Ridge: the north route over the bend's gates and down the east edge, the
                        // south route along the track over its gates and up the east edge.
                        NorthAirVia = new[] { new Cell(17, 16), new Cell(39, 18) },
                        SouthAirVia = new[] { new Cell(20, 3), new Cell(39, 3) },
                    },
                    Terrain = new[] { new TerrainShare("Stone", 0.07f), new TerrainShare(LayoutTerrain.RaisedName, 0.02f) },
                    Nests = new[] { new NestCount("Stone", 3) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_04",
                    Waves = 16,
                    // Round 88l: two fronts, so every wave comes down both roads.
                    SplitFronts = true,
                    // Round 88m: the kill zones as built (the bend 60 build cells, the south track 33).
                    FrontGround = new[] { 60f, 33f },
                    // Round 88n: the north flight route crosses the bend's gates, the south route the track's.
                    AirRouteFronts = new[] { 0, 1 },
                    // 165 until 2026-11-03: with the honest kill money (paid late, after the walk to the gate) and the slow
                    // cragbacks stacking onto later waves, a crowd that big left the late creatures weaker than the first ones.
                    Budget = 9f, FinalBudget = 100f,
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.4f, 0.4f, pack: 6), Join("Skitter", 2, 2f, LooseRunners, loose: true), Join("Shalebat", 5, 1.5f, 1.2f, Nest, 7f),
                        Join("Wisp", 7, 1.4f, 1.3f), Join("Cragback", 6, 1.3f, 2.5f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = PackedFlyers,
                    // Easy 1 -> 1.25 (round 62): two and three Skyrays were cleared by an upgraded Gun Turret row on two seeds of
                    // three; three and four are not (0/3), a player who patches the base keeps two stars, two Flaks keep three.
                    AirRaidScale = new[] { 1.25f, 1.2f, 1.4f, 1.2f },
                    AirWaves = new[] { 3, 6, 9, 12, 15, 8, 14 },
                    AirWavesPerDifficulty = new[] { 4, 5, 6, 7 },
                    AirSprinkleFrom = 2,
                    Rhythm = "PRPPHRPPRHPPRPHP",
                    Bosses = new[] { Boss(16, "StormMatriarch"), Boss(10, "BroodMother", Hard), Boss(5, "CoreWisp", Psycho) },
                    Crowd = new[] { Crowd(1, 16, Medium, Medium, FaultLineMediumCrowd), Crowd(1, 16, Psycho, Psycho, FaultLinePsychoCrowd) },
                },
                RewardHeroPerk = "Perk_QuickReload",
                Credit = "Field upgrade from engineering",
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L04_Start" },
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L04_AttackDrone" },
                    new StorySpec { Kind = "BossSpawn", Enemy = "StormMatriarch", Dialogue = "Dlg_L04_Boss" },
                },
                // The second road and the flyers that bite guns: a gun that flies to whatever the towers do not cover.
                IntroduceDrones = new[] { "AttackDrone" },
                Money = 200 + CrystalMoneyStep * 3,
            },

            // Open flats, a long winding road, stone bats out of the cracks, and a glimpse of something very fast.
            new CampaignLevelSpec
            {
                Key = "C1_05",
                Name = "Quartz Flats",
                Area = "Quartz flats",
                Briefing = "The quartz flats, open and wide. The road winds through the dig sites; keep an eye on the cracks.",
                Tint = "Water",
                Look = CrystalLook("C1_05"),
                Layout = new LayoutSpec
                {
                    // Round 88l: forward defence on one road (Docs/LEVEL_GUIDE.md). The road is the hook the seed drew.
                    // The gates left the spawn (13 %) and the base (87 % and 94 %) for the third and fourth column: two
                    // on each, at 45 % to 66 % of the walk, so the ground between those columns is the kill zone and
                    // sees all four. Second line: a pocket east of the last column and a block north of the stretch to
                    // the base. The rifts are authored so their numbers keep their meaning: the front rift west of the
                    // first column, the rear rift between the gate columns, behind the first gate.
                    Key = "C1_05", Template = RoadTemplate.Hook, Seed = 105, Width = 40, Height = 22, Legs = 5, Gates = 4,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 18), new Cell(5, 18), new Cell(5, 4), new Cell(10, 4), new Cell(10, 18), new Cell(17, 18),
                            new Cell(17, 4), new Cell(23, 4), new Cell(23, 19), new Cell(29, 19), new Cell(29, 2), new Cell(39, 2),
                        },
                        MainGateShares = new[] { 0.442, 0.496, 0.611, 0.664 },
                        SecondLine = new[] { new Cell(31, 7), new Cell(32, 10), new Cell(33, 3), new Cell(35, 5) },
                        Nests = new[] { new Cell(1, 11), new Cell(20, 10) },
                        ApproachFlats = "Water",
                    },
                    // Round 29 put the first gate at 30 % of the road; in play the unheld approach made the level far harder (Remco,
                    // 2026-11-09 night), so the gate is back at the default and the opening legs get their spots another way: no
                    // terrain patch beside the first 40 % of the walk, so every cell along the first two columns is a build spot.
                    OpeningClearShare = 0.4,
                    Terrain = new[] { new TerrainShare("Water", 0.06f), new TerrainShare("Stone", 0.03f), new TerrainShare(LayoutTerrain.RaisedName, 0.03f) },
                    Nests = new[] { new NestCount("Stone", 2) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_05",
                    Waves = 17,
                    Budget = 10f, FinalBudget = 185f,
                    Troops = new[]
                    {
                        Join("Skitter", 1, 2.2f, 0.42f, pack: 6), Join("Skitter", 2, 2f, LooseRunners, loose: true), Join("Cragback", 3, 1.3f, 2.5f), Join("Shalebat", 6, 1.5f, 1.3f, Nest, 7f),
                        Join("Wisp", 9, 1.4f, 1.3f),
                        // Round 79: the second rift opens behind the first gate; from wave 9 crawlers climb out of it with the bats.
                        Join("Cragback", 9, 1.2f, 2.6f, Nest, 7f, nest: QuartzFlatsRearRift),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 4, 8, 13, 16, 6, 10 },
                    AirWavesPerDifficulty = new[] { 3, 4, 5, 6 },
                    AirSprinkleFrom = 2,
                    Rhythm = "PPRPHPRPHPRPPHRPH",
                    Bosses = new[] { Boss(17, "CoreWisp"), Boss(11, "StormMatriarch", Hard), Boss(5, "BroodMother", Psycho) },
                    // The Core Wisp's wave keeps its crowd: with more bodies it ran longer than a Chrono Field lasts (Round88aFeelTests).
                    Crowd = new[] { Crowd(1, 16, Medium, Medium, QuartzFlatsMediumCrowd), Crowd(1, 16, Hard, Hard, QuartzFlatsHardCrowd), Crowd(1, 16, Psycho, Psycho, QuartzFlatsPsychoCrowd) },
                    Teasers = new[] { Teaser("Roller", 12, 2), Teaser("Roller", 15, 3) },
                    // Round 82 (Remco): nothing walks out of a rift alone. On Easy and Medium the grammar's default sent
                    // bats with one Cragback, which then walked the road by itself; the level writes those surprises, on
                    // the waves the default had them. Easy: bats only, out of both rifts. Medium: two Cragbacks out of the
                    // rear rift with bats out of the other. Hard and Psycho (round 83): one Cragback out of the rear rift
                    // (two as played, the count multiplier) with bats out of the other, in the cluster wave 10 (Hard) and
                    // the combo wave 12, and none in the tank escort of wave 14, where the default plan put it and where
                    // Hard was lost by every strategy (the escort's own Cragbacks at the front, two more behind the gate).
                    Surprises = new[]
                    {
                        Surprise(14, 0, 0, FromNest(QuartzFlatsFrontRift, "Shalebat", 2, delay: 7f), FromNest(QuartzFlatsRearRift, "Shalebat", 2, delay: 7f)),
                        Surprise(12, Medium, Medium, FromNest(QuartzFlatsRearRift, "Cragback", 2, delay: 7f), FromNest(QuartzFlatsFrontRift, "Shalebat", 2, delay: 7f)),
                        Surprise(16, Medium, Medium, FromNest(QuartzFlatsRearRift, "Cragback", 2, delay: 7f), FromNest(QuartzFlatsFrontRift, "Shalebat", 3, delay: 7f)),
                        Surprise(10, Hard, Hard, FromNest(QuartzFlatsRearRift, "Cragback", 1, delay: 7f), FromNest(QuartzFlatsFrontRift, "Shalebat", 2, delay: 7f)),
                        Surprise(12, Hard, Psycho, FromNest(QuartzFlatsRearRift, "Cragback", 1, delay: 7f), FromNest(QuartzFlatsFrontRift, "Shalebat", 2, delay: 7f)),
                        Surprise(14, Hard, Psycho),
                    },
                },
                RewardGadgets = new[] { "Mine", "SlowField" },
                Credit = "Crysium prototypes by Dr. Voss",
                Story = new[]
                {
                    new StorySpec { Kind = "FirstSighting", Enemy = "Roller", Dialogue = "Dlg_L05_Fast" },
                },
                Money = 200 + CrystalMoneyStep * 4,
            },

            // The vein that never runs dry: the fast rollers and the pack hunters in earnest, and the first gadgets.
            new CampaignLevelSpec
            {
                Key = "C1_06",
                Name = "Crysium Vein",
                Area = "Crysium vein",
                Briefing = "Down to the vein. The crystals here never run dry. Voss has something new for the road: a mine, and a field that slows time.",
                Tint = "Vein",
                Look = CrystalLook("C1_06"),
                Layout = new LayoutSpec
                {
                    // Round 88l: forward defence (Docs/LEVEL_GUIDE.md). The fork joined at 70 % of the long road and three
                    // gates stood on the shared last leg, one at 12 % near the spawn; now the south track runs on and
                    // joins ten cells before the base at the plaza, each road has its own gate group mid-road (three on
                    // the middle leg, two on the track), and the last leg moved two rows north so the track's gates
                    // keep open ground on their north side. Second line: a pocket west of the plaza and a block south
                    // of the stretch to the base.
                    Key = "C1_06", Template = RoadTemplate.Fork, Seed = 106, Width = 42, Height = 24, Legs = 3, Gates = 5, Plazas = 1,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[] { new Cell(0, 22), new Cell(36, 22), new Cell(36, 15), new Cell(5, 15), new Cell(5, 11), new Cell(41, 11) },
                        SecondRoad = new[] { new Cell(0, 2), new Cell(31, 2), new Cell(31, 11) },
                        MainGateShares = new[] { 0.5, 0.553, 0.605 },
                        SecondGateShares = new[] { 0.36, 0.48 },
                        SecondLine = new[] { new Cell(25, 8), new Cell(28, 9), new Cell(35, 7), new Cell(37, 9) },
                        ApproachFlats = "Water",
                        // Round 88n, as on Shard Ridge: the north route over the middle leg's gates and down the east
                        // edge, the south route along the track over its gates and up the east edge.
                        NorthAirVia = new[] { new Cell(16, 17), new Cell(41, 20) },
                        SouthAirVia = new[] { new Cell(21, 3), new Cell(41, 3) },
                    },
                    Terrain = new[] { new TerrainShare("Stone", 0.04f), new TerrainShare("Water", 0.03f), new TerrainShare(LayoutTerrain.RaisedName, 0.03f) },
                    Nests = new[] { new NestCount("Stone", 1) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = "C1_06",
                    Waves = 18,
                    // Round 88l: two fronts, so every wave comes down both roads.
                    SplitFronts = true,
                    // Round 88m: the kill zones as built (the middle leg 61 build cells, the south track 38).
                    FrontGround = new[] { 61f, 38f },
                    // Round 88n: the north flight route crosses the middle leg's gates, the south route the track's.
                    AirRouteFronts = new[] { 0, 1 },
                    Budget = 10f, FinalBudget = 210f,
                    Troops = new[]
                    {
                        Join("Roller", 2, 1.4f, 1.6f), Join("Skitter", 1, 2.4f, 0.42f, pack: 6), Join("Skitter", 3, 1.5f, LooseRunners, loose: true), Join("Prowler", 6, 2.2f, 1.1f, pack: 3),
                        Join("Shalebat", 5, 1.3f, 1.4f, Nest, 8f), Join("Cragback", 7, 1.2f, 2.5f),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = LooseFlyers,
                    AirWaves = new[] { 8, 11, 14, 17, 5, 15 },
                    // Round 21a3: four raids on Hard, not five (the band check put the competent player just under the bar).
                    AirWavesPerDifficulty = new[] { 3, 4, 4, 6 },
                    AirSprinkleFrom = 1,
                    Rhythm = "RPPHRPPRHPRPPHPRPH",
                    Bosses = new[] { Boss(18, "PackAlpha"), Boss(12, "CoreWisp", Hard), Boss(7, "StormMatriarch", Psycho) },
                    // Wave 16 (a Rush) keeps its crowd: with more bodies its walk-in left the scalar band (WaveFormulaTests.ALevelsScalar_MovesEveryGroundWave).
                    Crowd = new[] { Crowd(1, 15, Psycho, Psycho, CrysiumVeinPsychoCrowd), Crowd(17, 18, Psycho, Psycho, CrysiumVeinPsychoCrowd) },
                },
                Story = new[]
                {
                    new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_L06_Start" },
                    new StorySpec { Kind = "FirstUse", PathObject = "Mine", Dialogue = "Dlg_L06_Mine" },
                    new StorySpec { Kind = "FirstUse", PathObject = "SlowField", Dialogue = "Dlg_L06_Chrono" },
                    new StorySpec { Kind = "FirstSighting", Enemy = "Roller", Dialogue = "Dlg_L06_Fast" },
                    new StorySpec { Kind = "FirstSighting", Enemy = "Prowler", Dialogue = "Dlg_L06_Fast" },
                },
                Money = 200 + CrystalMoneyStep * 5,
            },
        };
    }
}

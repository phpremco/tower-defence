using Game.Balance;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// C3-A2: Northern Crown's look and its first two creatures outside the campaign. <see cref="NorthProof"/> is a test map
    /// (no map node, no catalog entry, no story) in level 1's ground and light, with packs of Shiverlings, Shardbacks and
    /// the winter Siftjaw on one winding road past a frozen lake.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>The proof map's key: the continent's key in front, so its environment variant takes the continent's layers.</summary>
        public const string NorthProofKey = "C3_Proof";

        public const int NorthProofWaves = 12;

        private const string NorthProofLookOf = "C3_01";

        // Read when asked for, not a static field: see MergeProof.
        public static CampaignLevelSpec NorthProof => new CampaignLevelSpec
        {
            Key = NorthProofKey,
            Name = "North Proof",
            Area = "Test ground",
            Briefing = "A test map of the snow: huddled packs, ice beetles and a digger in its winter coat on one winding road.",
            Tint = "Snow",
            Layout = new LayoutSpec
            {
                Key = NorthProofKey, Template = RoadTemplate.Serpentine, Seed = 311, Width = 40, Height = 22, Legs = 3, Gates = 3,
                Forward = new ForwardDefenceSpec
                {
                    Road = new[]
                    {
                        new Cell(0, 3), new Cell(29, 3), new Cell(29, 10), new Cell(9, 10), new Cell(9, 17), new Cell(39, 17),
                    },
                    MainGateShares = new[] { 0.43, 0.51, 0.73 },
                    SecondLine = new[] { new Cell(29, 14), new Cell(32, 14), new Cell(35, 14), new Cell(33, 20) },
                    Liquids = new[] { new LiquidRect("Ice", new Cell(14, 13), new Cell(22, 14)) },
                    ApproachFlats = string.Empty,
                },
                Terrain = new[] { new TerrainShare("Stone", 0.03f) },
            },
            Waves = new WaveScriptSpec
            {
                Key = NorthProofKey,
                Waves = NorthProofWaves,
                Budget = 14f, FinalBudget = 160f,
                Troops = new[]
                {
                    Join(ProjectGenerator.ShiverlingId, 1, 2.4f, 0.35f, pack: 14), Join(ProjectGenerator.ShardbackId, 2, 1.5f, 2.2f),
                    Join("Skitter", 3, 1f, 1f, loose: true), Join(ProjectGenerator.SiftjawId, 4, 1.2f, 1.6f, pack: 3),
                },
                Flyer = "Skyray",
                FlyerInterval = 0.8f,
                AirWaves = new[] { 8, 11, 6 },
                AirWavesPerDifficulty = new[] { 1, 1, 2, 3 },
                AirSprinkleFrom = 1,
                Rhythm = "PPRPHP" + "PRPPHP",
                Bosses = new[] { Boss(NorthProofWaves, "PackAlpha") },
            },
            Look = NorthLook(NorthProofLookOf, new Cell(34, 8)),
            Recipes = new[] { "Shatter", "ArcLaser" },
            RewardHeroPerk = ProjectGenerator.ArmorPiercingId,
            Source = "StolenAlienTech",
            Credit = "Penetrator tips by Dr. Voss",
            RewardStory = "Dr. Voss has ground the tips of the pistol rounds from frozen shard. They go into plate now.",
            Money = AshenMoney + CrystalMoneyStep * 20,
            StartEnergy = FirstDroneByWaveThree,
        };
    }
}

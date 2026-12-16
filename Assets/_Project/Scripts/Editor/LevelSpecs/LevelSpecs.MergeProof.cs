using Game.Balance;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// C3-F3: the merged guns outside the campaign. <see cref="MergeProof"/> is a test map, not a level of the campaign (no
    /// map node, no catalog entry, no story): it offers both of Northern Crown's recipes on the continent's own build bar,
    /// with the two fights they are made for, long Skitter streams (Arc Laser) and heavy plate with a boss (Shatter), and
    /// its first clear teaches a recipe, so the merge, the menus and the reward screen can be seen before C3_01 exists.
    /// Its assets are made by <c>ProjectGenerator.ApplyMergeProofLevel</c> beside the split-base proof map's.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>The proof map's key: its assets are Level_MergeProof and Waves_MergeProof.</summary>
        public const string MergeProofKey = "MergeProof";

        public const int MergeProofWaves = 20;

        // Read when asked for, not a static field: it names the continent's recipes, and the order in which a partial
        // class sets its static fields across files is the compiler's.
        public static CampaignLevelSpec MergeProof => new CampaignLevelSpec
        {
            Key = MergeProofKey,
            Name = "Merge Proof",
            Area = "Test ground",
            Briefing = "A test map of the weapon combinations: long streams of small creatures and heavy plate on one winding road.",
            Tint = "Snow",
            Layout = new LayoutSpec
            {
                Key = MergeProofKey, Template = RoadTemplate.Serpentine, Seed = 303, Width = 40, Height = 22, Legs = 3, Gates = 3,
                Forward = new ForwardDefenceSpec
                {
                    Road = new[]
                    {
                        new Cell(0, 3), new Cell(29, 3), new Cell(29, 10), new Cell(9, 10), new Cell(9, 17), new Cell(39, 17),
                    },
                    MainGateShares = new[] { 0.43, 0.51, 0.73 },
                    SecondLine = new[] { new Cell(29, 14), new Cell(32, 14), new Cell(35, 14), new Cell(33, 20) },
                    ApproachFlats = string.Empty,
                },
                Terrain = new[] { new TerrainShare("Stone", 0.03f) },
            },
            Waves = new WaveScriptSpec
            {
                Key = MergeProofKey,
                Waves = MergeProofWaves,
                Budget = 14f, FinalBudget = 220f,
                Troops = new[]
                {
                    Join("Skitter", 1, 2.6f, 0.4f, pack: 10), Join("Cragback", 2, 1.4f, 2.2f), Join("Skitter", 3, 1f, 1f, loose: true),
                    Join("Bulwark", 6, 1.6f, 2.5f),
                },
                Flyer = "Skyray",
                FlyerInterval = 0.8f,
                AirWaves = new[] { 8, 16, 12, 18, 6 },
                AirWavesPerDifficulty = new[] { 1, 2, 3, 4 },
                AirSprinkleFrom = 1,
                Rhythm = "PPRPHP" + "PRPPHP" + "RPPPHP" + "PP",
                Bosses = new[] { Boss(MergeProofWaves, "Kilnstrider") },
            },
            Recipes = new[] { "Shatter", "ArcLaser" },
            RewardRecipe = "Shatter",
            Source = NorthRecipes[0].Source,
            Credit = NorthRecipes[0].Credit,
            RewardStory = NorthRecipes[0].RewardStory,
            Money = AshenMoney + CrystalMoneyStep * 20,
            StartEnergy = FirstDroneByWaveThree,
        };
    }
}

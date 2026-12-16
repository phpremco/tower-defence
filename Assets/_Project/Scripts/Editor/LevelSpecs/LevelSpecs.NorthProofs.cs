using Game.Balance;
using Game.Levels;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// C3-B1: one test map (no map node, no catalog entry, no story) for each of Northern Crown's levels 6 to 10, all on
    /// the winding road of <see cref="NorthProof"/>, each in that level's ground and light and with the new thing that level
    /// brings: the Hoarweaver and the Floebreaker, the ice spans over a crevasse and the Corrosive Blast, the Hoar Matron,
    /// the veins to the pit, the whiteout and the Arc Blade.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>The levels whose look and new thing has a proof map, in order.</summary>
        public static readonly string[] NorthProofLooks = { "C3_06", "C3_07", "C3_08", "C3_09", "C3_10" };

        public const int NorthProofWhiteoutFrom = 5;
        public const int NorthProofWhiteoutTo = 7;

        /// <summary>The look whose proof map has the crevasse under the first leg of the road.</summary>
        internal const string CrevasseLook = "C3_07";
        private static readonly Cell CrevasseFrom = new Cell(16, 0);
        private static readonly Cell CrevasseTo = new Cell(20, 8);

        /// <summary>How thick the snow of Relay Nine's whiteout falls, and for how many waves the HUD counts down to it.</summary>
        public const float RelaySnowfall = 1f;
        public const int RelayWhiteoutWarning = 2;

        /// <summary>The key of the proof map that wears a level's look: the continent's key in front, so it takes the continent's layers.</summary>
        public static string NorthProofKeyOf(string look) => "C3_Proof" + look.Substring(look.Length - 2);

        public static CampaignLevelSpec NorthProofOf(string look)
        {
            string key = NorthProofKeyOf(look);
            string boss = look == "C3_06" ? ProjectGenerator.FloebreakerId : look == "C3_08" ? ProjectGenerator.HoarMatronId : "PackAlpha";
            LookSpec wears = NorthLook(look, look == "C3_09" ? new Cell(20, 14) : new Cell(34, 8));
            if (look == "C3_09")
            {
                wears.Landmark.VeinStarts = new[] { new Cell(2, 5), new Cell(13, 1), new Cell(27, 5), new Cell(31, 12), new Cell(27, 19), new Cell(14, 19), new Cell(3, 14), new Cell(5, 20), new Cell(36, 20) };
            }

            return new CampaignLevelSpec
            {
                Key = key,
                Name = "North Proof " + look.Substring(look.Length - 2),
                Area = "Test ground",
                Briefing = "A test map of the far north: weavers that mend their pack, ice beetles and a swarm on one winding road.",
                Tint = "Snow",
                Layout = new LayoutSpec
                {
                    Key = key, Template = RoadTemplate.Serpentine, Seed = 311, Width = 40, Height = 22, Legs = 3, Gates = 3,
                    Forward = new ForwardDefenceSpec
                    {
                        Road = new[]
                        {
                            new Cell(0, 3), new Cell(29, 3), new Cell(29, 10), new Cell(9, 10), new Cell(9, 17), new Cell(39, 17),
                        },
                        // Where the crevasse runs up to the middle leg, its gate stands back from the edge.
                        MainGateShares = new[] { 0.43, look == CrevasseLook ? 0.57 : 0.51, 0.73 },
                        SecondLine = new[] { new Cell(29, 14), new Cell(32, 14), new Cell(35, 14), new Cell(33, 20) },
                        Liquids = ProofGround(look),
                        // Closed ground beside the crossings, right up to the road: the crevasse is drawn over it.
                        BareGround = look == CrevasseLook ? new[] { CrevasseFrom, CrevasseTo } : new Cell[0],
                        ApproachFlats = string.Empty,
                    },
                    Terrain = new[] { new TerrainShare("Stone", 0.03f) },
                },
                Waves = new WaveScriptSpec
                {
                    Key = key,
                    Waves = NorthProofWaves,
                    Budget = 14f, FinalBudget = 160f,
                    Troops = new[]
                    {
                        Join("Prowler", 1, 2f, 0.8f, pack: 5), Join(ProjectGenerator.HoarweaverId, 1, 1.5f, 2f), Join(ProjectGenerator.ShiverlingId, 2, 2f, 0.35f, pack: 14),
                        Join(ProjectGenerator.ShardbackId, 3, 1.5f, 2.2f), Join("Skitter", 3, 1f, 1f, loose: true),
                    },
                    Flyer = "Skyray",
                    FlyerInterval = 0.8f,
                    AirWaves = new[] { 8, 11, 6 },
                    AirWavesPerDifficulty = new[] { 1, 1, 2, 3 },
                    AirSprinkleFrom = 1,
                    Rhythm = "PPRPHP" + "PRPPHP",
                    Bosses = new[] { Boss(NorthProofWaves, boss) },
                },
                Events = look == "C3_10" ? new[] { LevelEvent.Whiteout(NorthProofWhiteoutFrom, NorthProofWhiteoutTo, RelaySnowfall, RelayWhiteoutWarning) } : new LevelEvent[0],
                Look = wears,
                Recipes = new[] { "Shatter", "ArcLaser", ProjectGenerator.CorrosiveBlastId },
                RewardHeroPerk = ProjectGenerator.ArcBladeId,
                Source = "HomePlanetIntel",
                Credit = "Arc coil fitted by Dr. Voss",
                RewardStory = "One good coil was left in the mast. Dr. Voss has put it in Spencer's blade: hit one, and the arc finds two more.",
                Money = AshenMoney + CrystalMoneyStep * 20,
                StartEnergy = FirstDroneByWaveThree,
            };
        }

        // The crevasse cuts through the first leg of the road; the other maps have the frozen lake of the first proof map.
        private static LiquidRect[] ProofGround(string look) => look == CrevasseLook
            ? new[] { new LiquidRect("Stone", CrevasseFrom, CrevasseTo) }
            : look == "C3_09" ? new LiquidRect[0] : new[] { new LiquidRect("Ice", new Cell(14, 13), new Cell(22, 14)) };
    }
}
